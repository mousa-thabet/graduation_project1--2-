
namespace graduation_project_backend.Services.Media;

public sealed class MediaStorageOptions
{
    public const string SectionName = "MediaStorage";

    public string Provider { get; set; } = "Local";

    public string RootPath { get; set; } = "App_Data/Media";

    public string CloudName { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public string ApiSecret { get; set; } = string.Empty;
}

