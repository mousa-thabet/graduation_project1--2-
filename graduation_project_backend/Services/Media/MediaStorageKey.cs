using System.Security.Cryptography;

namespace graduation_project_backend.Services.Media;

public static class MediaStorageKey
{
    public static string Create(string? extension = null)
    {
        var normalizedExtension = NormalizeExtension(extension);
        return $"{Guid.NewGuid():N}{normalizedExtension}";
    }

    private static string NormalizeExtension(string? extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
        {
            return string.Empty;
        }

        var value = extension.Trim();
        if (value[0] != '.')
        {
            value = $".{value}";
        }

        if (value.Length > 16 || value.Any(character => !char.IsLetterOrDigit(character) && character != '.'))
        {
            throw new ArgumentException("The storage key extension is invalid.", nameof(extension));
        }

        return value.ToLowerInvariant();
    }
}
