using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using graduation_project_backend.Controllers;
using graduation_project_backend.Models.Media;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Media;
using graduation_project_backend.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace graduation_project_backend.Tests;

public sealed class CloudinaryRangeRequestsTests
{
    private static CloudinaryMediaStorage CreateStorage(FakeHttpMessageHandler handler)
    {
        var options = Options.Create(new MediaStorageOptions
        {
            Provider = "Cloudinary",
            CloudName = "test-cloud",
            ApiKey = "test-key",
            ApiSecret = "test-secret"
        });

        var factory = new FakeHttpClientFactory(handler);
        return new CloudinaryMediaStorage(options, factory);
    }

    private static ClaimsPrincipal CreatePrincipal(Guid userId)
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
            authenticationType: "TestAuth");
        return new ClaimsPrincipal(identity);
    }

    [Fact]
    public async Task OpenReadAsync_WithRangeAndIfRange_ForwardsHeadersAndReturns206Metadata()
    {
        var expectedBytes = new byte[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        var lastModified = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        var handler = new FakeHttpMessageHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.PartialContent)
            {
                Content = new ByteArrayContent(expectedBytes)
            };
            response.Headers.AcceptRanges.Add("bytes");
            response.Headers.ETag = new EntityTagHeaderValue("\"video-etag-1\"");
            response.Content.Headers.ContentRange = new ContentRangeHeaderValue(0, 9, 100);
            response.Content.Headers.ContentLength = expectedBytes.Length;
            response.Content.Headers.LastModified = lastModified;
            return response;
        });

        var storage = CreateStorage(handler);
        var result = await storage.OpenReadAsync(
            "sample-video.mp4",
            new MediaReadRequest(RangeHeader: "bytes=0-9", IfRangeHeader: "\"video-etag-1\""));

        Assert.NotNull(handler.LastRequest);
        Assert.Equal("bytes=0-9", handler.LastRequest!.Headers.GetValues("Range").Single());
        Assert.Equal("\"video-etag-1\"", handler.LastRequest.Headers.GetValues("If-Range").Single());

        Assert.Equal(StatusCodes.Status206PartialContent, result.StatusCode);
        Assert.Equal("bytes", result.AcceptRanges);
        Assert.Equal("bytes 0-9/100", result.ContentRange);
        Assert.Equal(10, result.ContentLength);
        Assert.Equal("\"video-etag-1\"", result.ETag);
        Assert.Equal(lastModified, result.LastModified);
        Assert.NotNull(result.ContentStream);

        await using var stream = result.ContentStream!;
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        Assert.Equal(expectedBytes, copy.ToArray());
    }

    [Fact]
    public async Task OpenReadAsync_WithoutRange_Returns200WithoutRangeRequestHeaders()
    {
        var fullBytes = new byte[] { 10, 20, 30, 40 };
        var handler = new FakeHttpMessageHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(fullBytes)
            };
            response.Headers.AcceptRanges.Add("bytes");
            response.Content.Headers.ContentLength = fullBytes.Length;
            return response;
        });

        var storage = CreateStorage(handler);
        var result = await storage.OpenReadAsync("sample-video.mp4", new MediaReadRequest());

        Assert.NotNull(handler.LastRequest);
        Assert.False(handler.LastRequest!.Headers.Contains("Range"));
        Assert.False(handler.LastRequest.Headers.Contains("If-Range"));

        Assert.Equal(StatusCodes.Status200OK, result.StatusCode);
        Assert.Equal("bytes", result.AcceptRanges);
        Assert.Null(result.ContentRange);
        Assert.Equal(4, result.ContentLength);
        Assert.NotNull(result.ContentStream);

        await using var stream = result.ContentStream!;
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        Assert.Equal(fullBytes, copy.ToArray());
    }

    [Fact]
    public async Task OpenReadAsync_WhenCloudinaryReturns416_Returns416WithNullStreamAndContentRange()
    {
        var handler = new FakeHttpMessageHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.RequestedRangeNotSatisfiable)
            {
                Content = new ByteArrayContent([])
            };
            response.Headers.AcceptRanges.Add("bytes");
            response.Content.Headers.ContentRange = new ContentRangeHeaderValue(100);
            return response;
        });

        var storage = CreateStorage(handler);
        var result = await storage.OpenReadAsync(
            "sample-video.mp4",
            new MediaReadRequest(RangeHeader: "bytes=500-600"));

        Assert.Equal(StatusCodes.Status416RangeNotSatisfiable, result.StatusCode);
        Assert.Null(result.ContentStream);
        Assert.Equal("bytes", result.AcceptRanges);
        Assert.Equal("bytes */100", result.ContentRange);
    }

    [Fact]
    public async Task GetContent_EnforcesPrivateAccessAndForwardsRange206And416Responses()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var owner = TestDbFactory.CreateUser("owner");
        var other = TestDbFactory.CreateUser("other");
        var media = new MediaFile
        {
            Id = Guid.NewGuid(),
            OwnerUserId = owner.Id,
            Visibility = MediaVisibility.Private,
            Purpose = MediaPurpose.PostAttachment,
            StorageKey = "private-video.mp4",
            OriginalFileName = "clip.mp4",
            ContentType = "video/mp4",
            SizeBytes = 100,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.Users.AddRange(owner, other);
        db.MediaFiles.Add(media);
        await db.SaveChangesAsync();

        var lastModified = new DateTimeOffset(2026, 12, 21, 8, 30, 0, TimeSpan.Zero);
        var nextStatus = HttpStatusCode.PartialContent;
        var handler = new FakeHttpMessageHandler(_ =>
        {
            if (nextStatus == HttpStatusCode.RequestedRangeNotSatisfiable)
            {
                var r416 = new HttpResponseMessage(HttpStatusCode.RequestedRangeNotSatisfiable)
                {
                    Content = new ByteArrayContent([])
                };
                r416.Headers.AcceptRanges.Add("bytes");
                r416.Content.Headers.ContentRange = new ContentRangeHeaderValue(100);
                return r416;
            }

            var partial = new byte[] { 1, 2, 3, 4, 5 };
            var r206 = new HttpResponseMessage(HttpStatusCode.PartialContent)
            {
                Content = new ByteArrayContent(partial)
            };
            r206.Headers.AcceptRanges.Add("bytes");
            r206.Headers.ETag = new EntityTagHeaderValue("\"clip-etag\"");
            r206.Content.Headers.ContentRange = new ContentRangeHeaderValue(0, 4, 100);
            r206.Content.Headers.ContentLength = partial.Length;
            r206.Content.Headers.LastModified = lastModified;
            return r206;
        });

        var storage = CreateStorage(handler);
        var service = new MediaService(db, storage);
        var controller = new MediaController(service);

        // Unauthenticated cannot access private media; Cloudinary is never called.
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        var unauthorizedResult = await controller.GetContent(media.Id.ToString());
        Assert.IsType<UnauthorizedObjectResult>(unauthorizedResult);
        Assert.Equal(0, handler.CallCount);

        // Another user cannot access private media; Cloudinary is never called.
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = CreatePrincipal(other.Id) }
        };
        var forbiddenResult = await controller.GetContent(media.Id.ToString());
        var forbiddenObj = Assert.IsType<ObjectResult>(forbiddenResult);
        Assert.Equal(StatusCodes.Status403Forbidden, forbiddenObj.StatusCode);
        Assert.Equal(0, handler.CallCount);

        // Owner requesting Range gets 206 + forwarded headers.
        var httpContext206 = new DefaultHttpContext { User = CreatePrincipal(owner.Id) };
        httpContext206.Request.Headers.Range = "bytes=0-4";
        httpContext206.Request.Headers.IfRange = "\"clip-etag\"";
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext206 };

        var result206 = await controller.GetContent(media.Id.ToString());
        var fileResult = Assert.IsType<FileStreamResult>(result206);
        Assert.False(fileResult.EnableRangeProcessing);
        Assert.Equal("video/mp4", fileResult.ContentType);
        Assert.Equal(StatusCodes.Status206PartialContent, httpContext206.Response.StatusCode);
        Assert.Equal("bytes", httpContext206.Response.Headers.AcceptRanges.ToString());
        Assert.Equal("bytes 0-4/100", httpContext206.Response.Headers.ContentRange.ToString());
        Assert.Equal(5, httpContext206.Response.ContentLength);
        Assert.Equal("\"clip-etag\"", httpContext206.Response.Headers.ETag.ToString());
        Assert.Equal(lastModified.ToString("R"), httpContext206.Response.Headers.LastModified.ToString());
        Assert.Equal("nosniff", httpContext206.Response.Headers.XContentTypeOptions.ToString());
        Assert.Equal(1, handler.CallCount);
        Assert.Equal("bytes=0-4", handler.LastRequest!.Headers.GetValues("Range").Single());
        Assert.Equal("\"clip-etag\"", handler.LastRequest.Headers.GetValues("If-Range").Single());
        await fileResult.FileStream.DisposeAsync();

        // Owner requesting out-of-range gets 416 + Content-Range.
        nextStatus = HttpStatusCode.RequestedRangeNotSatisfiable;
        var httpContext416 = new DefaultHttpContext { User = CreatePrincipal(owner.Id) };
        httpContext416.Request.Headers.Range = "bytes=999-1000";
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext416 };

        var result416 = await controller.GetContent(media.Id.ToString());
        var status416 = Assert.IsType<StatusCodeResult>(result416);
        Assert.Equal(StatusCodes.Status416RangeNotSatisfiable, status416.StatusCode);
        Assert.Equal("bytes", httpContext416.Response.Headers.AcceptRanges.ToString());
        Assert.Equal("bytes */100", httpContext416.Response.Headers.ContentRange.ToString());
        Assert.Equal(2, handler.CallCount);
    }

    private sealed class FakeHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;

        public FakeHttpClientFactory(HttpMessageHandler handler)
        {
            _handler = handler;
        }

        public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false);
    }

    private sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        public HttpRequestMessage? LastRequest { get; private set; }
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            LastRequest = request;
            return Task.FromResult(_responder(request));
        }
    }
}
