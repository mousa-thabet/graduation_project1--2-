using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Auth;
using graduation_project_backend.Models.User;
using graduation_project_backend.Services;
using graduation_project_backend.Tests.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace graduation_project_backend.Tests;

public sealed class IdentityRolesTests
{
    private const string TestJwtKey = "integration-test-signing-key-at-least-32-bytes-long!";
    private const string TestIssuer = "AreaTk.Tests";
    private const string TestAudience = "AreaTk.Tests.Clients";

    private static string CreateTestJwt(Guid userId, string userName, params string[] roles)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestJwtKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, userName)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var token = new JwtSecurityToken(
            issuer: TestIssuer,
            audience: TestAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Fact]
    public async Task IdentityRoleInitializer_CreatesExpectedRolesIdempotently_WithoutDuplicates()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(testDb.Context);
        services
            .AddIdentity<ApplicationUser, IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        // Pre-seed Student and Admin to simulate existing roles
        var existingStudent = new IdentityRole<Guid>("Student");
        var existingAdmin = new IdentityRole<Guid>("Admin");
        Assert.True((await roleManager.CreateAsync(existingStudent)).Succeeded);
        Assert.True((await roleManager.CreateAsync(existingAdmin)).Succeeded);

        // Run initializer twice
        await IdentityRoleInitializer.InitializeAsync(roleManager);
        await IdentityRoleInitializer.InitializeAsync(roleManager);

        var roles = await testDb.Context.Roles
            .AsNoTracking()
            .OrderBy(role => role.Name)
            .ToListAsync();

        Assert.Equal(3, roles.Count);
        Assert.Equal(["Admin", "Instructor", "Student"], roles.Select(r => r.Name!).ToArray());

        // Existing role IDs remain unchanged
        Assert.Equal(existingStudent.Id, roles.Single(r => r.Name == "Student").Id);
        Assert.Equal(existingAdmin.Id, roles.Single(r => r.Name == "Admin").Id);
    }

    [Fact]
    public async Task InstructorRole_CannotBeSelfAssigned_AndCanOnlyBeGrantedByAdmin()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        // Seed Student, Admin, dual-role Admin, and ensure roles exist
        var admin = TestDbFactory.CreateUser("role_admin");
        var dualAdmin = TestDbFactory.CreateUser("dual_role_admin");
        var student = TestDbFactory.CreateUser("role_student");
        var untouchedStudent = TestDbFactory.CreateUser("untouched_student");

        using (var scope = factory.Services.CreateScope())
        {
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            await IdentityRoleInitializer.InitializeAsync(roleManager);

            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.True((await userManager.CreateAsync(admin, "Password123")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(admin, IdentityRoleInitializer.AdminRole)).Succeeded);
            Assert.True((await userManager.CreateAsync(dualAdmin, "Password123")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(dualAdmin, IdentityRoleInitializer.StudentRole)).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(dualAdmin, IdentityRoleInitializer.AdminRole)).Succeeded);
            Assert.True((await userManager.CreateAsync(student, "Password123")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(student, IdentityRoleInitializer.StudentRole)).Succeeded);
            Assert.True((await userManager.CreateAsync(untouchedStudent, "Password123")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(untouchedStudent, IdentityRoleInitializer.StudentRole)).Succeeded);
        }

        // Newly registered user receives only Student role, not Instructor
        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Username = "new_student_user",
            Email = "new_student_user@example.com",
            Password = "Password123",
            ConfirmPassword = "Password123",
            Terms = true
        });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
        var registered = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(registered);
        Assert.Equal(["Student"], registered!.User.Roles.ToArray());

        // Anonymous caller is rejected with 401
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PostAsync($"/api/users/{student.Id}/roles/instructor", null)).StatusCode);

        // Regular Student cannot grant Instructor role to self or others -> 403 Forbidden
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(student.Id, student.UserName!, IdentityRoleInitializer.StudentRole));

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.PostAsync($"/api/users/{student.Id}/roles/instructor", null)).StatusCode);

        // Instructor (non-Admin) also cannot grant Instructor role -> 403 Forbidden
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(student.Id, student.UserName!, IdentityRoleInitializer.InstructorRole));

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.PostAsync($"/api/users/{student.Id}/roles/instructor", null)).StatusCode);

        // Admin promotes Student to Instructor -> Student role is removed and replaced with Instructor only
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(admin.Id, admin.UserName!, IdentityRoleInitializer.AdminRole));

        var grantResponse = await client.PostAsync($"/api/users/{student.Id}/roles/instructor", null);
        Assert.Equal(HttpStatusCode.OK, grantResponse.StatusCode);
        var updatedUser = await grantResponse.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(updatedUser);
        Assert.Equal([IdentityRoleInitializer.InstructorRole], updatedUser!.Roles.ToArray());

        // Re-granting is idempotent and does not duplicate roles
        var repeatGrantResponse = await client.PostAsync($"/api/users/{student.Id}/roles/instructor", null);
        Assert.Equal(HttpStatusCode.OK, repeatGrantResponse.StatusCode);
        var repeatedUser = await repeatGrantResponse.Content.ReadFromJsonAsync<UserResponse>();
        Assert.Equal([IdentityRoleInitializer.InstructorRole], repeatedUser!.Roles.ToArray());

        // Admin users (single or multi-role) cannot be converted to Instructor -> 409 Conflict and Admin role preserved
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PostAsync($"/api/users/{admin.Id}/roles/instructor", null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PostAsync($"/api/users/{dualAdmin.Id}/roles/instructor", null)).StatusCode);

        // Inactive or deleted users cannot be granted Instructor role -> 404
        var deletedStudent = TestDbFactory.CreateUser("deleted_student", isDeleted: true);
        await factory.SeedAsync(async db =>
        {
            db.Users.Add(deletedStudent);
            await db.SaveChangesAsync();
        });
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.PostAsync($"/api/users/{deletedStudent.Id}/roles/instructor", null)).StatusCode);

        // Invalid userId and missing user return 400 and 404
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync("/api/users/not-a-guid/roles/instructor", null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.PostAsync($"/api/users/{Guid.NewGuid()}/roles/instructor", null)).StatusCode);

        // Verify untouched regular student keeps Student role and Admin users preserve Admin without Instructor
        using (var verifyScope = factory.Services.CreateScope())
        {
            var userManager = verifyScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var untouchedUserEntity = await userManager.FindByIdAsync(untouchedStudent.Id.ToString());
            var adminEntity = await userManager.FindByIdAsync(admin.Id.ToString());
            var dualAdminEntity = await userManager.FindByIdAsync(dualAdmin.Id.ToString());

            Assert.Equal([IdentityRoleInitializer.StudentRole], (await userManager.GetRolesAsync(untouchedUserEntity!)).ToArray());
            Assert.Equal([IdentityRoleInitializer.AdminRole], (await userManager.GetRolesAsync(adminEntity!)).ToArray());
            var dualAdminRoles = await userManager.GetRolesAsync(dualAdminEntity!);
            Assert.Contains(IdentityRoleInitializer.AdminRole, dualAdminRoles);
            Assert.DoesNotContain(IdentityRoleInitializer.InstructorRole, dualAdminRoles);
        }

        // Student logging in now receives Instructor claim only and satisfies InstructorOnly policy
        client.DefaultRequestHeaders.Authorization = null;
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Account = student.UserName!,
            Password = "Password123"
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loginPayload = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal([IdentityRoleInitializer.InstructorRole], loginPayload!.User.Roles.ToArray());

        using var scopeAfter = factory.Services.CreateScope();
        var authService = scopeAfter.ServiceProvider.GetRequiredService<IAuthorizationService>();
        var instructorPrincipal = new ClaimsPrincipal(new ClaimsIdentity(
            loginPayload.User.Roles.Select(role => new Claim(ClaimTypes.Role, role)),
            "Bearer"));
        Assert.True((await authService.AuthorizeAsync(instructorPrincipal, "InstructorOnly")).Succeeded);

        var studentOnlyPrincipal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, IdentityRoleInitializer.StudentRole)],
            "Bearer"));
        Assert.False((await authService.AuthorizeAsync(studentOnlyPrincipal, "InstructorOnly")).Succeeded);
    }

    [Fact]
    public async Task AdminRole_CannotBeSelfAssigned_AndCanOnlyBeGrantedByAdmin_Idempotently()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var admin = TestDbFactory.CreateUser("admin_actor");
        var targetUser = TestDbFactory.CreateUser("target_user");
        var otherStudent = TestDbFactory.CreateUser("other_student");

        using (var scope = factory.Services.CreateScope())
        {
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            await IdentityRoleInitializer.InitializeAsync(roleManager);

            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.True((await userManager.CreateAsync(admin, "Password123")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(admin, IdentityRoleInitializer.AdminRole)).Succeeded);
            Assert.True((await userManager.CreateAsync(targetUser, "Password123")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(targetUser, IdentityRoleInitializer.StudentRole)).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(targetUser, IdentityRoleInitializer.InstructorRole)).Succeeded);
            Assert.True((await userManager.CreateAsync(otherStudent, "Password123")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(otherStudent, IdentityRoleInitializer.StudentRole)).Succeeded);
        }

        // Anonymous caller -> 401
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PostAsync($"/api/users/{targetUser.Id}/roles/admin", null)).StatusCode);

        // Student cannot grant Admin role to self or another user -> 403 Forbidden
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(otherStudent.Id, otherStudent.UserName!, IdentityRoleInitializer.StudentRole));

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.PostAsync($"/api/users/{otherStudent.Id}/roles/admin", null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.PostAsync($"/api/users/{targetUser.Id}/roles/admin", null)).StatusCode);

        // Instructor (non-Admin) cannot grant Admin role -> 403 Forbidden
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(targetUser.Id, targetUser.UserName!, IdentityRoleInitializer.StudentRole, IdentityRoleInitializer.InstructorRole));

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.PostAsync($"/api/users/{targetUser.Id}/roles/admin", null)).StatusCode);

        // Admin grants Admin role -> preserves existing roles and adds Admin
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(admin.Id, admin.UserName!, IdentityRoleInitializer.AdminRole));

        var grantResponse = await client.PostAsync($"/api/users/{targetUser.Id}/roles/admin", null);
        Assert.Equal(HttpStatusCode.OK, grantResponse.StatusCode);
        var updatedUser = await grantResponse.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(updatedUser);
        Assert.Equal(3, updatedUser!.Roles.Count);
        Assert.Contains(IdentityRoleInitializer.StudentRole, updatedUser.Roles);
        Assert.Contains(IdentityRoleInitializer.InstructorRole, updatedUser.Roles);
        Assert.Contains(IdentityRoleInitializer.AdminRole, updatedUser.Roles);

        // Idempotent when called again on an existing Admin
        var repeatResponse = await client.PostAsync($"/api/users/{targetUser.Id}/roles/admin", null);
        Assert.Equal(HttpStatusCode.OK, repeatResponse.StatusCode);
        var repeatedUser = await repeatResponse.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(repeatedUser);
        Assert.Equal(3, repeatedUser!.Roles.Count);

        // Deleted/inactive, missing, and invalid userId checks
        var deletedUser = TestDbFactory.CreateUser("deleted_admin_target", isDeleted: true);
        await factory.SeedAsync(async db =>
        {
            db.Users.Add(deletedUser);
            await db.SaveChangesAsync();
        });
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.PostAsync($"/api/users/{deletedUser.Id}/roles/admin", null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.PostAsync($"/api/users/{Guid.NewGuid()}/roles/admin", null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync("/api/users/not-a-guid/roles/admin", null)).StatusCode);
    }
}
