using System.ComponentModel;
using System.IO;

namespace LazerDifficultyCleaner.GUI;

public class FileCandidate : INotifyPropertyChanged
{
    private bool selected = true;

    public bool Selected
    {
        get => selected;
        set
        {
            if (selected == value)
                return;

            selected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
        }
    }

    public Guid SetId { get; set; }

    public string FileHash { get; set; } = "";

    public FileKind Type { get; set; }

    public string ClassificationReason { get; set; } = "";

    public bool IsReferenced { get; set; }

    public bool SafeToDelete { get; set; }

    public string Artist { get; set; } = "";

    public string Title { get; set; } = "";

    public string FileName { get; set; } = "";

    public string PhysicalPath { get; set; } = "";

    public long SizeBytes { get; set; }

    public string Extension => Path.GetExtension(FileName).ToLowerInvariant();

    public string SizeDisplay
    {
        get { return FileSizeFormatter.Format(SizeBytes); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
