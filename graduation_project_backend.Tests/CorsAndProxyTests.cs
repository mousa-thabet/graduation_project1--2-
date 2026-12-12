using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using graduation_project_backend.DTOs.Auth;
using graduation_project_backend.DTOs.Media;
using graduation_project_backend.Tests.Helpers;
using Microsoft.AspNetCore.Hosting;

namespace graduation_project_backend.Tests;

public sealed class CorsAndProxyTests
{
    [Fact]
    public async Task CorsPreflightOptions_SucceedsWithoutRedirect_AndHonorsAllowedOriginsFromEnv()
    {
        using var baseFactory = new TestWebApplicationFactory();
        using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("CORS_ALLOWED_ORIGINS", "https://frontend.areatk.test,http://localhost:3000,*");
            builder.UseSetting("ASPNETCORE_HTTPS_PORT", "7110");
        });

        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Preflight OPTIONS from allowed HTTPS origin must return 204 (not 307/308 redirect, not 405)
        using var preflightAllowed = new HttpRequestMessage(HttpMethod.Options, "/api/courses");
        preflightAllowed.Headers.Add("Origin", "https://frontend.areatk.test");
        preflightAllowed.Headers.Add("Access-Control-Request-Method", "GET");
        preflightAllowed.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        var preflightResponse = await client.SendAsync(preflightAllowed);
        Assert.Equal(HttpStatusCode.NoContent, preflightResponse.StatusCode);
        Assert.Equal(
            "https://frontend.areatk.test",
            preflightResponse.Headers.GetValues("Access-Control-Allow-Origin").Single());

        // Preflight OPTIONS from disallowed origin must NOT get Access-Control-Allow-Origin or wildcard *
        using var preflightDisallowed = new HttpRequestMessage(HttpMethod.Options, "/api/courses");
        preflightDisallowed.Headers.Add("Origin", "https://evil.example.com");
        preflightDisallowed.Headers.Add("Access-Control-Request-Method", "GET");

        var disallowedResponse = await client.SendAsync(preflightDisallowed);
        Assert.False(disallowedResponse.Headers.Contains("Access-Control-Allow-Origin"));

        // Reverse-proxied HTTPS request (X-Forwarded-Proto: https) reaches /api/courses directly without redirect
        using var proxiedCourses = new HttpRequestMessage(HttpMethod.Get, "/api/courses");
        proxiedCourses.Headers.Add("Origin", "https://frontend.areatk.test");
        proxiedCourses.Headers.Add("X-Forwarded-Proto", "https");
        proxiedCourses.Headers.Add("X-Forwarded-For", "203.0.113.10");

        var coursesResponse = await client.SendAsync(proxiedCourses);
        Assert.Equal(HttpStatusCode.OK, coursesResponse.StatusCode);
        Assert.Equal(
            "https://frontend.areatk.test",
            coursesResponse.Headers.GetValues("Access-Control-Allow-Origin").Single());

        // Authenticated JWT flow over forwarded HTTPS + CORS origin works end-to-end
        using var registerReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
        {
            Content = JsonContent.Create(new RegisterRequest
            {
                Username = "cors_user1",
                Email = "cors_user1@example.com",
                Password = "Password123",
                ConfirmPassword = "Password123",
                Terms = true
            })
        };
        registerReq.Headers.Add("Origin", "https://frontend.areatk.test");
        registerReq.Headers.Add("X-Forwarded-Proto", "https");

        var registerRes = await client.SendAsync(registerReq);
        Assert.Equal(HttpStatusCode.Created, registerRes.StatusCode);
        var auth = await registerRes.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth.Token));

        using var meReq = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        meReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        meReq.Headers.Add("Origin", "https://frontend.areatk.test");
        meReq.Headers.Add("X-Forwarded-Proto", "https");

        var meRes = await client.SendAsync(meReq);
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
        Assert.Equal(
            "https://frontend.areatk.test",
            meRes.Headers.GetValues("Access-Control-Allow-Origin").Single());

        // /health endpoint responds 200 OK
        var healthRes = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, healthRes.StatusCode);
    }

    [Fact]
    public async Task DockerNginxProxyScenario_SupportsLoginJwtExamsAndMediaWithoutRedirect()
    {
        using var baseFactory = new TestWebApplicationFactory();
        using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("CORS_ALLOWED_ORIGINS", "http://localhost:3000,http://127.0.0.1:3000");
            builder.UseSetting("HttpsRedirection:Enabled", "false");
        });

        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Simulate Nginx -> backend:8080 forwarded headers from http://localhost:3000
        client.DefaultRequestHeaders.Add("Origin", "http://localhost:3000");
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "http");
        client.DefaultRequestHeaders.Add("X-Forwarded-Host", "localhost:3000");

        var registerRes = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Username = "docker_student",
            Email = "docker_student@example.com",
            Password = "Password123",
            ConfirmPassword = "Password123",
            Terms = true
        });
        Assert.Equal(HttpStatusCode.Created, registerRes.StatusCode);

        var loginRes = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Account = "docker_student",
            Password = "Password123"
        });
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        var auth = await loginRes.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth.Token));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        var meRes = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);

        var examsRes = await client.GetAsync("/api/exams");
        Assert.Equal(HttpStatusCode.OK, examsRes.StatusCode);

        // Minimal 1x1 PNG bytes for media upload & retrieval through proxy
        var pngBytes = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+X2ZkAAAAASUVORK5CYII=");
        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(pngBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "File", "avatar.png");
        form.Add(new StringContent("Avatar"), "Purpose");

        var uploadRes = await client.PostAsync("/api/media/upload", form);
        Assert.Equal(HttpStatusCode.Created, uploadRes.StatusCode);
        var uploaded = await uploadRes.Content.ReadFromJsonAsync<MediaFileResponse>();
        Assert.NotNull(uploaded);

        var mediaContentRes = await client.GetAsync($"/api/media/{uploaded.Id}/content");
        Assert.Equal(HttpStatusCode.OK, mediaContentRes.StatusCode);
    }
}
