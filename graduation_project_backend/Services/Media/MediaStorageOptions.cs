namespace graduation_project_backend.Services.Media;

public sealed class MediaStorageOptions
{
    public const string SectionName = "MediaStorage";

    public string RootPath { get; set; } = "App_Data/Media";
}
