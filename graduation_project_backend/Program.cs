using graduation_project_backend.Data;
using graduation_project_backend.Models.Auth;
using graduation_project_backend.Models.User;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Email;
using graduation_project_backend.Services.Interfaces;
using graduation_project_backend.Services.Media;
using graduation_project_backend.Services.Moderation;
using graduation_project_backend.Services.Seeding;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;

if (args.Contains("--healthcheck", StringComparer.OrdinalIgnoreCase))
{
    var healthUrl = Environment.GetEnvironmentVariable("HEALTHCHECK_URL") ?? "http://127.0.0.1:8080/health";
    try
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
        using var response = await client.GetAsync(healthUrl);
        Environment.Exit(response.IsSuccessStatusCode ? 0 : 1);
    }
    catch
    {
        Environment.Exit(1);
    }
}

var builder = WebApplication.CreateBuilder(args);

// Database configuration
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured.");
}

// JWT configuration
var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

if (string.IsNullOrWhiteSpace(jwtKey) ||
    Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "JWT signing key must contain at least 32 bytes. Configure it using User Secrets or environment variables.");
}

if (string.IsNullOrWhiteSpace(jwtIssuer) ||
    string.IsNullOrWhiteSpace(jwtAudience))
{
    throw new InvalidOperationException(
        "JWT Issuer and Audience must be configured in all environments.");
}

// Entity Framework Core
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// ASP.NET Core Identity
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);

        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICommunityService, CommunityService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IExamService, ExamService>();
builder.Services.AddScoped<IPostService, PostService>();
builder.Services.AddScoped<ISocialService, SocialService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<IPollService, PollService>();
builder.Services.AddScoped<IMediaService, MediaService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IStudyRoomService, StudyRoomService>();
builder.Services.AddScoped<IUserProfileService, UserProfileService>();
builder.Services.AddScoped<IFollowService, FollowService>();
builder.Services.AddScoped<ISearchService, SearchService>();
builder.Services.AddSingleton<IEmailSender, UnavailableEmailSender>();
builder.Services.AddSingleton<IPasswordHasher<PasswordResetCode>, PasswordHasher<PasswordResetCode>>();
builder.Services
    .AddOptions<MediaStorageOptions>()
    .Bind(builder.Configuration.GetSection(MediaStorageOptions.SectionName));
builder.Services
    .AddOptions<OpenAiModerationOptions>()
    .Bind(builder.Configuration.GetSection(OpenAiModerationOptions.SectionName));
builder.Services
    .AddOptions<DemoDataOptions>()
    .Bind(builder.Configuration.GetSection(DemoDataOptions.SectionName));
builder.Services.AddHttpClient();
builder.Services.AddHttpClient<IContentModerationService, OpenAiModerationService>();

builder.Services.AddSingleton<IMediaStorage>(serviceProvider =>
{
    var options = serviceProvider
        .GetRequiredService<IOptions<MediaStorageOptions>>()
        .Value;

    return options.Provider.Equals(
        "Cloudinary",
        StringComparison.OrdinalIgnoreCase)
        ? ActivatorUtilities.CreateInstance<CloudinaryMediaStorage>(serviceProvider)
        : ActivatorUtilities.CreateInstance<LocalMediaStorage>(serviceProvider);
});

// JWT Authentication
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultForbidScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                RequireExpirationTime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer = jwtIssuer,
                ValidAudience = jwtAudience,

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtKey)),

                ValidAlgorithms =
                    [SecurityAlgorithms.HmacSha256],

                ClockSkew = TimeSpan.FromMinutes(1)
            };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var userIdValue =
                    context.Principal?.FindFirst(
                        System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                    ?? context.Principal?.FindFirst(
                        System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;

                if (!Guid.TryParse(userIdValue, out var userId))
                {
                    context.Fail("Invalid user token.");
                    return;
                }

                var userManager = context.HttpContext.RequestServices
                    .GetRequiredService<UserManager<ApplicationUser>>();

                var user = await userManager.FindByIdAsync(userId.ToString());

                if (user is null || !user.IsActive || user.IsDeleted)
                {
                    context.Fail("User account is inactive or deleted.");
                }
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(IdentityRoleInitializer.AdminRole));
    options.AddPolicy("InstructorOnly", policy => policy.RequireRole(IdentityRoleInitializer.InstructorRole));
    options.AddPolicy(
        "ExamAuthor",
        policy => policy.RequireRole(
            IdentityRoleInitializer.InstructorRole,
            IdentityRoleInitializer.AdminRole));
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ =>
        new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

var corsAllowedOrigins = ParseAllowedOrigins(builder.Configuration);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost;
    options.ForwardLimit = 2;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        if (corsAllowedOrigins.Length > 0)
        {
            policy.WithOrigins(corsAllowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .SetPreflightMaxAge(TimeSpan.FromHours(1));
        }
    });
});

// Controllers and JSON
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy =
            JsonNamingPolicy.CamelCase;
    });

// OpenAPI and Swagger
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token."
    });

    options.AddSecurityRequirement(document =>
    new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

var envArgs = Environment.GetCommandLineArgs().Skip(1).ToArray();
var argsMatch = DemoDataSeeder.ShouldRunSeedDemo(args);
var envArgsMatch = DemoDataSeeder.ShouldRunSeedDemo(envArgs);
var safeArgsSummary = string.Join(", ", args.Select(a => a.StartsWith("--", StringComparison.Ordinal) ? a : "<redacted>"));
var safeEnvArgsSummary = string.Join(", ", envArgs.Select(a => a.StartsWith("--", StringComparison.Ordinal) ? a : "<redacted>"));
var executingAssemblyPath = typeof(DemoDataSeeder).Assembly.Location;
Console.WriteLine(
    $"[StartupDiag] Env={app.Environment.EnvironmentName} | " +
    $"Dll={executingAssemblyPath} | " +
    $"DllBuiltUtc={File.GetLastWriteTimeUtc(executingAssemblyPath):O} | " +
    $"args({args.Length})=[{safeArgsSummary}] | " +
    $"envArgs({envArgs.Length})=[{safeEnvArgsSummary}] | " +
    $"ShouldRunSeedDemo(args)={argsMatch} | " +
    $"ShouldRunSeedDemo(envArgs)={envArgsMatch}");

if (argsMatch || envArgsMatch)
{
    Console.WriteLine($"[DemoDataSeeder] Seed mode detected (Environment: {app.Environment.EnvironmentName}).");

    // Fail fast BEFORE touching IdentityRoleInitializer, BootstrapAdminInitializer, or the database.
    DemoDataSeeder.EnsureSafeEnvironmentAndConnection(app.Environment, connectionString);

    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    var demoOptions = scope.ServiceProvider.GetRequiredService<IOptions<DemoDataOptions>>().Value;
    var seedLogger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
        .CreateLogger("DemoDataSeeder");

    var summary = await DemoDataSeeder.SeedAsync(
        dbContext,
        userManager,
        roleManager,
        app.Environment,
        connectionString,
        demoOptions,
        seedLogger);

    Console.WriteLine("DemoDataSeeder completed:");
    Console.WriteLine($"  Author used (existing): {summary.AuthorUserName}");
    Console.WriteLine($"  Tech community ('التقنية والبرمجة') found: {summary.TechCommunityFound}");
    Console.WriteLine($"  Communities created: {summary.CommunitiesCreated} (skipped: {summary.CommunitiesSkipped})");
    Console.WriteLine($"  Branches created: {summary.BranchesCreated} (skipped: {summary.BranchesSkipped})");
    Console.WriteLine($"  Courses created: {summary.CoursesCreated} (skipped: {summary.CoursesSkipped})");
    Console.WriteLine($"  Lessons created: {summary.LessonsCreated} (skipped: {summary.LessonsSkipped})");
    Console.WriteLine($"  Exams created: {summary.ExamsCreated} (skipped: {summary.ExamsSkipped})");
    Console.WriteLine($"  Questions created: {summary.QuestionsCreated}");
    Console.WriteLine($"  Options created: {summary.OptionsCreated}");
    return;
}

var exportArgIndex = Array.FindIndex(args, a => string.Equals(a, "--export-content", StringComparison.OrdinalIgnoreCase));
if (exportArgIndex >= 0)
{
    var outputPath = exportArgIndex + 1 < args.Length
        ? args[exportArgIndex + 1]
        : "educational-content-bundle.json";

    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var transferLogger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
        .CreateLogger("EducationalContentTransfer");

    var summary = await EducationalContentTransferService.ExportAsync(dbContext, outputPath, transferLogger);
    Console.WriteLine($"Export completed: {summary.OutputPath}");
    Console.WriteLine($"  Communities: {summary.CommunitiesExported}");
    Console.WriteLine($"  Branches: {summary.BranchesExported}");
    Console.WriteLine($"  Courses: {summary.CoursesExported}");
    Console.WriteLine($"  Lessons: {summary.LessonsExported}");
    Console.WriteLine($"  Exams: {summary.ExamsExported} (versions: {summary.ExamVersionsExported})");
    Console.WriteLine($"  Questions: {summary.QuestionsExported}");
    Console.WriteLine($"  Options: {summary.OptionsExported}");
    return;
}

var importArgIndex = Array.FindIndex(args, a => string.Equals(a, "--import-content", StringComparison.OrdinalIgnoreCase));
if (importArgIndex >= 0)
{
    if (importArgIndex + 1 >= args.Length)
    {
        throw new InvalidOperationException("Missing JSON file path after --import-content.");
    }

    var inputPath = args[importArgIndex + 1];
    var dryRun = args.Any(a => string.Equals(a, "--dry-run", StringComparison.OrdinalIgnoreCase));
    var confirmProduction = args.Any(a => string.Equals(a, "--confirm-production", StringComparison.OrdinalIgnoreCase));

    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    var transferLogger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
        .CreateLogger("EducationalContentTransfer");

    var summary = await EducationalContentTransferService.ImportFromFileAsync(
        dbContext,
        userManager,
        roleManager,
        app.Environment,
        inputPath,
        dryRun,
        confirmProduction,
        transferLogger);

    Console.WriteLine($"Import completed (DryRun={summary.DryRun}, Author={summary.AuthorUserName}):");
    Console.WriteLine($"  Communities created: {summary.CommunitiesCreated} (skipped: {summary.CommunitiesSkipped})");
    Console.WriteLine($"  Branches created: {summary.BranchesCreated} (skipped: {summary.BranchesSkipped})");
    Console.WriteLine($"  Courses created: {summary.CoursesCreated} (skipped: {summary.CoursesSkipped})");
    Console.WriteLine($"  Lessons created: {summary.LessonsCreated} (skipped: {summary.LessonsSkipped})");
    Console.WriteLine($"  Exams created: {summary.ExamsCreated} (skipped: {summary.ExamsSkipped}, versions: {summary.ExamVersionsCreated})");
    Console.WriteLine($"  Questions created: {summary.QuestionsCreated}");
    Console.WriteLine($"  Options created: {summary.OptionsCreated}");
    return;
}

if (args.Any(a => string.Equals(a, "--seed-engagement-demo", StringComparison.OrdinalIgnoreCase)))
{
    var dryRun = args.Any(a => string.Equals(a, "--dry-run", StringComparison.OrdinalIgnoreCase));
    var credentialsArgIndex = Array.FindIndex(args, a => string.Equals(a, "--credentials-out", StringComparison.OrdinalIgnoreCase));
    var credentialsPath = credentialsArgIndex >= 0 && credentialsArgIndex + 1 < args.Length
        ? args[credentialsArgIndex + 1]
        : DemoEngagementSeeder.DefaultCredentialsFileName;

    DemoDataSeeder.EnsureSafeEnvironmentAndConnection(app.Environment, connectionString);

    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
        .CreateLogger("DemoEngagementSeeder");

    var summary = await DemoEngagementSeeder.SeedAsync(
        dbContext,
        userManager,
        roleManager,
        app.Environment,
        connectionString,
        dryRun,
        credentialsPath,
        logger);

    PrintEngagementSummary("DemoEngagementSeeder", summary);
    return;
}

var exportEngagementArgIndex = Array.FindIndex(args, a => string.Equals(a, "--export-engagement", StringComparison.OrdinalIgnoreCase));
if (exportEngagementArgIndex >= 0)
{
    var outputPath = exportEngagementArgIndex + 1 < args.Length
        ? args[exportEngagementArgIndex + 1]
        : "demo-engagement-bundle.local.json";

    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
        .CreateLogger("DemoEngagementTransfer");

    var bundle = await DemoEngagementTransferService.ExportAsync(dbContext, userManager, outputPath, logger);
    Console.WriteLine($"Engagement export completed: {Path.GetFullPath(outputPath)}");
    Console.WriteLine($"  Users: {bundle.Users.Count}");
    Console.WriteLine($"  CommunityMemberships: {bundle.CommunityMemberships.Count}");
    Console.WriteLine($"  BranchMemberships: {bundle.BranchMemberships.Count}");
    Console.WriteLine($"  Badges: {bundle.Badges.Count}");
    Console.WriteLine($"  Posts: {bundle.Posts.Count}");
    Console.WriteLine($"  Comments: {bundle.Comments.Count}");
    Console.WriteLine($"  PostLikes: {bundle.PostLikes.Count}, PostSaves: {bundle.PostSaves.Count}, CommentLikes: {bundle.CommentLikes.Count}");
    Console.WriteLine($"  CourseEnrollments: {bundle.CourseEnrollments.Count}");
    Console.WriteLine($"  ExamAttempts: {bundle.ExamAttempts.Count}");
    return;
}

var importEngagementArgIndex = Array.FindIndex(args, a => string.Equals(a, "--import-engagement", StringComparison.OrdinalIgnoreCase));
if (importEngagementArgIndex >= 0)
{
    if (importEngagementArgIndex + 1 >= args.Length)
    {
        throw new InvalidOperationException("Missing JSON file path after --import-engagement.");
    }

    var inputPath = args[importEngagementArgIndex + 1];
    var dryRun = args.Any(a => string.Equals(a, "--dry-run", StringComparison.OrdinalIgnoreCase));
    var confirmProduction = args.Any(a => string.Equals(a, "--confirm-production", StringComparison.OrdinalIgnoreCase));
    var credentialsArgIndex = Array.FindIndex(args, a => string.Equals(a, "--credentials-out", StringComparison.OrdinalIgnoreCase));
    var credentialsPath = credentialsArgIndex >= 0 && credentialsArgIndex + 1 < args.Length
        ? args[credentialsArgIndex + 1]
        : DemoEngagementSeeder.DefaultCredentialsFileName;

    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
        .CreateLogger("DemoEngagementTransfer");

    var summary = await DemoEngagementTransferService.ImportFromFileAsync(
        dbContext,
        userManager,
        roleManager,
        app.Environment,
        inputPath,
        dryRun,
        confirmProduction,
        credentialsPath,
        logger);

    PrintEngagementSummary("DemoEngagementImport", summary);
    return;
}

if (builder.Configuration.GetValue<bool>("Identity:SeedRoles"))
{
    using var scope = app.Services.CreateScope();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    await IdentityRoleInitializer.InitializeAsync(roleManager);
}

{
    using var scope = app.Services.CreateScope();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var bootstrapLogger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
        .CreateLogger("BootstrapAdmin");
    await BootstrapAdminInitializer.InitializeAsync(
        roleManager,
        userManager,
        builder.Configuration["Identity:BootstrapAdminUserId"],
        bootstrapLogger);
}

// HTTP pipeline
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
    {
        // Client closed/aborted the HTTP request: keep CancellationToken active for EF Core/IO,
        // avoid surfacing expected client disconnects as unhandled 500 server errors.
        app.Logger.LogDebug("Request {Method} {Path} was canceled by client.", context.Request.Method, context.Request.Path);
        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = 499;
        }
    }
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseForwardedHeaders();

if (corsAllowedOrigins.Length > 0)
{
    app.UseCors("FrontendCors");
}

var httpsRedirectionEnabled = builder.Configuration.GetValue("HttpsRedirection:Enabled", true);
var hasHttpsEndpointOrPort =
    !string.IsNullOrWhiteSpace(builder.Configuration["ASPNETCORE_HTTPS_PORT"]) ||
    !string.IsNullOrWhiteSpace(builder.Configuration["HTTPS_PORTS"]) ||
    (builder.Configuration["ASPNETCORE_URLS"]?.Contains("https://", StringComparison.OrdinalIgnoreCase) ?? false);

if (httpsRedirectionEnabled && hasHttpsEndpointOrPort)
{
    // Never redirect CORS preflight OPTIONS requests; browsers block redirects on preflight.
    app.UseWhen(
        context => !HttpMethods.IsOptions(context.Request.Method),
        branch => branch.UseHttpsRedirection());
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapControllers();

app.Run();

static void PrintEngagementSummary(string label, DemoEngagementSeedSummary summary)
{
    Console.WriteLine($"{label} completed (DryRun={summary.DryRun}):");
    Console.WriteLine($"  Users created ({summary.UsersCreated.Count}): {string.Join(", ", summary.UsersCreated)}");
    Console.WriteLine($"  Users skipped ({summary.UsersSkipped.Count}): {string.Join(", ", summary.UsersSkipped)}");
    Console.WriteLine($"  Profiles: +{summary.ProfilesCreated} (skipped: {summary.ProfilesSkipped})");
    Console.WriteLine($"  CommunityMemberships: +{summary.CommunityMembershipsCreated} (skipped: {summary.CommunityMembershipsSkipped})");
    Console.WriteLine($"  BranchMemberships: +{summary.BranchMembershipsCreated} (skipped: {summary.BranchMembershipsSkipped})");
    Console.WriteLine($"  BadgeGrants: +{summary.BadgeGrantsCreated} (skipped: {summary.BadgeGrantsSkipped}, experiences: +{summary.BadgeExperiencesCreated})");
    Console.WriteLine($"  Posts: +{summary.PostsCreated} (skipped: {summary.PostsSkipped})");
    Console.WriteLine($"  Comments: +{summary.CommentsCreated} (skipped: {summary.CommentsSkipped})");
    Console.WriteLine($"  PostLikes: +{summary.PostLikesCreated} (skipped: {summary.PostLikesSkipped})");
    Console.WriteLine($"  PostSaves: +{summary.PostSavesCreated} (skipped: {summary.PostSavesSkipped})");
    Console.WriteLine($"  CommentLikes: +{summary.CommentLikesCreated} (skipped: {summary.CommentLikesSkipped})");
    Console.WriteLine($"  CourseEnrollments: +{summary.CourseEnrollmentsCreated} (skipped: {summary.CourseEnrollmentsSkipped})");
    Console.WriteLine($"  LessonProgress: +{summary.LessonProgressCreated} (skipped: {summary.LessonProgressSkipped})");
    Console.WriteLine($"  ExamAttempts: +{summary.ExamAttemptsCreated} (skipped: {summary.ExamAttemptsSkipped}, answers: +{summary.ExamAnswersCreated})");
    if (!string.IsNullOrWhiteSpace(summary.CredentialsOutputPath))
    {
        Console.WriteLine($"  Credentials file (keep local, git-ignored): {summary.CredentialsOutputPath}");
    }
}

static string[] ParseAllowedOrigins(IConfiguration configuration)
{
    var sectionOrigins = configuration
        .GetSection("Cors:AllowedOrigins")
        .Get<string[]>() ?? [];

    var rawValues = new List<string>(sectionOrigins);

    var flatConfig = configuration["Cors:AllowedOrigins"];
    if (!string.IsNullOrWhiteSpace(flatConfig))
    {
        rawValues.Add(flatConfig);
    }

    var envValue = configuration["CORS_ALLOWED_ORIGINS"];
    if (!string.IsNullOrWhiteSpace(envValue))
    {
        rawValues.Add(envValue);
    }

    return rawValues
        .SelectMany(value => value.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        .Select(origin => origin.Trim().TrimEnd('/'))
        .Where(origin =>
            !string.IsNullOrWhiteSpace(origin) &&
            origin != "*" &&
            Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();
}
