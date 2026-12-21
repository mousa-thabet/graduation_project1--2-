using graduation_project_backend.Data;
using graduation_project_backend.Models.Auth;
using graduation_project_backend.Models.User;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Email;
using graduation_project_backend.Services.Interfaces;
using graduation_project_backend.Services.Media;
using graduation_project_backend.Services.Moderation;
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
