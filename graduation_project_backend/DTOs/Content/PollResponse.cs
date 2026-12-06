namespace graduation_project_backend.DTOs.Content;

public sealed class PollResponse
{
    public Guid PollId { get; init; }
    public Guid PostId { get; init; }
    public string PostText { get; init; } = string.Empty;
    public int TotalVotes { get; init; }
    public Guid? MyVoteOptionId { get; init; }
    public bool HasVoted { get; init; }
    public IReadOnlyList<PollOptionResultResponse> Options { get; init; } = [];
}
