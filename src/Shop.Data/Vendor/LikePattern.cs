namespace Shop.Data.Vendor;

internal static class LikePattern
{
    public const string Escape = "\\";

    /// <summary>"50%" must find the text 50%, not "anything that starts with 50". So the special characters are escaped.</summary>
    public static string Contains(string text)
    {
        var escaped = text.Trim()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_")
            .Replace("[", "\\[");
        return $"%{escaped}%";
    }
}
