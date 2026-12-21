using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Services;
using graduation_project_backend.Tests.Helpers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace graduation_project_backend.Tests;

public sealed class RequestCancellationTests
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
    public async Task Services_HonorCancellationToken_WhenRequestIsCanceled()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var user = TestDbFactory.CreateUser("profile_user");
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var postService = new PostService(db, new FakeContentModerationService());
        var profileService = new UserProfileService(db);

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            postService.GetPostsAsync(
                1,
                50,
                PostSection.Study,
                authorId: user.Id,
                currentUserId: user.Id,
                cancellationToken: cts.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            profileService.GetPublicProfileAsync(user.Id, user.Id, cts.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            profileService.GetMyProfileAsync(user.Id, ["Student"], cts.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            profileService.GetMyStudyProfileAsync(user.Id, cts.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            profileService.GetMyCommunityProfileAsync(user.Id, cts.Token));
    }

    [Fact]
    public async Task HttpPipeline_HandlesClientRequestAborted_WithoutSwallowingInternalCancellation_AcrossRoles()
    {
        using var baseFactory = new TestWebApplicationFactory();
        var student = TestDbFactory.CreateUser("student_acc");
        var instructor = TestDbFactory.CreateUser("instructor_acc");
        var admin = TestDbFactory.CreateUser("admin_acc");

        await baseFactory.SeedAsync(async db =>
        {
            db.Users.AddRange(student, instructor, admin);
            db.Posts.Add(new Post
            {
                Id = Guid.NewGuid(),
                AuthorId = student.Id,
                Section = PostSection.Study,
                Type = PostType.Post,
                Text = "My study note",
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        });

        var loggerProvider = new CollectingLoggerProvider();

        using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging =>
            {
                logging.AddProvider(loggerProvider);
            });
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IStartupFilter>(new CancellationTestStartupFilter());
            });
        });

        using var client = factory.CreateClient();

        // Repeated navigation to account endpoints works across Student, Instructor, and Admin roles
        var rolesAndUsers = new[]
        {
            (student, "Student"),
            (instructor, "Instructor"),
            (admin, "Admin")
        };

        foreach (var (account, role) in rolesAndUsers)
        {
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", CreateTestJwt(account.Id, account.UserName!, role));

            for (var attempt = 0; attempt < 2; attempt++)
            {
                Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/users/me/profile")).StatusCode);
                Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/users/me/study-profile")).StatusCode);
                Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/users/me/community-profile")).StatusCode);
                Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/users/{account.Id}")).StatusCode);
                Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/posts?page=1&pageSize=50&section=Study&authorId={account.Id}")).StatusCode);
                Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/posts?page=1&pageSize=50&section=Community&authorId={account.Id}")).StatusCode);
            }
        }

        // Simulated client disconnect on My Account endpoints returns 499 cleanly without 500 or Error log from pipeline
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CreateTestJwt(student.Id, student.UserName!, "Student"));
        client.DefaultRequestHeaders.Add("X-Test-Simulate-Abort", "true");

        var abortedPostsResponse = await client.GetAsync($"/api/posts?page=1&pageSize=50&section=Study&authorId={student.Id}");
        Assert.Equal((HttpStatusCode)499, abortedPostsResponse.StatusCode);

        var abortedPublicProfileResponse = await client.GetAsync($"/api/users/{student.Id}");
        Assert.Equal((HttpStatusCode)499, abortedPublicProfileResponse.StatusCode);

        Assert.DoesNotContain(
            loggerProvider.Entries,
            entry => entry.Level >= LogLevel.Error && entry.Message.Contains("unhandled exception", StringComparison.OrdinalIgnoreCase));

        // Internal (non-RequestAborted) OperationCanceledException is NOT swallowed as 499 (bubbles to 500 handler)
        client.DefaultRequestHeaders.Remove("X-Test-Simulate-Abort");
        var internalCancelResponse = await client.GetAsync("/__test/internal-cancel");
        Assert.Equal(HttpStatusCode.InternalServerError, internalCancelResponse.StatusCode);
    }

    private sealed class CancellationTestStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return app =>
            {
                app.Use(async (context, nxt) =>
                {
                    if (context.Request.Headers.ContainsKey("X-Test-Simulate-Abort"))
                    {
                        using var cts = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
                        cts.Cancel();
                        context.RequestAborted = cts.Token;
                        await nxt(context);
                        return;
                    }

                    await nxt(context);
                });
                next(app);
                app.Use(async (context, nxt) =>
                {
                    if (context.Request.Path == "/__test/internal-cancel")
                    {
                        throw new TaskCanceledException("Simulated internal cancellation");
                    }

                    await nxt(context);
                });
            };
        }
    }

    private sealed class CollectingLoggerProvider : ILoggerProvider
    {
        public ConcurrentQueue<(LogLevel Level, string Message)> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) => new CollectingLogger(Entries);

        public void Dispose()
        {
        }

        private sealed class CollectingLogger(ConcurrentQueue<(LogLevel Level, string Message)> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                entries.Enqueue((logLevel, formatter(state, exception)));
            }
        }
    }
}
