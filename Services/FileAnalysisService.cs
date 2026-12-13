using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;

namespace LazerDifficultyCleaner.GUI;

public sealed record FileUsageSnapshot(string Filename, string Hash);

public sealed record BeatmapSetSnapshot(
    Guid SetId,
    string Artist,
    string Title,
    IReadOnlyList<FileUsageSnapshot> Files
);

public sealed class FileAnalysisService
{
    public IReadOnlyList<FileCandidate> Analyze(
        string osuPath,
        IReadOnlyList<BeatmapSetSnapshot> sets,
        IReadOnlySet<FileKind> enabledKinds,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default
    )
    {
        var reportedProgress = progress is null ? null : new ThrottledProgress(progress);
        var results = new List<FileCandidate>();
        var sizesByHash = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        var total = sets.Count;
        var onlyLeftovers = enabledKinds.Count == 1 && enabledKinds.Contains(FileKind.Leftover);

        var stopwatch = Stopwatch.StartNew();
        var referencesByHash = onlyLeftovers
            ? new ConcurrentDictionary<string, FileReferences>(StringComparer.OrdinalIgnoreCase)
            : ParseUniqueReferenceFiles(osuPath, sets, reportedProgress, cancellationToken);

        Debug.WriteLine($"File analysis: references indexed in {stopwatch.ElapsedMilliseconds} ms");

        for (int index = 0; index < total; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var set = sets[index];
            // Leftovers are identified entirely from their filename. When this is
            // the only enabled rule, do not read every .osu/.osb file first.
            var references = onlyLeftovers
                ? new FileReferences()
                : GetReferences(set.Files, referencesByHash);
            var hints = FileClassifier.CreateHints(
                set.Files.Select(file => file.Filename),
                references
            );

            foreach (var usage in set.Files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (
                    string.IsNullOrWhiteSpace(usage.Filename)
                    || string.IsNullOrWhiteSpace(usage.Hash)
                    || Path.GetExtension(usage.Filename)
                        .Equals(".osu", StringComparison.OrdinalIgnoreCase)
                )
                    continue;

                var normalized = FileClassifier.Normalize(usage.Filename);

                if (onlyLeftovers && !FileClassifier.IsLeftover(usage.Filename))
                    continue;

                if (references.ContainsAudio(normalized))
                    continue;

                var classification = FileClassifier.Classify(usage.Filename, references, hints);

                if (!enabledKinds.Contains(classification.Type))
                    continue;

                if (!sizesByHash.TryGetValue(usage.Hash, out var size))
                {
                    var physicalPath = GetRealmFilePath(osuPath, usage.Hash);
                    size = GetFileSize(physicalPath);
                    sizesByHash[usage.Hash] = size;
                }

                results.Add(
                    new FileCandidate
                    {
                        Selected = classification.SafeToDelete,
                        SetId = set.SetId,
                        FileHash = usage.Hash,
                        Type = classification.Type,
                        ClassificationReason = classification.Reason,
                        IsReferenced = classification.IsReferenced,
                        SafeToDelete = classification.SafeToDelete,
                        Artist = set.Artist,
                        Title = set.Title,
                        FileName = usage.Filename,
                        PhysicalPath = GetRealmFilePath(osuPath, usage.Hash),
                        SizeBytes = size,
                    }
                );
            }

            reportedProgress?.Report(total == 0 ? 100 : (index + 1) * 100 / total);
        }

        return results
            .OrderBy(x => x.Type)
            .ThenBy(x => x.Artist)
            .ThenBy(x => x.Title)
            .ThenBy(x => x.FileName)
            .ToList();
    }

    private static ConcurrentDictionary<string, FileReferences> ParseUniqueReferenceFiles(
        string osuPath,
        IReadOnlyList<BeatmapSetSnapshot> sets,
        IProgress<int>? progress,
        CancellationToken cancellationToken
    )
    {
        var files = sets.SelectMany(set => set.Files)
            .Where(usage =>
                IsReferenceFile(usage.Filename) && !string.IsNullOrWhiteSpace(usage.Hash)
            )
            .GroupBy(usage => usage.Hash, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();

        var cache = new ConcurrentDictionary<string, FileReferences>(
            StringComparer.OrdinalIgnoreCase
        );
        var processed = 0;
        var options = new ParallelOptions
        {
            CancellationToken = cancellationToken,
            MaxDegreeOfParallelism = Math.Min(8, Math.Max(2, Environment.ProcessorCount / 2)),
        };

        Parallel.ForEach(
            files,
            options,
            usage =>
            {
                var references = new FileReferences();
                var path = GetRealmFilePath(osuPath, usage.Hash);

                if (File.Exists(path))
                {
                    try
                    {
                        if (
                            Path.GetExtension(usage.Filename)
                                .Equals(".osu", StringComparison.OrdinalIgnoreCase)
                        )
                            ScanOsuFile(path, references);
                        else
                            ScanStoryboardFile(path, references);
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }

                cache[usage.Hash] = references;
                var current = Interlocked.Increment(ref processed);
                progress?.Report(files.Count == 0 ? 50 : current * 50 / files.Count);
            }
        );

        return cache;
    }

    private static FileReferences GetReferences(
        IReadOnlyList<FileUsageSnapshot> files,
        IReadOnlyDictionary<string, FileReferences> cache
    )
    {
        var result = new FileReferences();

        foreach (var usage in files)
        {
            var extension = Path.GetExtension(usage.Filename);

            if (
                !extension.Equals(".osu", StringComparison.OrdinalIgnoreCase)
                && !extension.Equals(".osb", StringComparison.OrdinalIgnoreCase)
            )
                continue;

            if (cache.TryGetValue(usage.Hash, out var fileReferences))
                Merge(result, fileReferences);
        }

        return result;
    }

    private static void Merge(FileReferences target, FileReferences source)
    {
        target.Audio.UnionWith(source.Audio);
        target.AudioBasenames.UnionWith(source.AudioBasenames);
        target.Backgrounds.UnionWith(source.Backgrounds);
        target.BackgroundBasenames.UnionWith(source.BackgroundBasenames);
        target.Videos.UnionWith(source.Videos);
        target.VideoBasenames.UnionWith(source.VideoBasenames);
        target.Storyboards.UnionWith(source.Storyboards);
        target.StoryboardBasenames.UnionWith(source.StoryboardBasenames);
        target.Hitsounds.UnionWith(source.Hitsounds);
        target.HitsoundBasenames.UnionWith(source.HitsoundBasenames);
        target.AnimationPrefixes.UnionWith(source.AnimationPrefixes);
        target.Referenced.UnionWith(source.Referenced);
        target.ReferencedBasenames.UnionWith(source.ReferencedBasenames);
    }

    private static void ScanOsuFile(string path, FileReferences references)
    {
        string section = "";

        foreach (var rawLine in File.ReadLines(path))
        {
            var line = rawLine.Trim();

            if (line.Length == 0 || line.StartsWith("//"))
                continue;

            if (line.StartsWith("[") && line.EndsWith("]"))
            {
                section = line;
                continue;
            }

            if (
                section.Equals("[General]", StringComparison.OrdinalIgnoreCase)
                && line.StartsWith("AudioFilename:", StringComparison.OrdinalIgnoreCase)
            )
            {
                references.AddAudio(line[(line.IndexOf(':') + 1)..]);
                continue;
            }

            if (section.Equals("[Events]", StringComparison.OrdinalIgnoreCase))
            {
                var filename = ExtractEventFilename(line);
                var eventType = ExtractEventType(line);

                references.AddReferenced(filename);

                if (filename is not null)
                {
                    if (eventType is "0" or "Background")
                    {
                        references.AddBackground(filename);
                    }
                    else if (eventType is "1" or "Video")
                    {
                        references.AddVideo(filename);
                    }
                    else if (eventType.Equals("Sprite", StringComparison.OrdinalIgnoreCase))
                    {
                        references.AddStoryboard(filename);
                        if (IsBackgroundStoryboardSprite(line))
                            references.AddBackground(filename);
                    }
                    else if (eventType.Equals("Animation", StringComparison.OrdinalIgnoreCase))
                    {
                        references.AddStoryboard(filename);
                        references.AddAnimationPrefix(filename);
                    }
                    else if (eventType.Equals("Sample", StringComparison.OrdinalIgnoreCase))
                    {
                        references.AddHitsound(filename);
                    }
                    else if (eventType == "3")
                    {
                        references.AddHitsound(filename);
                    }
                }

                continue;
            }

            if (section.Equals("[HitObjects]", StringComparison.OrdinalIgnoreCase))
            {
                var parts = line.Split(',');
                if (parts.Length == 0)
                    continue;

                var samples = parts[^1].Split(':');
                if (samples.Length >= 5)
                    references.AddHitsound(samples[^1]);
            }
        }
    }

    private static void ScanStoryboardFile(string path, FileReferences references)
    {
        foreach (var rawLine in File.ReadLines(path))
        {
            var line = rawLine.Trim();

            if (line.StartsWith("Sprite,", StringComparison.OrdinalIgnoreCase))
            {
                var filename = ExtractEventFilename(line);
                references.AddReferenced(filename);
                if (filename is not null)
                    references.AddStoryboard(filename);
                if (IsBackgroundStoryboardSprite(line) && filename is not null)
                    references.AddBackground(filename);
            }
            else if (line.StartsWith("Animation,", StringComparison.OrdinalIgnoreCase))
            {
                var filename = ExtractEventFilename(line);
                references.AddReferenced(filename);
                if (filename is not null)
                    references.AddStoryboard(filename);
                references.AddAnimationPrefix(filename ?? "");
            }
            else if (line.StartsWith("Sample,", StringComparison.OrdinalIgnoreCase))
            {
                var filename = ExtractEventFilename(line);
                references.AddReferenced(filename);
                if (filename is not null)
                    references.AddHitsound(filename);
            }
        }
    }

    private static bool IsReferenceFile(string filename) =>
        Path.GetExtension(filename).Equals(".osu", StringComparison.OrdinalIgnoreCase)
        || Path.GetExtension(filename).Equals(".osb", StringComparison.OrdinalIgnoreCase);

    private static bool IsBackgroundStoryboardSprite(string value)
    {
        var parts = value.Split(',', 4);
        return parts.Length > 1
            && parts[0].Trim().Equals("Sprite", StringComparison.OrdinalIgnoreCase)
            && parts[1].Trim().Equals("Background", StringComparison.OrdinalIgnoreCase);
    }

    private static string? ExtractQuotedFilename(string value)
    {
        var start = value.IndexOf('"');
        if (start < 0)
            return null;

        var end = value.IndexOf('"', start + 1);
        return end > start ? value[(start + 1)..end] : null;
    }

    private static string? ExtractEventFilename(string value)
    {
        var quoted = ExtractQuotedFilename(value);
        if (!string.IsNullOrWhiteSpace(quoted))
            return quoted;

        var parts = value.Split(',');
        if (parts.Length == 0)
            return null;

        var eventType = parts[0].Trim();

        if (
            (
                eventType.Equals("Sprite", StringComparison.OrdinalIgnoreCase)
                || eventType.Equals("Animation", StringComparison.OrdinalIgnoreCase)
                || eventType.Equals("Sample", StringComparison.OrdinalIgnoreCase)
            )
            && parts.Length > 3
        )
            return parts[3].Trim().Trim('"');

        if ((eventType is "0" or "1" or "3" or "Background" or "Video") && parts.Length > 2)
            return parts[2].Trim().Trim('"');

        return null;
    }

    private static string ExtractEventType(string value)
    {
        var comma = value.IndexOf(',');
        return (comma < 0 ? value : value[..comma]).Trim();
    }

    private static long GetFileSize(string path)
    {
        if (!File.Exists(path))
            return 0;

        try
        {
            return new FileInfo(path).Length;
        }
        catch
        {
            return 0;
        }
    }

    private static string GetRealmFilePath(string osuPath, string hash)
    {
        if (hash.Length < 2)
            return "";

        return Path.Combine(osuPath, "files", hash[..1], hash[..2], hash);
    }

    private sealed class ThrottledProgress : IProgress<int>
    {
        private readonly IProgress<int> inner;
        private readonly object gate = new();
        private long lastReportTicks;
        private int lastValue = -1;

        public ThrottledProgress(IProgress<int> inner)
        {
            this.inner = inner;
        }

        public void Report(int value)
        {
            var now = Environment.TickCount64;
            bool shouldReport;

            lock (gate)
            {
                shouldReport = value == 100
                    || value != lastValue && now - lastReportTicks >= 100;

                if (!shouldReport)
                    return;

                lastReportTicks = now;
                lastValue = value;
            }

            inner.Report(value);
        }
    }
}
