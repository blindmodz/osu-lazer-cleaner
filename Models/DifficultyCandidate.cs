using System.ComponentModel;

namespace LazerDifficultyCleaner.GUI;

public class DifficultyCandidate : INotifyPropertyChanged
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

    public Guid BeatmapId { get; set; }

    public string Artist { get; set; } = "";

    public string Title { get; set; } = "";

    public string Difficulty { get; set; } = "";

    public int OnlineId { get; set; }

    public double Stars { get; set; }

    public BeatmapStatus SetStatus { get; set; }

    public string StatusName =>
        SetStatus switch
        {
            BeatmapStatus.WIP => "WIP",
            BeatmapStatus.Pending => "Pending",
            BeatmapStatus.Ranked => "Ranked",
            BeatmapStatus.Approved => "Approved",
            BeatmapStatus.Qualified => "Qualified",
            BeatmapStatus.Loved => "Loved",
            _ => ((int)SetStatus).ToString(),
        };

    public event PropertyChangedEventHandler? PropertyChanged;
}
