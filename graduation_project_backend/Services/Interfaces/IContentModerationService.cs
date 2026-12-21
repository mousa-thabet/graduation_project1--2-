namespace graduation_project_backend.Services.Interfaces;

public enum ModerationDecision
{
    Allowed,
    Flagged,
    Unavailable
}

public sealed record ContentModerationResult(
    ModerationDecision Decision,
    string? Reason = null);

public interface IContentModerationService
{
    Task<ContentModerationResult> ModerateAsync(
        string text,
        CancellationToken cancellationToken = default);
}
