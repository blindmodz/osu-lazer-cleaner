using System.IO;

namespace LazerDifficultyCleaner.GUI;

public sealed class FileReferences
{
    public HashSet<string> Audio { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> AudioBasenames { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Backgrounds { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> BackgroundBasenames { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Videos { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> VideoBasenames { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Storyboards { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> StoryboardBasenames { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Hitsounds { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> HitsoundBasenames { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> AnimationPrefixes { get; } = new(StringComparer.OrdinalIgnoreCase);

    public HashSet<string> Referenced { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> ReferencedBasenames { get; } = new(StringComparer.OrdinalIgnoreCase);

    public void AddAudio(string value) => Add(Audio, AudioBasenames, value);

    public void AddBackground(string value) => Add(Backgrounds, BackgroundBasenames, value);

    public void AddVideo(string value) => Add(Videos, VideoBasenames, value);

    public void AddStoryboard(string value) => Add(Storyboards, StoryboardBasenames, value);

    public void AddHitsound(string value) => Add(Hitsounds, HitsoundBasenames, value);

    public bool ContainsAudio(string filename) => Contains(Audio, AudioBasenames, filename);

    public bool ContainsBackground(string filename) =>
        Contains(Backgrounds, BackgroundBasenames, filename);

    public bool ContainsVideo(string filename) => Contains(Videos, VideoBasenames, filename);

    public bool ContainsStoryboard(string filename) =>
        Contains(Storyboards, StoryboardBasenames, filename) || IsAnimationFrame(filename);

    public bool ContainsHitsound(string filename) =>
        Contains(Hitsounds, HitsoundBasenames, filename);

    public bool ContainsReferenced(string filename) =>
        Contains(Referenced, ReferencedBasenames, filename);

    public void AddReferenced(string? value) => Add(Referenced, ReferencedBasenames, value);

    public void AddAnimationPrefix(string filename)
    {
        var normalized = FileClassifier.Normalize(filename);
        if (string.IsNullOrWhiteSpace(normalized))
            return;

        AnimationPrefixes.Add(normalized.TrimEnd('_'));
    }

    private bool IsAnimationFrame(string filename)
    {
        var normalized = FileClassifier.Normalize(filename);
        var withoutExtension = Path.ChangeExtension(normalized, null)?.TrimEnd('.') ?? normalized;
        var basename = Path.GetFileName(withoutExtension);

        return AnimationPrefixes.Any(prefix =>
            IsFrame(withoutExtension, prefix) || IsFrame(basename, Path.GetFileName(prefix))
        );
    }

    private static bool IsFrame(string filename, string prefix)
    {
        if (!filename.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return false;

        var frameNumber = filename[prefix.Length..];
        if (frameNumber.StartsWith('_'))
            frameNumber = frameNumber[1..];

        return frameNumber.Length > 0 && frameNumber.All(char.IsDigit);
    }

    private static bool Contains(
        HashSet<string> values,
        HashSet<string>? basenames,
        string filename
    )
    {
        var normalized = FileClassifier.Normalize(filename);

        if (values.Contains(normalized))
            return true;

        var basename = Path.GetFileName(normalized);
        return !string.IsNullOrWhiteSpace(basename) && (basenames?.Contains(basename) == true);
    }

    private static void Add(HashSet<string> values, HashSet<string> basenames, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;

        var normalized = FileClassifier.Normalize(value);
        if (string.IsNullOrWhiteSpace(normalized))
            return;

        values.Add(normalized);
        var basename = Path.GetFileName(normalized);
        if (!string.IsNullOrWhiteSpace(basename))
            basenames.Add(basename);
    }
}
