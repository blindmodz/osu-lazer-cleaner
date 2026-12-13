using System.Collections.ObjectModel;

namespace LazerDifficultyCleaner.GUI;

public sealed class MainWindowViewModel
{
    public ObservableCollection<DifficultyCandidate> Candidates { get; } = new();

    public ObservableCollection<FileCandidate> FileCandidates { get; } = new();

    public ObservableCollection<FileCandidateGroup> FileGroups { get; } = new();

    public string DifficultyStatus { get; set; } = "No analysis has been performed yet.";

    public string FileStatus { get; set; } = "Found: 0 files · 0 MB";

    public string SelectedFileStatus { get; set; } = "Selected: 0 files · 0 MB";

    public void SelectAllDifficulties()
    {
        foreach (var candidate in Candidates)
            candidate.Selected = true;
    }

    public void SelectNoDifficulties()
    {
        foreach (var candidate in Candidates)
            candidate.Selected = false;
    }

    public void SelectAllFiles()
    {
        foreach (var file in FileCandidates)
            file.Selected = true;
    }

    public void SelectNoFiles()
    {
        foreach (var file in FileCandidates)
            file.Selected = false;
    }

    public string GetDifficultyStatus()
    {
        int selected = Candidates.Count(x => x.Selected);
        return $"{Candidates.Count} found · {selected} selected";
    }

    public (string Found, string Selected) GetFileStatus()
    {
        long totalBytes = FileCandidates.Sum(x => x.SizeBytes);
        var selected = FileCandidates.Where(x => x.Selected).ToList();
        long selectedBytes = selected.Sum(x => x.SizeBytes);

        return (
            $"Found: {FileCandidates.Count} files · {FileSizeFormatter.Format(totalBytes)}",
            $"Selected: {selected.Count} files · {FileSizeFormatter.Format(selectedBytes)}"
        );
    }
}
