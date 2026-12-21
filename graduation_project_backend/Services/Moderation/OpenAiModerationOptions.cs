namespace graduation_project_backend.Services.Moderation;

public sealed class OpenAiModerationOptions
{
    public const string SectionName = "OpenAI";

    public string ApiKey { get; set; } = string.Empty;

    public string ModerationEndpoint { get; set; } = "https://api.openai.com/v1/moderations";

    public string Model { get; set; } = "omni-moderation-latest";

    public int TimeoutSeconds { get; set; } = 10;
}
