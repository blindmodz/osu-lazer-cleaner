using Realms;

namespace LazerDifficultyCleaner.GUI;

public sealed class DifficultyDeletionService
{
    private readonly OsuLazerService osuLazerService;

    public DifficultyDeletionService(OsuLazerService osuLazerService)
    {
        this.osuLazerService = osuLazerService;
    }

    public DeletionResult Delete(string realmPath, IReadOnlyList<DifficultyCandidate> selected)
    {
        using var realm = Realm.GetInstance(osuLazerService.CreateRealmConfiguration(realmPath));
        int deleted = 0;
        int skipped = 0;
        var setsById = realm.DynamicApi.All("BeatmapSet").ToDictionary(GetGuid);

        foreach (var group in selected.GroupBy(x => x.SetId))
        {
            if (!setsById.TryGetValue(group.Key, out var set))
            {
                skipped += group.Count();
                continue;
            }

            var beatmaps = set.DynamicApi.GetList<IRealmObjectBase>("Beatmaps");
            var toDelete = new List<IRealmObjectBase>();
            int remainingSlots = Math.Max(0, beatmaps.Count - 1);

            foreach (var candidate in group.OrderBy(x => x.Stars).ThenBy(x => x.Difficulty))
            {
                var beatmap = beatmaps.FirstOrDefault(x => GetGuid(x, "ID") == candidate.BeatmapId);
                if (beatmap != null && remainingSlots > 0)
                {
                    toDelete.Add(beatmap);
                    remainingSlots--;
                }
                else
                    skipped++;
            }

            if (toDelete.Count == 0)
                continue;

            realm.Write(() =>
            {
                foreach (var beatmap in toDelete)
                {
                    DeleteBeatmap(realm, set, beatmap);
                    deleted++;
                }
            });
        }

        return new DeletionResult(deleted, skipped);
    }

    private static void DeleteBeatmap(Realm realm, IRealmObjectBase set, IRealmObjectBase beatmap)
    {
        var metadata = beatmap.DynamicApi.Get<IRealmObjectBase>("Metadata");
        var beatmaps = set.DynamicApi.GetList<IRealmObjectBase>("Beatmaps");
        beatmaps.Remove(beatmap);

        if (metadata != null)
            realm.Remove(metadata);

        realm.Remove(beatmap);
    }

    private static Guid GetGuid(IRealmObjectBase obj) => GetGuid(obj, "ID");

    private static Guid GetGuid(IRealmObjectBase obj, string property) =>
        RealmValueReader.GetGuid(obj, property);
}
