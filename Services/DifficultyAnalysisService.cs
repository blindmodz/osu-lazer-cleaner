using Realms;

namespace LazerDifficultyCleaner.GUI;

public sealed class DifficultyAnalysisService
{
    private readonly OsuLazerService osuLazerService;

    public DifficultyAnalysisService(OsuLazerService osuLazerService)
    {
        this.osuLazerService = osuLazerService;
    }

    public DifficultyAnalysisResult Analyze(
        string realmPath,
        DifficultyFilters filters,
        IReadOnlySet<BeatmapStatus> allowedStatuses
    )
    {
        using var realm = Realm.GetInstance(osuLazerService.CreateRealmConfiguration(realmPath));
        var candidates = new List<DifficultyCandidate>();

        foreach (var set in realm.DynamicApi.All("BeatmapSet"))
        {
            if (GetBool(set, "DeletePending"))
                continue;

            int statusValue = GetInt(set, "Status");
            if (statusValue == (int)BeatmapStatus.LocallyModified)
                continue;

            var status = (BeatmapStatus)statusValue;
            if (!allowedStatuses.Contains(status))
                continue;

            var beatmaps = set.DynamicApi.GetList<IRealmObjectBase>("Beatmaps");
            if (beatmaps.Count <= 1)
                continue;

            var matching = beatmaps
                .Where(IsOsuStandard)
                .Where(beatmap =>
                {
                    double stars = GetDouble(beatmap, "StarRating");
                    string difficulty = GetString(beatmap, "DifficultyName");
                    return DifficultyFilter.Matches(difficulty, stars, filters)
                        && HasCurrentOnlineHash(beatmap);
                })
                .ToList();

            if (matching.Count == 0)
                continue;

            // Never leave a beatmapset without a difficulty. If every difficulty
            // matches the filters, keep the highest-starred one and offer the
            // remaining difficulties as deletion candidates.
            var candidatesToDelete = matching;
            if (matching.Count >= beatmaps.Count)
            {
                var keep = matching
                    .OrderByDescending(beatmap => GetDouble(beatmap, "StarRating"))
                    .ThenByDescending(beatmap => GetString(beatmap, "DifficultyName"))
                    .First();

                candidatesToDelete = matching
                    .Where(beatmap => GetGuid(beatmap, "ID") != GetGuid(keep, "ID"))
                    .ToList();
            }

            foreach (var beatmap in candidatesToDelete)
            {
                var metadata = beatmap.DynamicApi.Get<IRealmObjectBase>("Metadata");
                if (metadata == null)
                    continue;

                candidates.Add(
                    new DifficultyCandidate
                    {
                        Selected = true,
                        SetId = GetGuid(set, "ID"),
                        BeatmapId = GetGuid(beatmap, "ID"),
                        Artist = GetString(metadata, "Artist"),
                        Title = GetString(metadata, "Title"),
                        Difficulty = GetString(beatmap, "DifficultyName"),
                        OnlineId = GetInt(beatmap, "OnlineID"),
                        Stars = GetDouble(beatmap, "StarRating"),
                        SetStatus = status,
                    }
                );
            }
        }

        return new DifficultyAnalysisResult(
            candidates
                .OrderBy(x => x.Stars)
                .ThenBy(x => x.Artist)
                .ThenBy(x => x.Title)
                .ThenBy(x => x.Difficulty)
                .ToList()
        );
    }

    private static bool HasCurrentOnlineHash(IRealmObjectBase beatmap)
    {
        string hash = GetString(beatmap, "MD5Hash");
        string onlineHash = GetString(beatmap, "OnlineMD5Hash");
        return string.IsNullOrEmpty(onlineHash)
            || string.Equals(hash, onlineHash, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsOsuStandard(IRealmObjectBase beatmap)
    {
        var ruleset = beatmap.DynamicApi.Get<IRealmObjectBase>("Ruleset");
        return ruleset != null && GetInt(ruleset, "OnlineID") == 0;
    }

    private static string GetString(IRealmObjectBase obj, string property) =>
        RealmValueReader.GetString(obj, property);

    private static int GetInt(IRealmObjectBase obj, string property) =>
        RealmValueReader.GetInt(obj, property);

    private static double GetDouble(IRealmObjectBase obj, string property) =>
        RealmValueReader.GetDouble(obj, property);

    private static bool GetBool(IRealmObjectBase obj, string property) =>
        RealmValueReader.GetBool(obj, property);

    private static Guid GetGuid(IRealmObjectBase obj, string property) =>
        RealmValueReader.GetGuid(obj, property);
}
