namespace LazerDifficultyCleaner.GUI;

public static class FileFilterFactory
{
    public static HashSet<FileKind> Create(
        bool videos,
        bool skin,
        bool storyboards,
        bool backgrounds,
        bool hitsounds,
        bool leftovers,
        bool uncommon
    )
    {
        var result = new HashSet<FileKind>();

        if (videos)
            result.Add(FileKind.Video);
        if (skin)
            result.Add(FileKind.Skin);
        if (storyboards)
            result.Add(FileKind.Storyboard);
        if (backgrounds)
            result.Add(FileKind.Background);
        if (hitsounds)
            result.Add(FileKind.Hitsound);
        if (leftovers)
            result.Add(FileKind.Leftover);
        if (uncommon)
        {
            result.Add(FileKind.ReferencedCustom);
            result.Add(FileKind.Unreferenced);
            result.Add(FileKind.UnknownExtension);
            result.Add(FileKind.Auxiliary);
        }

        return result;
    }
}
