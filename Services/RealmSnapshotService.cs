using Realms;

namespace LazerDifficultyCleaner.GUI;

public sealed class RealmSnapshotService
{
    public List<BeatmapSetSnapshot> CreateFileSnapshots(Realm realm)
    {
        var snapshots = new List<BeatmapSetSnapshot>();

        foreach (var set in realm.DynamicApi.All("BeatmapSet"))
        {
            if (RealmValueReader.GetBool(set, "DeletePending"))
                continue;

            var files = set
                .DynamicApi.GetList<IRealmObjectBase>("Files")
                .Select(usage => new FileUsageSnapshot(
                    RealmValueReader.GetString(usage, "Filename"),
                    usage.DynamicApi.Get<IRealmObjectBase>("File") is { } file
                        ? RealmValueReader.GetString(file, "Hash")
                        : ""
                ))
                .ToList();

            if (files.Count == 0)
                continue;

            string artist = "";
            string title = "";
            var beatmaps = set.DynamicApi.GetList<IRealmObjectBase>("Beatmaps");

            if (
                beatmaps.Count > 0
                && beatmaps[0].DynamicApi.Get<IRealmObjectBase>("Metadata") is { } metadata
            )
            {
                artist = RealmValueReader.GetString(metadata, "Artist");
                title = RealmValueReader.GetString(metadata, "Title");
            }

            snapshots.Add(
                new BeatmapSetSnapshot(RealmValueReader.GetGuid(set, "ID"), artist, title, files)
            );
        }

        return snapshots;
    }
}
