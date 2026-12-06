using graduation_project_backend.DTOs.Content;

namespace graduation_project_backend.Services.Interfaces;

public interface IPollService
{
    Task<PollResponse?> GetPollByIdAsync(
        Guid pollId,
        Guid? currentUserId = null,
        CancellationToken cancellationToken = default);

    Task<PollResponse?> GetPollByPostIdAsync(
        Guid postId,
        Guid? currentUserId = null,
        CancellationToken cancellationToken = default);

    Task<PollVoteResult> VoteAsync(
        Guid userId,
        Guid pollId,
        Guid optionId,
        CancellationToken cancellationToken = default);

    Task<PollRetractVoteStatus> RetractVoteAsync(
        Guid userId,
        Guid pollId,
        CancellationToken cancellationToken = default);
}

public enum PollVoteStatus
{
    Succeeded,
    PollNotFound,
    OptionNotFound,
    AlreadyVoted
}

public sealed record PollVoteResult(
    PollVoteStatus Status,
    PollResponse? Poll);

public enum PollRetractVoteStatus
{
    Succeeded,
    PollNotFound,
    VoteNotFound
}
