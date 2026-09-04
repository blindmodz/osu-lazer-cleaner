using System.IO;

namespace LazerDifficultyCleaner.GUI;

public sealed class FileReferences
{
    public HashSet<string> Audio { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Backgrounds { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Videos { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Storyboards { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Hitsounds { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> AnimationPrefixes { get; } = new(StringComparer.OrdinalIgnoreCase);

    public HashSet<string> Referenced { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool ContainsAudio(string filename) => Contains(Audio, filename);

    public bool ContainsBackground(string filename) => Contains(Backgrounds, filename);

    public bool ContainsVideo(string filename) => Contains(Videos, filename);

    public bool ContainsStoryboard(string filename) =>
        Contains(Storyboards, filename) || IsAnimationFrame(filename);

    public bool ContainsHitsound(string filename) => Contains(Hitsounds, filename);

    public bool ContainsReferenced(string filename) => Contains(Referenced, filename);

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

    private static bool Contains(HashSet<string> values, string filename)
    {
        var normalized = FileClassifier.Normalize(filename);

        if (values.Contains(normalized))
            return true;

        var basename = Path.GetFileName(normalized);

        return !string.IsNullOrWhiteSpace(basename)
            && values.Any(value =>
                string.Equals(Path.GetFileName(value), basename, StringComparison.OrdinalIgnoreCase)
            );
    }
}
