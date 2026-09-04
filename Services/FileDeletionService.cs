using System.IO;
using Realms;

namespace LazerDifficultyCleaner.GUI;

public sealed class FileDeletionService
{
    private readonly OsuLazerService osuLazerService;

    public FileDeletionService(OsuLazerService osuLazerService)
    {
        this.osuLazerService = osuLazerService;
    }

    public DeletionResult Delete(
        string osuPath,
        IReadOnlyList<FileCandidate> selected,
        IProgress<int>? progress = null
    )
    {
        string realmPath = osuLazerService.GetRealmPath(osuPath);
        using var realm = Realm.GetInstance(osuLazerService.CreateRealmConfiguration(realmPath));

        int removed = 0;
        int skipped = 0;
        int processed = 0;
        var setsById = realm
            .DynamicApi.All("BeatmapSet")
            .ToDictionary(x => RealmValueReader.GetGuid(x, "ID"));

        foreach (var group in selected.GroupBy(x => x.SetId))
        {
            if (!setsById.TryGetValue(group.Key, out var set))
            {
                skipped += group.Count();
            }
            else
            {
                var files = set.DynamicApi.GetList<IRealmObjectBase>("Files");
                realm.Write(() =>
                {
                    foreach (var candidate in group)
                    {
                        var usage = files.FirstOrDefault(x =>
                        {
                            string filename = RealmValueReader.GetString(x, "Filename");
                            var realmFile = x.DynamicApi.Get<IRealmObjectBase>("File");

                            if (realmFile == null)
                                return false;

                            string hash = RealmValueReader.GetString(realmFile, "Hash");
                            return string.Equals(
                                    filename,
                                    candidate.FileName,
                                    StringComparison.OrdinalIgnoreCase
                                )
                                && string.Equals(
                                    hash,
                                    candidate.FileHash,
                                    StringComparison.OrdinalIgnoreCase
                                );
                        });

                        if (usage == null)
                        {
                            skipped++;
                            continue;
                        }

                        files.Remove(usage);
                        removed++;
                    }
                });
            }

            processed += group.Count();
            progress?.Report(selected.Count == 0 ? 100 : processed * 100 / selected.Count);
        }

        return new DeletionResult(removed, skipped);
    }
}
