using System.Collections.ObjectModel;
using System.ComponentModel;

namespace LazerDifficultyCleaner.GUI;

public sealed class FileCandidateGroup : INotifyPropertyChanged
{
    public FileCandidateGroup(Guid setId, string artist, string title)
    {
        SetId = setId;
        Artist = artist;
        Title = title;
    }

    public Guid SetId { get; }
    public string Artist { get; }
    public string Title { get; }
    public ObservableCollection<FileCandidate> Items { get; } = new();

    public bool? AllSelected
    {
        get
        {
            if (Items.Count == 0)
                return false;

            int selected = Items.Count(item => item.Selected);
            return selected == 0 ? false
                : selected == Items.Count ? true
                : null;
        }
        set
        {
            if (!value.HasValue)
                return;

            foreach (var item in Items)
                item.Selected = value.Value;

            NotifySelectionChanged();
        }
    }

    public string SelectionSummary =>
        $"{Items.Count(item => item.Selected)}/{Items.Count} seleccionados";

    public string Header =>
        string.IsNullOrWhiteSpace(Artist) && string.IsNullOrWhiteSpace(Title)
            ? SetId.ToString()
            : $"{Artist} — {Title}";

    public event PropertyChangedEventHandler? PropertyChanged;

    public void Add(FileCandidate candidate)
    {
        Items.Add(candidate);
        candidate.PropertyChanged += Candidate_PropertyChanged;
        NotifySelectionChanged();
    }

    private void Candidate_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FileCandidate.Selected))
            NotifySelectionChanged();
    }

    private void NotifySelectionChanged()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AllSelected)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectionSummary)));
    }
}
