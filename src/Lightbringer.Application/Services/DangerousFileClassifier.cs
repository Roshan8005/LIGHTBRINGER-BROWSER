namespace Lightbringer.Application.Services;

/// <summary>
/// Classifies potentially dangerous executable/script download extensions per SECURITY.md.
/// </summary>
public static class DangerousFileClassifier
{
    private static readonly HashSet<string> DangerousExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe",
        ".msi",
        ".ps1",
        ".bat",
        ".scr",
        ".vbs",
        ".cmd"
    };

    public static bool IsDangerousExtension(string? fileNameOrPath)
    {
        if (string.IsNullOrWhiteSpace(fileNameOrPath))
        {
            return false;
        }

        var ext = Path.GetExtension(fileNameOrPath.Trim());
        return !string.IsNullOrEmpty(ext) && DangerousExtensions.Contains(ext);
    }
}
