
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Options;

namespace graduation_project_backend.Services.Media;

public sealed class CloudinaryMediaStorage : IMediaStorage
{
    private readonly Cloudinary _cloudinary;
    private readonly IHttpClientFactory _httpClientFactory;

    public CloudinaryMediaStorage(
        IOptions<MediaStorageOptions> options,
        IHttpClientFactory httpClientFactory)
    {
        var settings = options.Value;

        if (string.IsNullOrWhiteSpace(settings.CloudName) ||
            string.IsNullOrWhiteSpace(settings.ApiKey) ||
            string.IsNullOrWhiteSpace(settings.ApiSecret))
        {
            throw new InvalidOperationException(
                "Cloudinary configuration is incomplete.");
        }

        var account = new Account(
            settings.CloudName,
            settings.ApiKey,
            settings.ApiSecret);

        _cloudinary = new Cloudinary(account);
        _httpClientFactory = httpClientFactory;
    }

    public async Task SaveAsync(
        string storageKey,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var asset = GetAssetInfo(storageKey);

        var file = new FileDescription(storageKey, content);

        if (asset.ResourceType == ResourceType.Image)
        {
            var result = await _cloudinary.UploadAsync(
                new ImageUploadParams
                {
                    File = file,
                    PublicId = asset.PublicId,
                    Type = "authenticated"
                },
                cancellationToken);

            EnsureUploadSucceeded(result.Error, result.PublicId);
        }
        else if (asset.ResourceType == ResourceType.Video)
        {
            var result = await _cloudinary.UploadAsync(
                new VideoUploadParams
                {
                    File = file,
                    PublicId = asset.PublicId,
                    Type = "authenticated"
                },
                cancellationToken);

            EnsureUploadSucceeded(result.Error, result.PublicId);
        }
        else
        {
            var result = await _cloudinary.UploadAsync(
    asset.PublicId,
    new Dictionary<string, object>
    {
        ["type"] = "authenticated",
        ["resource_type"] = "raw"
    },
    file,
    cancellationToken);

            EnsureUploadSucceeded(result.Error, result.PublicId);
        }
    }

    public async Task<Stream> OpenReadAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        var response = await OpenReadAsync(storageKey, null, cancellationToken);
        return response.ContentStream
            ?? throw new InvalidOperationException("Cloudinary did not return a readable content stream.");
    }

    public async Task<MediaReadResponse> OpenReadAsync(
        string storageKey,
        MediaReadRequest? request,
        CancellationToken cancellationToken = default)
    {
        var asset = GetAssetInfo(storageKey);

        var expiresAt = DateTimeOffset.UtcNow
            .AddMinutes(5)
            .ToUnixTimeSeconds();

        var format = asset.ResourceType == ResourceType.Raw
            ? null
            : asset.Format;

        var url = _cloudinary.DownloadPrivate(
            asset.PublicId,
            false,
            format,
            "authenticated",
            expiresAt,
            asset.ResourceType.ToString().ToLowerInvariant());

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "Cloudinary returned an invalid download URL.");
        }

        var client = _httpClientFactory.CreateClient();

        using var httpRequest = new HttpRequestMessage(System.Net.Http.HttpMethod.Get, uri);
        if (!string.IsNullOrWhiteSpace(request?.RangeHeader))
        {
            httpRequest.Headers.TryAddWithoutValidation("Range", request.RangeHeader);
        }

        if (!string.IsNullOrWhiteSpace(request?.IfRangeHeader))
        {
            httpRequest.Headers.TryAddWithoutValidation("If-Range", request.IfRangeHeader);
        }

        var response = await client.SendAsync(
            httpRequest,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        try
        {
            if (response.StatusCode == System.Net.HttpStatusCode.RequestedRangeNotSatisfiable)
            {
                var notSatisfiable = CreateReadResponse(response, contentStream: null);
                response.Dispose();
                return notSatisfiable;
            }

            response.EnsureSuccessStatusCode();

            var stream = await response.Content.ReadAsStreamAsync(
                cancellationToken);

            return CreateReadResponse(response, new ResponseOwnedStream(stream, response));
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private static MediaReadResponse CreateReadResponse(
        HttpResponseMessage response,
        Stream? contentStream)
    {
        var acceptRanges = response.Headers.AcceptRanges.Count > 0
            ? string.Join(", ", response.Headers.AcceptRanges)
            : null;

        string? contentRange = response.Content.Headers.ContentRange?.ToString();
        if (string.IsNullOrWhiteSpace(contentRange) &&
            response.Content.Headers.TryGetValues("Content-Range", out var contentRangeValues))
        {
            contentRange = string.Join(", ", contentRangeValues);
        }

        return new MediaReadResponse(
            ContentStream: contentStream,
            StatusCode: (int)response.StatusCode,
            AcceptRanges: acceptRanges,
            ContentRange: contentRange,
            ContentLength: response.Content.Headers.ContentLength,
            ETag: response.Headers.ETag?.ToString(),
            LastModified: response.Content.Headers.LastModified);
    }

    public async Task<bool> ExistsAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        var asset = GetAssetInfo(storageKey);

        var parameters = new GetResourceParams(asset.PublicId)
        {
            ResourceType = asset.ResourceType,
            Type = "authenticated"
        };

        var result = await _cloudinary.GetResourceAsync(
            parameters,
            cancellationToken);

        if (result.Error != null)
        {
            if (result.StatusCode == System.Net.HttpStatusCode.NotFound)
                return false;

            throw new InvalidOperationException(
                result.Error.Message);
        }

        return !string.IsNullOrWhiteSpace(result.PublicId);
    }

    public async Task DeleteAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var asset = GetAssetInfo(storageKey);

        var parameters = new DeletionParams(asset.PublicId)
        {
            ResourceType = asset.ResourceType,
            Type = "authenticated"
        };

        var result = await _cloudinary.DestroyAsync(parameters);

        if (result.Error != null)
        {
            throw new InvalidOperationException(
                result.Error.Message);
        }
    }

    private static void EnsureUploadSucceeded(
        Error? error,
        string? publicId)
    {
        if (error != null)
            throw new InvalidOperationException(error.Message);

        if (string.IsNullOrWhiteSpace(publicId))
        {
            throw new InvalidOperationException(
                "Cloudinary upload did not return a public ID.");
        }
    }

    private static AssetInfo GetAssetInfo(string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey) ||
            storageKey.Contains('/') ||
            storageKey.Contains('\\') ||
            storageKey.Contains(".."))
        {
            throw new ArgumentException(
                "Invalid media storage key.",
                nameof(storageKey));
        }

        var extension = Path.GetExtension(storageKey).ToLowerInvariant();

        return extension switch
        {
            ".jpg" or ".jpeg" or ".png" or ".webp" or ".gif"
                => new AssetInfo(
                    Path.GetFileNameWithoutExtension(storageKey),
                    extension.TrimStart('.'),
                    ResourceType.Image),

            ".mp4" or ".webm" or ".mp3" or ".wav" or ".ogg" or ".m4a"
                => new AssetInfo(
                    Path.GetFileNameWithoutExtension(storageKey),
                    extension.TrimStart('.'),
                    ResourceType.Video),

            ".pdf"
                => new AssetInfo(
                    storageKey,
                    null,
                    ResourceType.Raw),

            _ => throw new ArgumentException(
                "Unsupported media file extension.",
                nameof(storageKey))
        };
    }

    private sealed record AssetInfo(
        string PublicId,
        string? Format,
        ResourceType ResourceType);

    private sealed class ResponseOwnedStream : Stream
    {
        private readonly Stream _inner;
        private readonly HttpResponseMessage _response;

        public ResponseOwnedStream(
            Stream inner,
            HttpResponseMessage response)
        {
            _inner = inner;
            _response = response;
        }

        public override bool CanRead => _inner.CanRead;
        public override bool CanSeek => _inner.CanSeek;
        public override bool CanWrite => false;
        public override long Length => _inner.Length;

        public override long Position
        {
            get => _inner.Position;
            set => _inner.Position = value;
        }

        public override int Read(byte[] buffer, int offset, int count)
            => _inner.Read(buffer, offset, count);

        public override Task<int> ReadAsync(
            byte[] buffer,
            int offset,
            int count,
            CancellationToken cancellationToken)
            => _inner.ReadAsync(
                buffer, offset, count, cancellationToken);

        public override ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default)
            => _inner.ReadAsync(buffer, cancellationToken);

        public override long Seek(long offset, SeekOrigin origin)
            => _inner.Seek(offset, origin);

        public override void Flush() => _inner.Flush();

        public override void SetLength(long value)
            => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count)
            => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _inner.Dispose();
                _response.Dispose();
            }

            base.Dispose(disposing);
        }

        public override async ValueTask DisposeAsync()
        {
            await _inner.DisposeAsync();
            _response.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}

