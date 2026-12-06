using System.Text;
using graduation_project_backend.DTOs.Media;
using graduation_project_backend.Models.Media;
using graduation_project_backend.Services;
using graduation_project_backend.Services.Interfaces;
using graduation_project_backend.Tests.Helpers;
using Microsoft.AspNetCore.Http;

namespace graduation_project_backend.Tests;

public sealed class MediaSecurityTests
{
    private static readonly byte[] ValidPngBytes =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52
    ];

    private static IFormFile CreateFormFile(byte[] bytes, string fileName, string contentType)
    {
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    [Fact]
    public async Task Media_ValidatesSignatureOwnershipVisibilityAndSoftDelete()
    {
        await using var testDb = TestDbFactory.CreateRelationalDb();
        var db = testDb.Context;
        var storage = new FakeMediaStorage();
        var owner = TestDbFactory.CreateUser("owner");
        var other = TestDbFactory.CreateUser("other");
        db.Users.AddRange(owner, other);
        await db.SaveChangesAsync();

        var mediaService = new MediaService(db, storage);

        // Non-admin cannot upload directly as Public
        var publicReject = await mediaService.UploadAsync(owner.Id, isAdmin: false, new UploadMediaRequest
        {
            File = CreateFormFile(ValidPngBytes, "avatar.png", "image/png"),
            Purpose = "Avatar",
            Visibility = "Public"
        });
        Assert.Equal(MediaUploadStatus.Forbidden, publicReject.Status);

        // Fake PNG signature is rejected
        var badSignature = await mediaService.UploadAsync(owner.Id, isAdmin: false, new UploadMediaRequest
        {
            File = CreateFormFile(Encoding.UTF8.GetBytes("not a png"), "fake.png", "image/png"),
            Purpose = "Avatar"
        });
        Assert.Equal(MediaUploadStatus.InvalidInput, badSignature.Status);

        // BadgeProof cannot be Public even for Admin
        var badgePublicReject = await mediaService.UploadAsync(owner.Id, isAdmin: true, new UploadMediaRequest
        {
            File = CreateFormFile(ValidPngBytes, "proof.png", "image/png"),
            Purpose = "BadgeProof",
            Visibility = "Public"
        });
        Assert.Equal(MediaUploadStatus.InvalidInput, badgePublicReject.Status);

        // Valid private upload succeeds with sanitized name & random StorageKey
        var upload = await mediaService.UploadAsync(owner.Id, isAdmin: false, new UploadMediaRequest
        {
            File = CreateFormFile(ValidPngBytes, "../evil/avatar.png", "image/png"),
            Purpose = "Avatar"
        });
        Assert.Equal(MediaUploadStatus.Succeeded, upload.Status);
        var mediaId = upload.Media!.Id;
        Assert.Equal("avatar.png", upload.Media.OriginalFileName);
        Assert.Null(typeof(MediaFileResponse).GetProperty("StorageKey"));

        var storedEntity = await db.MediaFiles.FindAsync(mediaId);
        Assert.NotNull(storedEntity);
        Assert.NotEqual("avatar.png", storedEntity!.StorageKey);

        // Private unlinked media: anonymous -> Unauthorized, non-owner -> Forbidden, owner/admin -> Succeeded
        Assert.Equal(MediaAccessStatus.Unauthorized, (await mediaService.GetMetadataAsync(mediaId, null, false)).Status);
        Assert.Equal(MediaAccessStatus.Forbidden, (await mediaService.GetMetadataAsync(mediaId, other.Id, false)).Status);
        Assert.Equal(MediaAccessStatus.Succeeded, (await mediaService.GetMetadataAsync(mediaId, owner.Id, false)).Status);
        Assert.Equal(MediaAccessStatus.Succeeded, (await mediaService.GetMetadataAsync(mediaId, other.Id, isAdmin: true)).Status);

        var contentResult = await mediaService.OpenContentAsync(mediaId, owner.Id, false);
        Assert.Equal(MediaAccessStatus.Succeeded, contentResult.Status);
        Assert.NotNull(contentResult.ContentStream);
        await contentResult.ContentStream!.DisposeAsync();

        // Non-owner cannot delete
        Assert.Equal(MediaDeleteStatus.Forbidden, await mediaService.DeleteAsync(mediaId, other.Id));

        // Linking as Avatar makes it publicly readable AND blocks deletion (InUse)
        var trackedOwner = await db.Users.FindAsync(owner.Id);
        trackedOwner!.AvatarMediaId = mediaId;
        await db.SaveChangesAsync();

        Assert.Equal(MediaAccessStatus.Succeeded, (await mediaService.GetMetadataAsync(mediaId, null, false)).Status);
        Assert.Equal(MediaDeleteStatus.InUse, await mediaService.DeleteAsync(mediaId, owner.Id));

        // Unlinking allows soft delete without deleting physical storage
        trackedOwner.AvatarMediaId = null;
        await db.SaveChangesAsync();

        Assert.Equal(MediaDeleteStatus.Succeeded, await mediaService.DeleteAsync(mediaId, owner.Id));
        Assert.Equal(0, storage.DeleteCallCount);
        Assert.NotNull((await db.MediaFiles.FindAsync(mediaId))!.DeletedAtUtc);
        Assert.Equal(MediaAccessStatus.NotFound, (await mediaService.GetMetadataAsync(mediaId, owner.Id, false)).Status);
    }
}
