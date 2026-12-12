using System.Text.Json;
using graduation_project_backend.Data;
using graduation_project_backend.Models.User;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Media;
using graduation_project_backend.Tests.Helpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace graduation_project_backend.Tests;

public sealed class BootstrapAdminTests
{
    private static ServiceProvider CreateIdentityServiceProvider(ApplicationDbContext db)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(db);
        services
            .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task BootstrapAdminInitializer_HandlesMissingInvalidInactiveAndExistingAdminSafely()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        using var provider = CreateIdentityServiceProvider(testDb.Context);
        using var scope = provider.CreateScope();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await IdentityRoleInitializer.InitializeAsync(roleManager);

        var activeTarget = TestDbFactory.CreateUser("bootstrap_target");
        var inactiveUser = TestDbFactory.CreateUser("bootstrap_inactive", isActive: false);
        var deletedUser = TestDbFactory.CreateUser("bootstrap_deleted", isDeleted: true);
        var secondCandidate = TestDbFactory.CreateUser("second_candidate");

        Assert.True((await userManager.CreateAsync(activeTarget, "Password123")).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(activeTarget, IdentityRoleInitializer.StudentRole)).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(activeTarget, IdentityRoleInitializer.InstructorRole)).Succeeded);

        Assert.True((await userManager.CreateAsync(inactiveUser, "Password123")).Succeeded);
        Assert.True((await userManager.CreateAsync(deletedUser, "Password123")).Succeeded);
        Assert.True((await userManager.CreateAsync(secondCandidate, "Password123")).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(secondCandidate, IdentityRoleInitializer.StudentRole)).Succeeded);

        // 1. Missing or whitespace config -> SkippedNoUserIdConfigured
        Assert.Equal(
            BootstrapAdminStatus.SkippedNoUserIdConfigured,
            await BootstrapAdminInitializer.InitializeAsync(roleManager, userManager, null));
        Assert.Equal(
            BootstrapAdminStatus.SkippedNoUserIdConfigured,
            await BootstrapAdminInitializer.InitializeAsync(roleManager, userManager, "   "));

        // 2. Invalid or empty GUID -> SkippedInvalidUserId
        Assert.Equal(
            BootstrapAdminStatus.SkippedInvalidUserId,
            await BootstrapAdminInitializer.InitializeAsync(roleManager, userManager, "not-a-guid"));
        Assert.Equal(
            BootstrapAdminStatus.SkippedInvalidUserId,
            await BootstrapAdminInitializer.InitializeAsync(roleManager, userManager, Guid.Empty.ToString()));

        // 3. Nonexistent, inactive, or deleted user -> TargetUserNotFoundOrInactive
        Assert.Equal(
            BootstrapAdminStatus.TargetUserNotFoundOrInactive,
            await BootstrapAdminInitializer.InitializeAsync(roleManager, userManager, Guid.NewGuid().ToString()));
        Assert.Equal(
            BootstrapAdminStatus.TargetUserNotFoundOrInactive,
            await BootstrapAdminInitializer.InitializeAsync(roleManager, userManager, inactiveUser.Id.ToString()));
        Assert.Equal(
            BootstrapAdminStatus.TargetUserNotFoundOrInactive,
            await BootstrapAdminInitializer.InitializeAsync(roleManager, userManager, deletedUser.Id.ToString()));

        Assert.Empty(await userManager.GetUsersInRoleAsync(IdentityRoleInitializer.AdminRole));

        // 4. Valid active user receives Admin while preserving Student and Instructor roles
        Assert.Equal(
            BootstrapAdminStatus.Succeeded,
            await BootstrapAdminInitializer.InitializeAsync(roleManager, userManager, activeTarget.Id.ToString()));

        var targetRoles = await userManager.GetRolesAsync(activeTarget);
        Assert.Equal(3, targetRoles.Count);
        Assert.Contains(IdentityRoleInitializer.StudentRole, targetRoles);
        Assert.Contains(IdentityRoleInitializer.InstructorRole, targetRoles);
        Assert.Contains(IdentityRoleInitializer.AdminRole, targetRoles);

        // 5. Once an Admin exists, pointing to another user changes nothing
        Assert.Equal(
            BootstrapAdminStatus.AdminAlreadyExists,
            await BootstrapAdminInitializer.InitializeAsync(roleManager, userManager, secondCandidate.Id.ToString()));

        Assert.Equal(
            [IdentityRoleInitializer.StudentRole],
            (await userManager.GetRolesAsync(secondCandidate)).ToArray());
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task ProgramStartup_BootstrapsFirstAdmin_InDevelopmentAndProduction_AndSkipsWhenAdminExists(
        string environmentName)
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        connection.CreateFunction<string?, int?>("LEN", value => value?.Length, isDeterministic: true);
        connection.CreateFunction<string?, int>("ISJSON", value =>
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return 0;
            }

            try
            {
                using var _ = JsonDocument.Parse(value);
                return 1;
            }
            catch (JsonException)
            {
                return 0;
            }
        }, isDeterministic: true);

        var firstCandidate = TestDbFactory.CreateUser("first_admin_candidate");
        var secondCandidate = TestDbFactory.CreateUser("second_admin_candidate");

        // Pre-seed users and roles on the isolated SQLite DB before starting the app
        var seedOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        await using (var seedDb = new ApplicationDbContext(seedOptions))
        {
            await seedDb.Database.EnsureCreatedAsync();
            using var seedProvider = CreateIdentityServiceProvider(seedDb);
            using var seedScope = seedProvider.CreateScope();
            var roleManager = seedScope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            var userManager = seedScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            await IdentityRoleInitializer.InitializeAsync(roleManager);
            Assert.True((await userManager.CreateAsync(firstCandidate, "Password123")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(firstCandidate, IdentityRoleInitializer.StudentRole)).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(firstCandidate, IdentityRoleInitializer.InstructorRole)).Succeeded);

            Assert.True((await userManager.CreateAsync(secondCandidate, "Password123")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(secondCandidate, IdentityRoleInitializer.StudentRole)).Succeeded);
        }

        // First startup with BootstrapAdminUserId -> promotes firstCandidate
        using (var firstFactory = CreateFactory(connection, environmentName, firstCandidate.Id.ToString()))
        {
            _ = firstFactory.Services;

            using var scope = firstFactory.Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(firstCandidate.Id.ToString());
            Assert.NotNull(user);
            var roles = await userManager.GetRolesAsync(user!);
            Assert.Contains(IdentityRoleInitializer.StudentRole, roles);
            Assert.Contains(IdentityRoleInitializer.InstructorRole, roles);
            Assert.Contains(IdentityRoleInitializer.AdminRole, roles);
        }

        // Second startup pointing to secondCandidate -> Admin already exists, no changes
        using (var secondFactory = CreateFactory(connection, environmentName, secondCandidate.Id.ToString()))
        {
            _ = secondFactory.Services;

            using var scope = secondFactory.Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var otherUser = await userManager.FindByIdAsync(secondCandidate.Id.ToString());
            Assert.NotNull(otherUser);
            var otherRoles = await userManager.GetRolesAsync(otherUser!);
            Assert.Equal([IdentityRoleInitializer.StudentRole], otherRoles.ToArray());
        }
    }

    [Fact]
    public void ConfigurationFiles_DoNotContainBootstrapAdminUserId()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(Path.GetDirectoryName(typeof(Program).Assembly.Location)!)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .Build();

        Assert.Null(config["Identity:BootstrapAdminUserId"]);
    }

    private static WebApplicationFactory<Program> CreateFactory(
        SqliteConnection connection,
        string environmentName,
        string? bootstrapAdminUserId)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environmentName);
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=(localdb)\\mssqllocaldb;Database=AreaTkTestUnused;Trusted_Connection=True;");
            builder.UseSetting("Jwt:Key", "integration-test-signing-key-at-least-32-bytes-long!");
            builder.UseSetting("Jwt:Issuer", "AreaTk.Tests");
            builder.UseSetting("Jwt:Audience", "AreaTk.Tests.Clients");
            builder.UseSetting("Identity:SeedRoles", "false");
            if (bootstrapAdminUserId is not null)
            {
                builder.UseSetting("Identity:BootstrapAdminUserId", bootstrapAdminUserId);
            }

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.RemoveAll<DbContextOptions>();
                services.RemoveAll<IMediaStorage>();

                services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseSqlite(connection));
                services.AddSingleton<IMediaStorage, FakeMediaStorage>();
            });
        });
    }
}
