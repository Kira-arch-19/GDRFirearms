namespace GDRFireArms.Infrastructure.Storage;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public string RootPath { get; set; } = string.Empty;

    public long MaxFileSize { get; set; } =
        10 * 1024 * 1024;

    public string[] AllowedExtensions { get; set; } =
    [
        ".pdf",
        ".jpg",
        ".jpeg",
        ".png"
    ];
}
