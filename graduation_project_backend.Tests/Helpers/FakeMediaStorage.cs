using System.Text;
using graduation_project_backend.Services.Media;

namespace graduation_project_backend.Tests.Helpers;

internal sealed class FakeMediaStorage : IMediaStorage
{
    private readonly Dictionary<string, byte[]> _files = new(StringComparer.Ordinal);

    public int DeleteCallCount { get; private set; }

    public async Task SaveAsync(string storageKey, Stream content, CancellationToken cancellationToken = default)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        _files[storageKey] = buffer.ToArray();
    }

    public Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        if (!_files.TryGetValue(storageKey, out var bytes))
        {
            throw new FileNotFoundException("Stored media not found.", storageKey);
        }

        Stream stream = new MemoryStream(bytes, writable: false);
        return Task.FromResult(stream);
    }

    public Task<bool> ExistsAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_files.ContainsKey(storageKey));
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        DeleteCallCount++;
        _files.Remove(storageKey);
        return Task.CompletedTask;
    }

    public void SeedRaw(string storageKey, string textContent)
    {
        _files[storageKey] = Encoding.UTF8.GetBytes(textContent);
    }
}
