using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using graduation_project_backend.DTOs.Auth;
using graduation_project_backend.Models.User;
using graduation_project_backend.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace graduation_project_backend.Tests;

public sealed class JwtTokenLifetimeTests
{
    [Fact]
    public async Task Login_IssuesJwtAccessToken_With60MinuteExpiration_AndPreservesJwtSettings()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var user = TestDbFactory.CreateUser("jwt_lifetime_user");
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.True((await userManager.CreateAsync(user, "Password123")).Succeeded);
        }

        var beforeLoginUtc = DateTimeOffset.UtcNow;
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Account = user.UserName!,
            Password = "Password123"
        });
        var afterLoginUtc = DateTimeOffset.UtcNow;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(payload);
        Assert.False(string.IsNullOrWhiteSpace(payload.Token));

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(payload.Token);

        Assert.Equal("AreaTk.Tests", jwt.Issuer);
        Assert.Contains("AreaTk.Tests.Clients", jwt.Audiences);
        Assert.Equal(SecurityAlgorithms.HmacSha256, jwt.SignatureAlgorithm);

        // Verify exp claim is 60 minutes from issuance (with small tolerance for execution time & second truncation).
        var expectedMinExp = beforeLoginUtc.AddMinutes(60).ToUnixTimeSeconds() - 1;
        var expectedMaxExp = afterLoginUtc.AddMinutes(60).ToUnixTimeSeconds() + 1;
        var expClaim = jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Exp).Value;
        var expUnixSeconds = long.Parse(expClaim);

        Assert.InRange(expUnixSeconds, expectedMinExp, expectedMaxExp);

        // Verify AuthResponse.ExpiresAt aligns with the token's exp claim.
        var responseExpUnixSeconds = payload.ExpiresAt / 1000;
        Assert.Equal(expUnixSeconds, responseExpUnixSeconds);
    }

    [Fact]
    public void AppSettings_ConfiguresAccessTokenMinutes_To60()
    {
        var appSettingsPath = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "graduation_project_backend",
            "appsettings.json");

        Assert.True(File.Exists(appSettingsPath), $"Expected appsettings.json at {appSettingsPath}");

        using var doc = JsonDocument.Parse(File.ReadAllText(appSettingsPath));
        var minutes = doc.RootElement
            .GetProperty("Jwt")
            .GetProperty("AccessTokenMinutes")
            .GetInt32();

        Assert.Equal(60, minutes);
    }
}
