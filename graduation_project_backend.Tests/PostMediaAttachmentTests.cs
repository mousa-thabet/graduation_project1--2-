using graduation_project_backend.DTOs.Content;
using graduation_project_backend.Models.Content;
using graduation_project_backend.Models.Media;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Interfaces;
using graduation_project_backend.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Tests;

public sealed class PostMediaAttachmentTests
{
    private static MediaFile CreateMediaFile(
        Guid ownerId,
        MediaPurpose purpose,
        string contentType,
        string fileName,
        DateTime? deletedAtUtc = null)
    {
        return new MediaFile
        {
            Id = Guid.NewGuid(),
            OwnerUserId = ownerId,
            Visibility = MediaVisibility.Private,
            Purpose = purpose,
            StorageKey = $"2026/12/{Guid.NewGuid():N}{Path.GetExtension(fileName)}",
            OriginalFileName = fileName,
            ContentType = contentType,
            SizeBytes = 1024,
            CreatedAtUtc = DateTime.UtcNow.AddMinutes(-1),
            DeletedAtUtc = deletedAtUtc
        };
    }

    [Fact]
    public async Task CreatePostAsync_WithoutMedia_SucceedsWithEmptyMedia()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var author = TestDbFactory.CreateUser("author");
        db.Users.Add(author);
        await db.SaveChangesAsync();

        var service = new PostService(db, new FakeContentModerationService());
        var result = await service.CreatePostAsync(author.Id, new CreatePostRequest
        {
            Section = "Study",
            Type = "Post",
            Text = "Plain text post"
        });

        Assert.Equal(PostMutationStatus.Succeeded, result.Status);
        Assert.NotNull(result.Post);
        Assert.Empty(result.Post!.Media);
        Assert.Equal(0, await db.PostMedia.CountAsync());
    }

    [Fact]
    public async Task CreatePostAsync_WithImageVideoAndAudio_PersistsPostMediaAndReturnsOnRead()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var author = TestDbFactory.CreateUser("author");
        var image = CreateMediaFile(author.Id, MediaPurpose.PostAttachment, "image/jpeg", "photo.jpg");
        var video = CreateMediaFile(author.Id, MediaPurpose.PostAttachment, "video/mp4", "clip.mp4");
        var audio = CreateMediaFile(author.Id, MediaPurpose.PostAttachment, "audio/mpeg", "note.mp3");
        db.Users.Add(author);
        db.MediaFiles.AddRange(image, video, audio);
        await db.SaveChangesAsync();

        var service = new PostService(db, new FakeContentModerationService());

        // Duplicate image ID should be deduplicated while preserving order.
        var result = await service.CreatePostAsync(author.Id, new CreatePostRequest
        {
            Section = "Study",
            Type = "Video",
            Text = "Post with media attachments",
            MediaIds = [image.Id, video.Id, image.Id, audio.Id]
        });

        Assert.Equal(PostMutationStatus.Succeeded, result.Status);
        Assert.NotNull(result.Post);
        Assert.Equal(3, result.Post!.Media.Count);

        Assert.Equal(image.Id, result.Post.Media[0].MediaId);
        Assert.Equal("Image", result.Post.Media[0].Type);
        Assert.Equal("photo.jpg", result.Post.Media[0].Name);
        Assert.Equal(0, result.Post.Media[0].SortOrder);

        Assert.Equal(video.Id, result.Post.Media[1].MediaId);
        Assert.Equal("Video", result.Post.Media[1].Type);
        Assert.Equal("clip.mp4", result.Post.Media[1].Name);
        Assert.Equal(1, result.Post.Media[1].SortOrder);

        Assert.Equal(audio.Id, result.Post.Media[2].MediaId);
        Assert.Equal("Audio", result.Post.Media[2].Type);
        Assert.Equal("note.mp3", result.Post.Media[2].Name);
        Assert.Equal(2, result.Post.Media[2].SortOrder);

        // Verify persisted rows and readback.
        var persisted = await db.PostMedia
            .Where(item => item.PostId == result.Post.Id)
            .OrderBy(item => item.SortOrder)
            .ToListAsync();
        Assert.Equal(3, persisted.Count);

        var fetched = await service.GetPostByIdAsync(result.Post.Id, author.Id);
        Assert.NotNull(fetched);
        Assert.Equal(3, fetched!.Media.Count);
        Assert.Equal(video.Id, fetched.Media[1].MediaId);
    }

    [Fact]
    public async Task CreatePostAsync_WithAnotherUsersMedia_ReturnsForbiddenAndDoesNotCreatePost()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var author = TestDbFactory.CreateUser("author");
        var other = TestDbFactory.CreateUser("other");
        var othersVideo = CreateMediaFile(other.Id, MediaPurpose.PostAttachment, "video/mp4", "private.mp4");
        db.Users.AddRange(author, other);
        db.MediaFiles.Add(othersVideo);
        await db.SaveChangesAsync();

        var service = new PostService(db, new FakeContentModerationService());
        var result = await service.CreatePostAsync(author.Id, new CreatePostRequest
        {
            Section = "Study",
            Type = "Video",
            Text = "Trying to attach someone else's video",
            MediaIds = [othersVideo.Id]
        });

        Assert.Equal(PostMutationStatus.Forbidden, result.Status);
        Assert.Equal(0, await db.Posts.CountAsync());
        Assert.Equal(0, await db.PostMedia.CountAsync());
    }

    [Fact]
    public async Task CreatePostAsync_WithInvalidMedia_RejectsAndDoesNotCreatePost()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var author = TestDbFactory.CreateUser("author");
        var wrongPurpose = CreateMediaFile(author.Id, MediaPurpose.Avatar, "image/png", "avatar.png");
        var unsupportedType = CreateMediaFile(author.Id, MediaPurpose.PostAttachment, "application/pdf", "doc.pdf");
        var deletedMedia = CreateMediaFile(
            author.Id,
            MediaPurpose.PostAttachment,
            "video/mp4",
            "deleted.mp4",
            deletedAtUtc: DateTime.UtcNow);
        db.Users.Add(author);
        db.MediaFiles.AddRange(wrongPurpose, unsupportedType, deletedMedia);
        await db.SaveChangesAsync();

        var service = new PostService(db, new FakeContentModerationService());

        var emptyGuidResult = await service.CreatePostAsync(author.Id, new CreatePostRequest
        {
            Section = "Study",
            Text = "Empty guid",
            MediaIds = [Guid.Empty]
        });
        Assert.Equal(PostMutationStatus.InvalidInput, emptyGuidResult.Status);

        var wrongPurposeResult = await service.CreatePostAsync(author.Id, new CreatePostRequest
        {
            Section = "Study",
            Text = "Wrong purpose",
            MediaIds = [wrongPurpose.Id]
        });
        Assert.Equal(PostMutationStatus.InvalidInput, wrongPurposeResult.Status);

        var unsupportedTypeResult = await service.CreatePostAsync(author.Id, new CreatePostRequest
        {
            Section = "Study",
            Text = "Unsupported content type",
            MediaIds = [unsupportedType.Id]
        });
        Assert.Equal(PostMutationStatus.InvalidInput, unsupportedTypeResult.Status);

        var deletedResult = await service.CreatePostAsync(author.Id, new CreatePostRequest
        {
            Section = "Study",
            Text = "Deleted media",
            MediaIds = [deletedMedia.Id]
        });
        Assert.Equal(PostMutationStatus.InvalidInput, deletedResult.Status);

        var missingResult = await service.CreatePostAsync(author.Id, new CreatePostRequest
        {
            Section = "Study",
            Text = "Missing media",
            MediaIds = [Guid.NewGuid()]
        });
        Assert.Equal(PostMutationStatus.InvalidInput, missingResult.Status);

        Assert.Equal(0, await db.Posts.CountAsync());
        Assert.Equal(0, await db.PostMedia.CountAsync());
    }
}
