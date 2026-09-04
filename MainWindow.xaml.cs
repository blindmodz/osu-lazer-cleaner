using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace LazerDifficultyCleaner.GUI;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel viewModel = new();
    private readonly OsuLazerService osuLazerService = new();
    private readonly DialogService dialogService = new();
    private readonly CancellationTokenSource lifetimeCancellation = new();
    private CancellationTokenSource? fileAnalysisCancellation;

    private ObservableCollection<DifficultyCandidate> candidates => viewModel.Candidates;
    private ObservableCollection<FileCandidate> fileCandidates => viewModel.FileCandidates;

    public MainWindow()
    {
        InitializeComponent();

        ResultsGrid.ItemsSource = candidates;
        FileResultsGrid.ItemsSource = fileCandidates;
    }

    protected override void OnClosed(EventArgs e)
    {
        fileAnalysisCancellation?.Cancel();
        lifetimeCancellation.Cancel();
        fileAnalysisCancellation?.Dispose();
        lifetimeCancellation.Dispose();
        base.OnClosed(e);
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Select the osu!lazer data folder" };

        if (dialog.ShowDialog() == true)
            OsuPathTextBox.Text = dialog.FolderName;
    }

    private void CreateBackup_Click(object sender, RoutedEventArgs e)
    {
        string osuPath = OsuPathTextBox.Text.Trim();
        string realmPath = osuLazerService.GetRealmPath(osuPath);

        if (!File.Exists(realmPath))
        {
            dialogService.Warning("client.realm was not found at:\n\n" + realmPath);
            return;
        }

        if (osuLazerService.IsRunning())
        {
            dialogService.Warning(
                "Close osu!lazer before creating the backup.",
                "osu!lazer is running"
            );
            return;
        }

        try
        {
            string backupPath = osuLazerService.CreateBackup(realmPath);
            dialogService.Information("Backup created successfully:\n\n" + backupPath);
        }
        catch (Exception ex)
        {
            dialogService.Error(ex.Message, "The backup could not be created");
        }
    }

    private async void Analyze_Click(object sender, RoutedEventArgs e)
    {
        string osuPath = OsuPathTextBox.Text.Trim();

        if (!Directory.Exists(osuPath))
        {
            dialogService.Warning("The selected folder does not exist.");

            return;
        }

        string realmPath = osuLazerService.GetRealmPath(osuPath);

        if (!File.Exists(realmPath))
        {
            dialogService.Warning("client.realm was not found at:\n\n" + realmPath);

            return;
        }

        var filters = DifficultyFilterFactory.Create(
            EasyCheckBox.IsChecked == true,
            EasyStarsTextBox.Text,
            NormalCheckBox.IsChecked == true,
            NormalStarsTextBox.Text,
            AdvancedCheckBox.IsChecked == true,
            AdvancedStarsTextBox.Text,
            HardCheckBox.IsChecked == true,
            HardStarsTextBox.Text
        );

        candidates.Clear();
        StatusText.Text = "Analyzing...";

        try
        {
            var allowedStatuses = DifficultyFilterFactory.GetAllowedStatuses(
                WipCheckBox.IsChecked == true,
                PendingCheckBox.IsChecked == true,
                RankedCheckBox.IsChecked == true,
                ApprovedCheckBox.IsChecked == true,
                QualifiedCheckBox.IsChecked == true,
                LovedCheckBox.IsChecked == true
            );
            var service = new DifficultyAnalysisService(osuLazerService);
            var result = await Task.Run(
                () => service.Analyze(realmPath, filters, allowedStatuses),
                lifetimeCancellation.Token
            );

            foreach (var candidate in result.Candidates)
                candidates.Add(candidate);

            StatusText.Text = viewModel.GetDifficultyStatus();
        }
        catch (Exception ex)
        {
            StatusText.Text = "Analysis error.";

            dialogService.Error(ex.ToString(), "Error reading Realm");
        }
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        viewModel.SelectAllDifficulties();

        ResultsGrid.Items.Refresh();

        StatusText.Text = viewModel.GetDifficultyStatus();
    }

    private void SelectNone_Click(object sender, RoutedEventArgs e)
    {
        viewModel.SelectNoDifficulties();

        ResultsGrid.Items.Refresh();

        StatusText.Text = viewModel.GetDifficultyStatus();
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        ResultsGrid.CommitEdit();
        ResultsGrid.CommitEdit();

        var selected = candidates.Where(x => x.Selected).ToList();
        if (selected.Count == 0)
        {
            dialogService.Information("No difficulties selected.");
            return;
        }

        string realmPath = osuLazerService.GetRealmPath(OsuPathTextBox.Text.Trim());
        if (!File.Exists(realmPath))
        {
            dialogService.Error("client.realm was not found.");
            return;
        }

        if (osuLazerService.IsRunning())
        {
            dialogService.Warning(
                "osu!lazer is running.\n\nClose it completely before removing difficulties.",
                "osu!lazer is running"
            );
            return;
        }

        if (
            !dialogService.Confirm(
                $"{selected.Count} difficulties will be removed.\n\n"
                    + "Make sure to create a backup before continuing.\n\n"
                    + "At least one difficulty will be kept in each beatmapset.\n\n"
                    + "Continue?",
                "Confirm deletion"
            )
        )
            return;

        try
        {
            var result = await Task.Run(
                () => new DifficultyDeletionService(osuLazerService).Delete(realmPath, selected),
                lifetimeCancellation.Token
            );

            candidates.Clear();
            StatusText.Text = $"{result.Deleted} removed · {result.Skipped} skipped";
            dialogService.Information(
                $"Removal completed.\n\nRemoved: {result.Deleted}\nSkipped: {result.Skipped}"
            );
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = "Removal cancelled.";
        }
        catch (Exception ex)
        {
            dialogService.Error(ex.ToString(), "Error removing difficulties");
        }
    }

    private async void AnalyzeFiles_Click(object sender, RoutedEventArgs e)
    {
        string osuPath = OsuPathTextBox.Text.Trim();
        string realmPath = osuLazerService.GetRealmPath(osuPath);

        if (!File.Exists(realmPath))
        {
            dialogService.Warning("client.realm was not found.");
            return;
        }

        var enabledKinds = FileFilterFactory.Create(
            VideosCheckBox.IsChecked == true,
            SkinElementsCheckBox.IsChecked == true,
            StoryboardElementsCheckBox.IsChecked == true,
            BackgroundsCheckBox.IsChecked == true,
            HitsoundsCheckBox.IsChecked == true,
            LeftoverFilesCheckBox.IsChecked == true,
            UncommonFilesCheckBox.IsChecked == true
        );

        if (enabledKinds.Count == 0)
        {
            dialogService.Information("Select at least one file type.");
            return;
        }

        fileCandidates.Clear();
        FilesFoundText.Text = "Preparing analysis...";
        FilesSelectedText.Text = "";
        FileProgressBar.Visibility = Visibility.Visible;
        FileProgressBar.Value = 0;
        AnalyzeFilesButton.IsEnabled = false;
        CancelFilesButton.IsEnabled = true;

        fileAnalysisCancellation?.Cancel();
        fileAnalysisCancellation?.Dispose();
        var cancellation = new CancellationTokenSource();
        fileAnalysisCancellation = cancellation;

        try
        {
            var progress = new Progress<int>(value =>
            {
                FileProgressBar.Value = value;
                FilesFoundText.Text = $"Analyzing files... {value}%";
            });

            var results = await Task.Run(
                () =>
                    new FileAnalysisCoordinator(osuLazerService).Analyze(
                        osuPath,
                        realmPath,
                        enabledKinds,
                        progress,
                        cancellation.Token
                    ),
                cancellation.Token
            );

            foreach (var result in results)
                fileCandidates.Add(result);

            FileProgressBar.Value = 100;
            UpdateFileStatus();
        }
        catch (OperationCanceledException)
        {
            FilesFoundText.Text = "Analysis cancelled.";
        }
        catch (Exception ex)
        {
            FilesFoundText.Text = "Analysis error.";

            dialogService.Error(ex.ToString(), "Error analyzing files");
        }
        finally
        {
            AnalyzeFilesButton.IsEnabled = true;
            CancelFilesButton.IsEnabled = false;

            if (ReferenceEquals(fileAnalysisCancellation, cancellation))
            {
                fileAnalysisCancellation = null;
                cancellation.Dispose();
            }
        }
    }

    private void CancelFiles_Click(object sender, RoutedEventArgs e)
    {
        fileAnalysisCancellation?.Cancel();
        CancelFilesButton.IsEnabled = false;
        FilesFoundText.Text = "Cancelling...";
    }

    private void SelectAllFiles_Click(object sender, RoutedEventArgs e)
    {
        viewModel.SelectAllFiles();

        FileResultsGrid.Items.Refresh();

        UpdateFileStatus();
    }

    private void SelectNoneFiles_Click(object sender, RoutedEventArgs e)
    {
        viewModel.SelectNoFiles();

        FileResultsGrid.Items.Refresh();

        UpdateFileStatus();
    }

    private void UpdateFileStatus()
    {
        var status = viewModel.GetFileStatus();
        FilesFoundText.Text = status.Found;
        FilesSelectedText.Text = status.Selected;
    }

    private async void DeleteFiles_Click(object sender, RoutedEventArgs e)
    {
        FileResultsGrid.CommitEdit();
        FileResultsGrid.CommitEdit();

        var selected = fileCandidates.Where(x => x.Selected).ToList();
        if (selected.Count == 0)
        {
            dialogService.Information("No files selected.");
            return;
        }

        string osuPath = OsuPathTextBox.Text.Trim();
        string realmPath = osuLazerService.GetRealmPath(osuPath);
        if (!File.Exists(realmPath))
        {
            dialogService.Warning("client.realm was not found.");
            return;
        }

        if (osuLazerService.IsRunning())
        {
            dialogService.Warning(
                "Close osu!lazer before modifying files.",
                "osu!lazer is running"
            );
            return;
        }

        long selectedBytes = selected.Sum(x => x.SizeBytes);
        if (
            !dialogService.Confirm(
                $"{selected.Count} files will be removed ({FileSizeFormatter.Format(selectedBytes)}).\n\n"
                    + "Make sure you have created a backup before continuing.\n\n"
                    + "osu!lazer will remove physical files with no remaining references on startup.\n\n"
                    + "Continue?"
            )
        )
            return;

        DeleteFilesButton.IsEnabled = false;
        SelectAllFilesButton.IsEnabled = false;
        SelectNoneFilesButton.IsEnabled = false;
        FileProgressBar.Visibility = Visibility.Visible;
        FileProgressBar.Value = 0;
        FilesFoundText.Text = "Deleting files... 0%";
        FilesSelectedText.Text = $"Processed: 0 of {selected.Count} files";

        try
        {
            var progress = new Progress<int>(value =>
                UpdateDeletionProgress(value, selected.Count)
            );
            var result = await Task.Run(
                () => new FileDeletionService(osuLazerService).Delete(osuPath, selected, progress),
                lifetimeCancellation.Token
            );

            FileProgressBar.Value = 100;
            fileCandidates.Clear();
            UpdateFileStatus();

            dialogService.Information(
                $"Process completed.\n\nRemoved: {result.Deleted}\n"
                    + $"Skipped: {result.Skipped}\n\n"
                    + "Open osu!lazer to clean up orphaned files."
            );
        }
        catch (OperationCanceledException)
        {
            FilesFoundText.Text = "Deletion cancelled.";
        }
        catch (Exception ex)
        {
            FilesFoundText.Text = "Deletion error.";
            dialogService.Error(ex.ToString(), "Error deleting files");
        }
        finally
        {
            DeleteFilesButton.IsEnabled = true;
            SelectAllFilesButton.IsEnabled = true;
            SelectNoneFilesButton.IsEnabled = true;
        }
    }

    private void UpdateDeletionProgress(int processed, int total)
    {
        int percentage = total == 0 ? 100 : processed * 100 / total;
        FileProgressBar.Value = percentage;
        FilesFoundText.Text = $"Deleting files... {percentage}%";
        FilesSelectedText.Text = $"Processed: {processed} of {total} files";
    }
}
