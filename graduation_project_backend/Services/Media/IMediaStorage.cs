namespace graduation_project_backend.Services.Media;

public sealed record MediaReadRequest(
    string? RangeHeader = null,
    string? IfRangeHeader = null);

public sealed record MediaReadResponse(
    Stream? ContentStream,
    int StatusCode = 200,
    string? AcceptRanges = null,
    string? ContentRange = null,
    long? ContentLength = null,
    string? ETag = null,
    DateTimeOffset? LastModified = null);

public interface IMediaStorage
{
    Task SaveAsync(string storageKey, Stream content, CancellationToken cancellationToken = default);

    Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default);

    async Task<MediaReadResponse> OpenReadAsync(
        string storageKey,
        MediaReadRequest? request,
        CancellationToken cancellationToken = default)
    {
        var stream = await OpenReadAsync(storageKey, cancellationToken);
        return new MediaReadResponse(stream);
    }

    Task<bool> ExistsAsync(string storageKey, CancellationToken cancellationToken = default);

    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}
