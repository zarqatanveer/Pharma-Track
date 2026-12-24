namespace Pharma_Track.Data;

public static class SqlHelpers
{
    // Builds a LIKE pattern, escaping % _ [ so the user's text is searched literally.
    // Use with:  column LIKE @pattern ESCAPE '\'
    public static string? LikePattern(string? search)
    {
        if (string.IsNullOrWhiteSpace(search)) return null;
        var s = search.Trim()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[");
        return $"%{s}%";
    }
}