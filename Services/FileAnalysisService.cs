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
        var results = new List<FileCandidate>();
        var referencesByHash = new Dictionary<string, FileReferences>(
            StringComparer.OrdinalIgnoreCase
        );
        var sizesByHash = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        var total = sets.Count;

        for (int index = 0; index < total; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var set = sets[index];
            var references = GetReferences(osuPath, set.Files, referencesByHash);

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

                if (references.ContainsAudio(normalized))
                    continue;

                var classification = FileClassifier.Classify(usage.Filename, references);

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

            progress?.Report(total == 0 ? 100 : (index + 1) * 100 / total);
        }

        return results
            .OrderBy(x => x.Type)
            .ThenBy(x => x.Artist)
            .ThenBy(x => x.Title)
            .ThenBy(x => x.FileName)
            .ToList();
    }

    private static FileReferences GetReferences(
        string osuPath,
        IReadOnlyList<FileUsageSnapshot> files,
        Dictionary<string, FileReferences> cache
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

            if (!cache.TryGetValue(usage.Hash, out var fileReferences))
            {
                fileReferences = new FileReferences();
                var path = GetRealmFilePath(osuPath, usage.Hash);

                if (File.Exists(path))
                {
                    try
                    {
                        if (extension.Equals(".osu", StringComparison.OrdinalIgnoreCase))
                            ScanOsuFile(path, fileReferences);
                        else
                            ScanStoryboardFile(path, fileReferences);
                    }
                    catch { }
                }

                cache[usage.Hash] = fileReferences;
            }

            Merge(result, fileReferences);
        }

        return result;
    }

    private static void Merge(FileReferences target, FileReferences source)
    {
        target.Audio.UnionWith(source.Audio);
        target.Backgrounds.UnionWith(source.Backgrounds);
        target.Videos.UnionWith(source.Videos);
        target.Storyboards.UnionWith(source.Storyboards);
        target.Hitsounds.UnionWith(source.Hitsounds);
        target.AnimationPrefixes.UnionWith(source.AnimationPrefixes);
        target.Referenced.UnionWith(source.Referenced);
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
                Add(references.Audio, line[(line.IndexOf(':') + 1)..]);
                continue;
            }

            if (section.Equals("[Events]", StringComparison.OrdinalIgnoreCase))
            {
                var filename = ExtractEventFilename(line);

                Add(references.Referenced, filename);

                if (
                    line.StartsWith("0,")
                    || line.StartsWith("Background,", StringComparison.OrdinalIgnoreCase)
                )
                    Add(references.Backgrounds, filename);
                else if (
                    line.StartsWith("1,")
                    || line.StartsWith("Video,", StringComparison.OrdinalIgnoreCase)
                )
                    Add(references.Videos, filename);
                else if (line.StartsWith("Sprite,", StringComparison.OrdinalIgnoreCase))
                    Add(references.Storyboards, filename);
                else if (line.StartsWith("Animation,", StringComparison.OrdinalIgnoreCase))
                {
                    Add(references.Storyboards, filename);
                    references.AddAnimationPrefix(filename ?? "");
                }
                else if (line.StartsWith("3,"))
                    Add(references.Hitsounds, filename);

                continue;
            }

            if (section.Equals("[HitObjects]", StringComparison.OrdinalIgnoreCase))
            {
                var parts = line.Split(',');
                if (parts.Length == 0)
                    continue;

                var samples = parts[^1].Split(':');
                if (samples.Length >= 5)
                    Add(references.Hitsounds, samples[^1]);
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
                Add(references.Referenced, filename);
                Add(references.Storyboards, filename);
            }
            else if (line.StartsWith("Animation,", StringComparison.OrdinalIgnoreCase))
            {
                var filename = ExtractEventFilename(line);
                Add(references.Referenced, filename);
                Add(references.Storyboards, filename);
                references.AddAnimationPrefix(filename ?? "");
            }
        }
    }

    private static void Add(HashSet<string> values, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            values.Add(FileClassifier.Normalize(value));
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

        if (
            (
                parts[0].Equals("Sprite", StringComparison.OrdinalIgnoreCase)
                || parts[0].Equals("Animation", StringComparison.OrdinalIgnoreCase)
            )
            && parts.Length > 3
        )
            return parts[3].Trim().Trim('"');

        if ((parts[0] == "0" || parts[0] == "1" || parts[0] == "3") && parts.Length > 2)
            return parts[2].Trim().Trim('"');

        return null;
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
}
