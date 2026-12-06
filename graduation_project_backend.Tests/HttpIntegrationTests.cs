using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using graduation_project_backend.DTOs.Auth;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.DTOs.Media;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Models.Social;
using graduation_project_backend.Tests.Helpers;
using Microsoft.IdentityModel.Tokens;

namespace graduation_project_backend.Tests;

public sealed class HttpIntegrationTests
{
    private const string TestJwtKey = "integration-test-signing-key-at-least-32-bytes-long!";
    private const string TestIssuer = "AreaTk.Tests";
    private const string TestAudience = "AreaTk.Tests.Clients";

    private static string CreateTestJwt(Guid userId, string userName, string role = "Student")
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestJwtKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: TestIssuer,
            audience: TestAudience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, userName),
                new Claim(ClaimTypes.Role, role)
            ],
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Fact]
    public async Task ProtectedEndpoints_RequireJwt_AndRejectInvalidOrDeletedUserTokens()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        // Protected routes reject unauthenticated requests with 401
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/feed")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/notifications")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users/me/profile")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/study-rooms")).StatusCode);

        // Public routes allow anonymous requests
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/communities")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/posts")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/search?q=study")).StatusCode);

        // Invalid token is rejected with 401
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not.a.valid.jwt");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);

        // Register a user over HTTP -> 201 + JWT -> access /api/auth/me -> 200
        client.DefaultRequestHeaders.Authorization = null;
        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Username = "http_user1",
            Email = "http_user1@example.com",
            Password = "Password123",
            ConfirmPassword = "Password123",
            Terms = true
        });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var authPayload = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(authPayload);
        Assert.False(string.IsNullOrWhiteSpace(authPayload!.Token));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authPayload.Token);
        var meResponse = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);

        // Soft-deleted user's validly signed JWT is rejected by OnTokenValidated
        var deletedUser = TestDbFactory.CreateUser("deleted_jwt_user", isDeleted: true);
        await factory.SeedAsync(async db =>
        {
            db.Users.Add(deletedUser);
            await db.SaveChangesAsync();
        });

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(deletedUser.Id, deletedUser.UserName!));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task ModelStateValidation_Returns400_ForInvalidPayloadsAndQueries()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        // Invalid RegisterRequest model state -> 400
        var invalidRegister = await client.PostAsJsonAsync("/api/auth/register", new
        {
            username = "u",
            email = "not-an-email",
            password = "short",
            confirmPassword = "short",
            terms = true
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidRegister.StatusCode);

        // Empty search query -> 400
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/search?q=")).StatusCode);

        // Register user & send invalid CreatePostRequest (empty text) -> 400
        var user = TestDbFactory.CreateUser("validator_user");
        await factory.SeedAsync(async db =>
        {
            db.Users.Add(user);
            await db.SaveChangesAsync();
        });

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(user.Id, user.UserName!));

        var invalidPost = await client.PostAsJsonAsync("/api/posts", new CreatePostRequest
        {
            Section = "Study",
            Type = "Post",
            Text = ""
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidPost.StatusCode);
    }

    [Fact]
    public async Task PostsEndpoints_EnforceMutualBlockOverHttp_WhilePreservingGuestAccess()
    {
        using var factory = new TestWebApplicationFactory();

        var alice = TestDbFactory.CreateUser("alice_http");
        var bob = TestDbFactory.CreateUser("bob_http");
        var community = TestDbFactory.CreateCommunity("Math");
        var branch = TestDbFactory.CreateBranch(community.Id, "Algebra");

        var now = DateTime.UtcNow;
        var alicePost = new Post { Id = Guid.NewGuid(), AuthorId = alice.Id, Section = PostSection.Community, Type = PostType.Post, CommunityId = community.Id, BranchId = branch.Id, Text = "Alice algebra post", CreatedAtUtc = now.AddMinutes(-1) };
        var bobPost = new Post { Id = Guid.NewGuid(), AuthorId = bob.Id, Section = PostSection.Community, Type = PostType.Post, CommunityId = community.Id, BranchId = branch.Id, Text = "Bob algebra post", CreatedAtUtc = now.AddMinutes(-2) };

        await factory.SeedAsync(async db =>
        {
            db.Users.AddRange(alice, bob);
            db.Communities.Add(community);
            db.Branches.Add(branch);
            db.Posts.AddRange(alicePost, bobPost);
            db.Blocks.Add(new Block
            {
                Id = Guid.NewGuid(),
                BlockerId = alice.Id,
                BlockedUserId = bob.Id,
                CreatedAtUtc = now
            });
            await db.SaveChangesAsync();
        });

        using var client = factory.CreateClient();

        // Guest sees both posts across all 4 read endpoints
        var guestPosts = await client.GetFromJsonAsync<PagedResponse<PostResponse>>("/api/posts");
        Assert.Equal(2, guestPosts!.TotalCount);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/posts/{bobPost.Id}")).StatusCode);

        // Alice (blocker) sees only her own post across all 4 endpoints
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(alice.Id, alice.UserName!));

        var alicePosts = await client.GetFromJsonAsync<PagedResponse<PostResponse>>("/api/posts");
        Assert.Equal([alicePost.Id], alicePosts!.Items.Select(p => p.Id));

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/posts/{alicePost.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/posts/{bobPost.Id}")).StatusCode);

        var aliceCommunityPosts = await client.GetFromJsonAsync<PagedResponse<PostResponse>>($"/api/communities/{community.Id}/posts");
        Assert.Equal([alicePost.Id], aliceCommunityPosts!.Items.Select(p => p.Id));

        var aliceBranchPosts = await client.GetFromJsonAsync<PagedResponse<PostResponse>>($"/api/communities/{community.Id}/branches/{branch.Id}/posts");
        Assert.Equal([alicePost.Id], aliceBranchPosts!.Items.Select(p => p.Id));

        // Bob (blocked) sees only his own post and receives 404 on Alice's post
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(bob.Id, bob.UserName!));

        var bobPosts = await client.GetFromJsonAsync<PagedResponse<PostResponse>>("/api/posts");
        Assert.Equal([bobPost.Id], bobPosts!.Items.Select(p => p.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/posts/{alicePost.Id}")).StatusCode);
    }

    [Fact]
    public async Task AuthRateLimiter_RejectsEleventhRapidRequestWith429()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        for (var i = 0; i < 10; i++)
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
            {
                Account = "nonexistent",
                Password = "WrongPassword1"
            });
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        var limitedResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Account = "nonexistent",
            Password = "WrongPassword1"
        });
        Assert.Equal(HttpStatusCode.TooManyRequests, limitedResponse.StatusCode);
    }

    [Fact]
    public async Task DevelopmentCors_AllowsViteLocalhostOrigin_AndRejectsUntrustedOrigin()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        using var allowedPreflight = new HttpRequestMessage(HttpMethod.Options, "/api/posts");
        allowedPreflight.Headers.Add("Origin", "http://localhost:5173");
        allowedPreflight.Headers.Add("Access-Control-Request-Method", "GET");

        var allowedResponse = await client.SendAsync(allowedPreflight);
        Assert.True(
            allowedResponse.Headers.TryGetValues("Access-Control-Allow-Origin", out var allowedOrigins)
            && allowedOrigins.Contains("http://localhost:5173"));
        Assert.DoesNotContain("*", allowedOrigins);
        Assert.False(allowedResponse.Headers.Contains("Access-Control-Allow-Credentials"));

        using var untrustedPreflight = new HttpRequestMessage(HttpMethod.Options, "/api/posts");
        untrustedPreflight.Headers.Add("Origin", "https://evil.example.com");
        untrustedPreflight.Headers.Add("Access-Control-Request-Method", "GET");

        var untrustedResponse = await client.SendAsync(untrustedPreflight);
        Assert.False(untrustedResponse.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task MediaUpload_MultipartFormData_ReturnsCamelCaseJson_AndServesContentWithNoSniff()
    {
        using var factory = new TestWebApplicationFactory();
        var user = TestDbFactory.CreateUser("media_http_user");
        await factory.SeedAsync(async db =>
        {
            db.Users.Add(user);
            await db.SaveChangesAsync();
        });

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateTestJwt(user.Id, user.UserName!));

        byte[] pngHeader =
        [
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
            0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52
        ];

        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(pngHeader);
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
        form.Add(fileContent, "file", "avatar.png");
        form.Add(new StringContent("Avatar"), "purpose");

        var uploadResponse = await client.PostAsync("/api/media/upload", form);
        Assert.Equal(HttpStatusCode.Created, uploadResponse.StatusCode);

        var rawJson = await uploadResponse.Content.ReadAsStringAsync();
        using (var doc = JsonDocument.Parse(rawJson))
        {
            Assert.True(doc.RootElement.TryGetProperty("originalFileName", out _));
            Assert.True(doc.RootElement.TryGetProperty("contentUrl", out _));
            Assert.False(doc.RootElement.TryGetProperty("OriginalFileName", out _));
            Assert.False(doc.RootElement.TryGetProperty("storageKey", out _));
        }

        var media = await uploadResponse.Content.ReadFromJsonAsync<MediaFileResponse>();
        Assert.NotNull(media);

        var contentResponse = await client.GetAsync(media!.ContentUrl);
        Assert.Equal(HttpStatusCode.OK, contentResponse.StatusCode);
        Assert.Equal("nosniff", contentResponse.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(pngHeader, await contentResponse.Content.ReadAsByteArrayAsync());
    }
}
