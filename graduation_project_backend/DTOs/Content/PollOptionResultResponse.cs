namespace graduation_project_backend.DTOs.Content;

public sealed class PollOptionResultResponse
{
    public Guid OptionId { get; init; }
    public string Text { get; init; } = string.Empty;
    public int SortOrder { get; init; }
    public int VoteCount { get; init; }
    public decimal Percentage { get; init; }
}
