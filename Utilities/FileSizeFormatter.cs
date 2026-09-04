namespace LazerDifficultyCleaner.GUI;

public static class FileSizeFormatter
{
    public static string Format(long bytes)
    {
        const double KiloByte = 1024d;
        const double MegaByte = KiloByte * 1024d;
        const double GigaByte = MegaByte * 1024d;

        double size = bytes;

        if (size >= GigaByte)
            return $"{size / GigaByte:0.00} GB";

        if (size >= MegaByte)
            return $"{size / MegaByte:0.00} MB";

        if (size >= KiloByte)
            return $"{size / KiloByte:0.00} KB";

        return $"{bytes} B";
    }
}
