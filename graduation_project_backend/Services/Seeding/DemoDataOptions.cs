namespace graduation_project_backend.Services.Seeding;

public sealed class DemoDataOptions
{
    public const string SectionName = "DemoData";

    /// <summary>
    /// Must remain false by default. Only enabled explicitly for local demo seeding.
    /// </summary>
    public bool SeedEnabled { get; set; }
}

public sealed record DemoSeedSummary(
    string AuthorUserName,
    int CommunitiesCreated,
    int CommunitiesSkipped,
    int BranchesCreated,
    int BranchesSkipped,
    int CoursesCreated,
    int CoursesSkipped,
    int LessonsCreated,
    int LessonsSkipped,
    int ExamsCreated,
    int ExamsSkipped,
    int QuestionsCreated,
    int OptionsCreated,
    bool TechCommunityFound);
