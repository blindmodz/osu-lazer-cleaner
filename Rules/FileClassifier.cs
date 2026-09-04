using System.IO;

namespace LazerDifficultyCleaner.GUI;

public enum FileKind
{
    Video,
    Background,
    Storyboard,
    Hitsound,
    Skin,
    Leftover,
    ReferencedCustom,
    Unreferenced,
    UnknownExtension,
    Auxiliary,
}

[Flags]
public enum FileUsageKind
{
    None = 0,
    MainAudio = 1,
    Background = 2,
    Video = 4,
    Storyboard = 8,
    Hitsound = 16,
    SkinElement = 32,
    Leftover = 64,
    Unknown = 128,
}

public sealed record FileClassification(
    FileKind Type,
    FileUsageKind Usage,
    string Reason,
    bool IsReferenced,
    bool SafeToDelete
);

public static class FileClassifier
{
    public static FileClassification Classify(string filename, FileReferences references)
    {
        var normalized = Normalize(filename);
        var extension = Path.GetExtension(filename).ToLowerInvariant();
        var baseName = Path.GetFileName(filename);

        if (references.ContainsAudio(normalized))
            return new(FileKind.Unreferenced, FileUsageKind.MainAudio, "Main audio", true, false);

        if (references.ContainsVideo(normalized))
            return new(FileKind.Video, FileUsageKind.Video, "Referenced by Events", true, false);

        if (references.ContainsBackground(normalized))
            return new(
                FileKind.Background,
                FileUsageKind.Background,
                "Referenced by Events",
                true,
                false
            );

        if (references.ContainsStoryboard(normalized) || extension == ".osb")
            return new(
                FileKind.Storyboard,
                FileUsageKind.Storyboard,
                "Referenced by storyboard",
                true,
                false
            );

        if (references.ContainsHitsound(normalized))
            return new(
                FileKind.Hitsound,
                FileUsageKind.Hitsound,
                "Referenced by HitObjects",
                true,
                false
            );

        if (LooksLikeStoryboardPath(normalized))
            return new(
                FileKind.Storyboard,
                FileUsageKind.Storyboard,
                "Path associated with storyboard",
                false,
                false
            );

        if (LooksLikeHitsoundPath(normalized) || LooksLikeHitsoundFile(baseName, extension))
            return new(
                FileKind.Hitsound,
                FileUsageKind.Hitsound,
                "Path associated with audio resource",
                false,
                false
            );

        if (references.ContainsReferenced(normalized))
        {
            if (LooksLikeStoryboardPath(normalized))
                return new(
                    FileKind.Storyboard,
                    FileUsageKind.Storyboard,
                    "Referenced by storyboard",
                    true,
                    false
                );

            if (LooksLikeHitsoundPath(normalized))
                return new(
                    FileKind.Hitsound,
                    FileUsageKind.Hitsound,
                    "Referenced as audio resource",
                    true,
                    false
                );

            return new(
                FileKind.ReferencedCustom,
                FileUsageKind.Unknown,
                "Referenced in beatmapset",
                true,
                false
            );
        }

        if (LooksLikeSkinElement(baseName))
            return new(
                FileKind.Skin,
                FileUsageKind.SkinElement,
                "Matches a skin element name",
                false,
                false
            );

        if (IsLeftoverFile(baseName, extension))
            return new(
                FileKind.Leftover,
                FileUsageKind.Leftover,
                "System temporary file",
                false,
                true
            );

        if (IsAuxiliaryFile(baseName, extension))
            return new(
                FileKind.Auxiliary,
                FileUsageKind.Unknown,
                "Beatmapset auxiliary file",
                false,
                false
            );

        if (IsKnownBeatmapExtension(extension))
            return new(
                FileKind.Unreferenced,
                FileUsageKind.Unknown,
                "No reference found within beatmapset",
                false,
                false
            );

        return new(
            FileKind.UnknownExtension,
            FileUsageKind.Unknown,
            "Unrecognized extension for a beatmap resource",
            false,
            false
        );
    }

    public static string Normalize(string filename) =>
        filename.Trim().Trim('"').Replace('\\', '/').ToLowerInvariant();

    private static bool LooksLikeSkinElement(string filename)
    {
        string[] prefixes =
        {
            "approachcircle",
            "cursor",
            "cursortrail",
            "hitcircle",
            "hitcircleoverlay",
            "slider",
            "sliderb",
            "sliderfollowcircle",
            "reversearrow",
            "followpoint",
            "spinner",
            "scorebar",
            "lighting",
            "comboburst",
            "score-",
            "default-",
            "ranking-",
            "pause-",
            "play-",
            "menu-",
            "section-",
            "sectionpass",
            "sectionfail",
            "selection-",
            "mod-",
            "mania-",
            "taiko-",
            "catch-",
            "hit",
            "soft-",
            "drum-",
            "normal-",
            "spinner-",
            "button-",
            "combobreak",
            "count",
            "fail-background",
            "fruit-",
            "go",
            "gos",
            "hit0",
            "hit100",
            "inputoverlay-",
            "particle100",
            "particle300",
            "particle50",
            "ready",
            "sliderscorepoint",
            "spinnerbonus",
            "spinnerspin",
            "taikobigcircle",
            "taikohitcircle",
            "failsound",
            "applause",
            "menuclick",
            "playfield",
            "arrow-warning",
            "star",
        };

        if (prefixes.Any(prefix => filename.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            return true;

        string[] names =
        {
            "comboburst",
            "hitcircle",
            "hitcircleoverlay",
            "sliderfollowcircle",
            "reversearrow",
            "followpoint",
            "spinnercircle",
            "spinnerbottom",
            "spinnertop",
            "spinner-middle",
            "spinner-metre",
            "scorebar",
            "scorebar-bg",
            "scorebar-colour",
            "scorebar-marker",
            "scorebar-ki",
            "scorebar-kidanger",
        };

        return names.Any(name => filename.StartsWith(name, StringComparison.OrdinalIgnoreCase));
    }

    private static bool LooksLikeStoryboardPath(string filename)
    {
        var path = filename.Replace('\\', '/');

        return path.StartsWith("sb/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("sbk/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("bs/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("new sb/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("storyboard/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("time travel/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("lazer/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("ending/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("introruby/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("introtrance/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("reallyrics/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("lyric2/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("stuff/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("orangeshift/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("kiss scene/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("tarra/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("s1b/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("letter/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("texts/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("particles/", StringComparison.OrdinalIgnoreCase)
            || path.Contains("/sb/", StringComparison.OrdinalIgnoreCase)
            || path.Contains("/storyboard/", StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksLikeHitsoundPath(string filename)
    {
        var path = filename.Replace('\\', '/');

        return path.StartsWith("keysound/", StringComparison.OrdinalIgnoreCase)
            || path.Contains("/keysound/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("se/", StringComparison.OrdinalIgnoreCase)
            || path.Contains("hitsound", StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksLikeHitsoundFile(string filename, string extension)
    {
        if (extension is not (".wav" or ".ogg" or ".mp3"))
            return false;

        return filename.StartsWith("hit ", StringComparison.OrdinalIgnoreCase)
            || filename.StartsWith("hit_", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsLeftoverFile(string filename, string extension) =>
        filename.Equals("thumbs.db", StringComparison.OrdinalIgnoreCase)
        || filename.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)
        || filename.Equals(".ds_store", StringComparison.OrdinalIgnoreCase)
        || extension.Equals(".url", StringComparison.OrdinalIgnoreCase);

    private static bool IsAuxiliaryFile(string filename, string extension) =>
        extension is ".txt" or ".csv" or ".zip" or ".rar" or ".os";

    private static bool IsKnownBeatmapExtension(string extension) =>
        extension
            is ".png"
                or ".jpg"
                or ".jpeg"
                or ".bmp"
                or ".gif"
                or ".mp3"
                or ".ogg"
                or ".wav"
                or ".flac"
                or ".aac"
                or ".avi"
                or ".wmv"
                or ".flv"
                or ".mp4"
                or ".mpg"
                or ".mov"
                or ".mkv"
                or ".m4v"
                or ".mpeg"
                or ".3gp"
                or ".webm";
}
