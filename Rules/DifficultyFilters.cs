namespace LazerDifficultyCleaner.GUI;

public sealed record DifficultyFilters(
    bool EasyEnabled,
    double EasyStars,
    bool NormalEnabled,
    double NormalStars,
    bool AdvancedEnabled,
    double AdvancedStars,
    bool HardEnabled,
    double HardStars
);

public static class DifficultyFilter
{
    public static bool Matches(string name, double stars, DifficultyFilters filters)
    {
        var truncatedStars = Math.Floor(stars * 100d) / 100d;

        return filters.EasyEnabled && IsEasy(name) && truncatedStars < filters.EasyStars
            || filters.NormalEnabled && IsNormal(name) && truncatedStars < filters.NormalStars
            || filters.AdvancedEnabled && IsAdvanced(name) && truncatedStars < filters.AdvancedStars
            || filters.HardEnabled && IsHard(name) && truncatedStars < filters.HardStars;
    }

    private static bool IsEasy(string name) => HasName(name, "easy", "beginner");

    private static bool IsNormal(string name) =>
        HasName(name, "normal") || name.Equals("standard", StringComparison.OrdinalIgnoreCase);

    private static bool IsAdvanced(string name) => HasName(name, "advanced");

    private static bool IsHard(string name) => HasName(name, "hard");

    private static bool HasName(string name, params string[] values)
    {
        return !string.IsNullOrWhiteSpace(name)
            && values.Any(value => name.Contains(value, StringComparison.OrdinalIgnoreCase));
    }
}
