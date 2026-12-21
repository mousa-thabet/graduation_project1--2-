using graduation_project_backend.Services.Interfaces;

namespace graduation_project_backend.Tests.Helpers;

public sealed class FakeContentModerationService : IContentModerationService
{
    private readonly Func<string, ContentModerationResult> _handler;

    public FakeContentModerationService(Func<string, ContentModerationResult>? handler = null)
    {
        _handler = handler ?? (_ => new ContentModerationResult(ModerationDecision.Allowed));
    }

    public int CallCount { get; private set; }

    public Task<ContentModerationResult> ModerateAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        CallCount++;
        return Task.FromResult(_handler(text));
    }
}
