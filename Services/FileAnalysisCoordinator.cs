using Realms;

namespace LazerDifficultyCleaner.GUI;

public sealed class FileAnalysisCoordinator
{
    private readonly OsuLazerService osuLazerService;
    private readonly FileAnalysisService fileAnalysisService = new();
    private readonly RealmSnapshotService snapshotService = new();

    public FileAnalysisCoordinator(OsuLazerService osuLazerService)
    {
        this.osuLazerService = osuLazerService;
    }

    public IReadOnlyList<FileCandidate> Analyze(
        string osuPath,
        string realmPath,
        IReadOnlySet<FileKind> enabledKinds,
        IProgress<int> progress,
        CancellationToken cancellationToken
    )
    {
        List<BeatmapSetSnapshot> snapshots;

        using (var realm = Realm.GetInstance(osuLazerService.CreateRealmConfiguration(realmPath)))
            snapshots = snapshotService.CreateFileSnapshots(realm);

        return fileAnalysisService.Analyze(
            osuPath,
            snapshots,
            enabledKinds,
            progress,
            cancellationToken
        );
    }
}
