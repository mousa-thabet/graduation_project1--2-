using graduation_project_backend.Controllers;
using graduation_project_backend.Data;
using graduation_project_backend.Models.Auth;
using graduation_project_backend.Models.User;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Email;
using graduation_project_backend.Services.Interfaces;
using graduation_project_backend.Services.Media;
using graduation_project_backend.Tests.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace graduation_project_backend.Tests;

public sealed class DiAndControllerWiringTests
{
    [Fact]
    public void AllControllers_ResolveFromDiContainer_AndEnforceExpectedAuthAttributes()
    {
        var services = new ServiceCollection();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "test-only-signing-key-at-least-32-bytes-long",
                ["Jwt:Issuer"] = "AreaTk",
                ["Jwt:Audience"] = "AreaTkUsers"
            })
            .Build();

        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase($"di-check-{Guid.NewGuid():N}"));

        services
            .AddIdentity<ApplicationUser, IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICommunityService, CommunityService>();
        services.AddScoped<ICourseService, CourseService>();
        services.AddScoped<IExamService, ExamService>();
        services.AddScoped<IPostService, PostService>();
        services.AddScoped<ISocialService, SocialService>();
        services.AddScoped<IMembershipService, MembershipService>();
        services.AddScoped<IPollService, PollService>();
        services.AddScoped<IMediaService, MediaService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IStudyRoomService, StudyRoomService>();
        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddScoped<IFollowService, FollowService>();
        services.AddScoped<ISearchService, SearchService>();
        services.AddSingleton<IEmailSender, UnavailableEmailSender>();
        services.AddSingleton<IPasswordHasher<PasswordResetCode>, PasswordHasher<PasswordResetCode>>();
        services.AddSingleton<IMediaStorage, FakeMediaStorage>();
        services.AddSingleton<IContentModerationService, FakeContentModerationService>();

        var controllerTypes = typeof(AuthController).Assembly
            .GetTypes()
            .Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
            .ToList();

        Assert.NotEmpty(controllerTypes);
        foreach (var controllerType in controllerTypes)
        {
            services.AddTransient(controllerType);
        }

        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        foreach (var controllerType in controllerTypes)
        {
            var resolved = scope.ServiceProvider.GetService(controllerType);
            Assert.NotNull(resolved);
        }

        // Verify sensitive controllers require [Authorize] at class level
        Assert.NotNull(typeof(NotificationsController).GetCustomAttributes(typeof(AuthorizeAttribute), true).FirstOrDefault());
        Assert.NotNull(typeof(StudyRoomsController).GetCustomAttributes(typeof(AuthorizeAttribute), true).FirstOrDefault());
        Assert.NotNull(typeof(FeedController).GetCustomAttributes(typeof(AuthorizeAttribute), true).FirstOrDefault());
        Assert.NotNull(typeof(UsersController).GetCustomAttributes(typeof(AuthorizeAttribute), true).FirstOrDefault());

        // Verify no duplicate (HTTP method + route template) pairs across controllers
        var routeMethodPairs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var controllerType in controllerTypes)
        {
            var controllerRoute = controllerType
                .GetCustomAttributes(typeof(RouteAttribute), true)
                .OfType<RouteAttribute>()
                .FirstOrDefault()?.Template ?? string.Empty;

            foreach (var method in controllerType.GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly))
            {
                var httpAttrs = method
                    .GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute), true)
                    .OfType<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>();

                foreach (var attr in httpAttrs)
                {
                    var template = attr.Template ?? string.Empty;
                    var fullRoute = template.StartsWith("/", StringComparison.Ordinal)
                        ? template.TrimStart('/')
                        : string.IsNullOrEmpty(template)
                            ? controllerRoute.Trim('/')
                            : $"{controllerRoute.Trim('/')}/{template.Trim('/')}";

                    foreach (var httpMethod in attr.HttpMethods)
                    {
                        var key = $"{httpMethod} {fullRoute}";
                        Assert.True(routeMethodPairs.Add(key), $"Duplicate endpoint detected: {key}");
                    }
                }
            }
        }
    }
}
