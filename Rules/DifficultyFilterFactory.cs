using System.Globalization;

namespace LazerDifficultyCleaner.GUI;

public static class DifficultyFilterFactory
{
    public static DifficultyFilters Create(
        bool easyEnabled,
        string easyStars,
        bool normalEnabled,
        string normalStars,
        bool advancedEnabled,
        string advancedStars,
        bool hardEnabled,
        string hardStars
    ) =>
        new(
            easyEnabled,
            ParseStars(easyStars, 2.0),
            normalEnabled,
            ParseStars(normalStars, 3.0),
            advancedEnabled,
            ParseStars(advancedStars, 3.0),
            hardEnabled,
            ParseStars(hardStars, 3.0)
        );

    public static HashSet<BeatmapStatus> GetAllowedStatuses(
        bool wip,
        bool pending,
        bool ranked,
        bool approved,
        bool qualified,
        bool loved
    )
    {
        var statuses = new HashSet<BeatmapStatus>();

        if (wip)
            statuses.Add(BeatmapStatus.WIP);
        if (pending)
            statuses.Add(BeatmapStatus.Pending);
        if (ranked)
            statuses.Add(BeatmapStatus.Ranked);
        if (approved)
            statuses.Add(BeatmapStatus.Approved);
        if (qualified)
            statuses.Add(BeatmapStatus.Qualified);
        if (loved)
            statuses.Add(BeatmapStatus.Loved);

        return statuses;
    }

    private static double ParseStars(string value, double fallback)
    {
        if (
            double.TryParse(
                value.Replace(',', '.'),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out double result
            )
            && double.IsFinite(result)
            && result >= 0
        )
            return result;

        return fallback;
    }
}
