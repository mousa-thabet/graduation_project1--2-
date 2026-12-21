using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using graduation_project_backend.Controllers;
using graduation_project_backend.DTOs.Content;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Interfaces;
using graduation_project_backend.Services.Moderation;
using graduation_project_backend.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace graduation_project_backend.Tests;

public sealed class CommentModerationTests
{
    [Fact]
    public async Task AddComment_CleanText_SucceedsSavesCommentAndCreatesNotification()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var author = TestDbFactory.CreateUser("post_author");
        var commenter = TestDbFactory.CreateUser("commenter");
        db.Users.AddRange(author, commenter);

        var post = CreatePost(author.Id);
        db.Posts.Add(post);
        await db.SaveChangesAsync();

        string? capturedBody = null;
        string? capturedAuth = null;
        var handler = new StubHttpMessageHandler((request, _) =>
        {
            capturedAuth = request.Headers.Authorization?.ToString();
            capturedBody = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return Task.FromResult(JsonResponse(HttpStatusCode.OK, """{"results":[{"flagged":false}]}"""));
        });

        var moderationService = CreateOpenAiModerationService(handler, apiKey: "test-fake-key");
        var postService = new PostService(db, moderationService);

        var result = await postService.AddCommentAsync(
            commenter.Id,
            post.Id,
            new CreateCommentRequest { Text = "شرح ممتاز ومفيد جدًا!" });

        Assert.Equal(CommentMutationStatus.Succeeded, result.Status);
        Assert.NotNull(result.Comment);
        Assert.Equal(1, await db.Comments.CountAsync());
        Assert.Equal(1, await db.Notifications.CountAsync());
        Assert.Equal("Bearer test-fake-key", capturedAuth);
        Assert.NotNull(capturedBody);
        using var doc = JsonDocument.Parse(capturedBody);
        Assert.Equal("omni-moderation-latest", doc.RootElement.GetProperty("model").GetString());
    }

    [Fact]
    public async Task AddComment_OpenAiFlagsContent_Returns400AndDoesNotSaveOrNotify()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var author = TestDbFactory.CreateUser("post_author");
        var commenter = TestDbFactory.CreateUser("commenter");
        db.Users.AddRange(author, commenter);

        var post = CreatePost(author.Id);
        db.Posts.Add(post);
        await db.SaveChangesAsync();

        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK, """{"results":[{"flagged":true}]}""")));

        var moderationService = CreateOpenAiModerationService(handler, apiKey: "test-fake-key");
        var postService = new PostService(db, moderationService);
        var controller = CreatePostsController(postService, commenter.Id);

        var actionResult = await controller.AddComment(
            post.Id.ToString(),
            new CreateCommentRequest { Text = "Subtle toxic remark flagged by upstream" },
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);
        Assert.Equal(0, await db.Comments.CountAsync());
        Assert.Equal(0, await db.Notifications.CountAsync());
    }

    [Fact]
    public async Task UpdateComment_AbusiveContent_Returns400AndKeepsOriginalText()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var author = TestDbFactory.CreateUser("post_author");
        var commenter = TestDbFactory.CreateUser("commenter");
        db.Users.AddRange(author, commenter);

        var post = CreatePost(author.Id);
        var existingComment = new Comment
        {
            Id = Guid.NewGuid(),
            PostId = post.Id,
            AuthorId = commenter.Id,
            Text = "Original clean comment",
            CreatedAtUtc = DateTime.UtcNow
        };
        db.Posts.Add(post);
        db.Comments.Add(existingComment);
        await db.SaveChangesAsync();

        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK, """{"results":[{"flagged":true}]}""")));

        var moderationService = CreateOpenAiModerationService(handler, apiKey: "test-fake-key");
        var postService = new PostService(db, moderationService);
        var controller = CreateCommentsController(postService, commenter.Id);

        var actionResult = await controller.UpdateComment(
            existingComment.Id.ToString(),
            new UpdateCommentRequest { Text = "Edited into abusive text" },
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);

        var stored = await db.Comments.AsNoTracking().SingleAsync(c => c.Id == existingComment.Id);
        Assert.Equal("Original clean comment", stored.Text);
        Assert.Null(stored.UpdatedAtUtc);
    }

    [Fact]
    public async Task AddComment_OpenAiUnavailable_Returns503WithoutSavingOrNotifying()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var author = TestDbFactory.CreateUser("post_author");
        var commenter = TestDbFactory.CreateUser("commenter");
        db.Users.AddRange(author, commenter);

        var post = CreatePost(author.Id);
        db.Posts.Add(post);
        await db.SaveChangesAsync();

        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromException<HttpResponseMessage>(new HttpRequestException("Upstream unreachable")));

        var moderationService = CreateOpenAiModerationService(handler, apiKey: "test-fake-key");
        var postService = new PostService(db, moderationService);
        var controller = CreatePostsController(postService, commenter.Id);

        var actionResult = await controller.AddComment(
            post.Id.ToString(),
            new CreateCommentRequest { Text = "تعليق سليم لكن الخدمة متعطلة" },
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, objectResult.StatusCode);
        Assert.Equal(0, await db.Comments.CountAsync());
        Assert.Equal(0, await db.Notifications.CountAsync());
    }

    [Fact]
    public async Task OpenAiModerationService_MissingApiKey_ReturnsUnavailable()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            throw new InvalidOperationException("HTTP call should not be attempted without API key."));

        var service = CreateOpenAiModerationService(handler, apiKey: "");
        var result = await service.ModerateAsync("Clean comment");

        Assert.Equal(ModerationDecision.Unavailable, result.Decision);
    }

    [Fact]
    public async Task AddComment_LocalFilterFlagsEvasiveProfanity_DoesNotSaveOrNotify()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var author = TestDbFactory.CreateUser("post_author");
        var commenter = TestDbFactory.CreateUser("commenter");
        db.Users.AddRange(author, commenter);

        var post = CreatePost(author.Id);
        db.Posts.Add(post);
        await db.SaveChangesAsync();

        var handler = new StubHttpMessageHandler((_, _) =>
            throw new InvalidOperationException("Local filter should block obvious profanity before calling OpenAI."));

        var moderationService = CreateOpenAiModerationService(handler, apiKey: "test-fake-key");
        var postService = new PostService(db, moderationService);

        var result = await postService.AddCommentAsync(
            commenter.Id,
            post.Id,
            new CreateCommentRequest { Text = "أنت كَـلْـب وغبـــي" });

        Assert.Equal(CommentMutationStatus.ContentRejected, result.Status);
        Assert.Equal(0, await db.Comments.CountAsync());
        Assert.Equal(0, await db.Notifications.CountAsync());
    }

    [Theory]
    [InlineData("كلب", true)]
    [InlineData("الكلب", true)]
    [InlineData("كَلْب", true)]
    [InlineData("كـلـب", true)]
    [InlineData("ك ل ب", true)]
    [InlineData("f.u.c.k", true)]
    [InlineData("f u c k", true)]
    [InlineData("shiiiit", true)]
    [InlineData("This is a classic assessment class", false)]
    [InlineData("Hello, great explanation!", false)]
    [InlineData("درس مفيد جدا شكرا لك على الشرح الرائع", false)]
    [InlineData("ممتاز، استمر في نشر المحتوى التعليمي", false)]
    [InlineData("455 123 789", false)]
    public void LocalProfanityFilter_MatchesAbusiveAndAvoidsFalsePositives(string text, bool expectedFlagged)
    {
        Assert.Equal(expectedFlagged, LocalProfanityFilter.ContainsAbusiveContent(text));
    }

    private static Post CreatePost(Guid authorId) => new()
    {
        Id = Guid.NewGuid(),
        AuthorId = authorId,
        Section = PostSection.Study,
        Type = PostType.Post,
        Text = "Study notes post",
        CreatedAtUtc = DateTime.UtcNow
    };

    private static OpenAiModerationService CreateOpenAiModerationService(
        HttpMessageHandler handler,
        string apiKey)
    {
        var httpClient = new HttpClient(handler);
        var options = Options.Create(new OpenAiModerationOptions
        {
            ApiKey = apiKey,
            Model = "omni-moderation-latest",
            ModerationEndpoint = "https://api.openai.com/v1/moderations",
            TimeoutSeconds = 5
        });
        return new OpenAiModerationService(
            httpClient,
            options,
            NullLogger<OpenAiModerationService>.Instance);
    }

    private static PostsController CreatePostsController(IPostService postService, Guid userId)
    {
        var controller = new PostsController(postService, null!, null!)
        {
            ControllerContext = CreateAuthenticatedContext(userId)
        };
        return controller;
    }

    private static CommentsController CreateCommentsController(IPostService postService, Guid userId)
    {
        var controller = new CommentsController(postService, null!)
        {
            ControllerContext = CreateAuthenticatedContext(userId)
        };
        return controller;
    }

    private static ControllerContext CreateAuthenticatedContext(Guid userId)
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
            "TestAuth");
        return new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json) =>
        new(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;

        public StubHttpMessageHandler(
            Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            _responder(request, cancellationToken);
    }
}
