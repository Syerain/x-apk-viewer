using System.ComponentModel;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;
using XApkViewer.Apk;
using XApkViewer.Cli;
using XApkViewer.Localization;
using XApkViewer.Models;
using XApkViewer.Registration;
using XApkViewer.Settings;
using XApkViewer.Theming;
using XApkViewer.ViewModels;

namespace XApkViewer;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();
    private readonly AppSettings _settings;
    private readonly string? _initialFilePath;
    private ICollectionView? _permissionView;
    private ICollectionView? _componentView;
    private ICollectionView? _fileView;
    private bool _isLoading;
    private string? _currentPath;

    internal MainWindow(string? initialFilePath, AppSettings settings)
    {
        _settings = settings;
        InitializeComponent();
        DataContext = _viewModel;
        _initialFilePath = initialFilePath;

        Loaded += MainWindow_Loaded;
        SourceInitialized += (_, _) => ThemeManager.RegisterWindow(this);
        ThemeManager.ThemeChanged += OnThemeChanged;

        MoreMenu.Opened += (_, _) => UpdateMenuChecks();
        UpdateMenuChecks();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        // Rebuild bindings so converters that resolve palette brushes repaint.
        DataContext = null;
        DataContext = _viewModel;

        if (IsLoaded)
        {
            UpdateMenuChecks();
        }
    }

    private void UpdateMenuChecks()
    {
        string theme = _settings.Theme.ToLowerInvariant();
        ThemeAutoItem.IsChecked = theme is not ("light" or "dark");
        ThemeLightItem.IsChecked = theme == "light";
        ThemeDarkItem.IsChecked = theme == "dark";

        string language = _settings.Language.ToLowerInvariant();
        LanguageAutoItem.IsChecked = language is not ("en" or "zh");
        LanguageEnglishItem.IsChecked = language == "en";
        LanguageChineseItem.IsChecked = language == "zh";
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        Loaded -= MainWindow_Loaded;

        if (!string.IsNullOrWhiteSpace(_initialFilePath))
        {
            await LoadFileAsync(_initialFilePath);
        }
    }

    private async Task LoadFileAsync(string path)
    {
        if (_isLoading)
        {
            return;
        }

        if (!File.Exists(path))
        {
            _viewModel.SetError(S.L("S.Error.FileMissing"), path);
            return;
        }

        _isLoading = true;
        _currentPath = path;
        _viewModel.SetBusy(S.L("S.Busy.Opening"));

        var progress = new Progress<string>(stage => _viewModel.SetStage(stage));

        try
        {
            ApkReport report = await Task.Run(() =>
                ApkAnalyzer.Analyze(path, stage => ((IProgress<string>)progress).Report(stage)));

            _viewModel.ApplyReport(report);
            SetupViews();
            MainTabs.SelectedIndex = 0;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException
                                       or NotSupportedException or ArgumentException)
        {
            _viewModel.SetError(ex.Message, path);
        }
        catch (Exception ex)
        {
            _viewModel.SetError(S.F("S.Error.Unexpected", ex.Message), path);
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void SetupViews()
    {
        _permissionView = CollectionViewSource.GetDefaultView(_viewModel.Permissions);
        _permissionView.Filter = FilterPermission;
        PermissionGrid.ItemsSource = _permissionView;

        _componentView = CollectionViewSource.GetDefaultView(_viewModel.Components);
        _componentView.Filter = FilterComponent;
        ComponentGrid.ItemsSource = _componentView;

        _fileView = CollectionViewSource.GetDefaultView(_viewModel.Files);
        _fileView.Filter = FilterFile;
        FileGrid.ItemsSource = _fileView;

        UpdateFilterCounts();
    }

    private bool FilterPermission(object item)
    {
        if (item is not PermissionInfo permission)
        {
            return false;
        }

        string filter = PermissionFilterBox.Text?.Trim() ?? string.Empty;
        if (filter.Length == 0)
        {
            return true;
        }

        return permission.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)
               || permission.Group.Contains(filter, StringComparison.OrdinalIgnoreCase)
               || permission.Protection.Contains(filter, StringComparison.OrdinalIgnoreCase)
               || (permission.Note?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false);
    }

    private bool FilterComponent(object item)
    {
        if (item is not ComponentInfo component)
        {
            return false;
        }

        string kind = (ComponentKindBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "All components";
        if (kind != "All components" && !string.Equals(component.Kind, kind, StringComparison.Ordinal))
        {
            return false;
        }

        string filter = ComponentFilterBox.Text?.Trim() ?? string.Empty;
        if (filter.Length == 0)
        {
            return true;
        }

        return component.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)
               || (component.Permission?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false)
               || (component.FilterSummary.Contains(filter, StringComparison.OrdinalIgnoreCase));
    }

    private bool FilterFile(object item)
    {
        if (item is not EntryInfo entry)
        {
            return false;
        }

        string filter = FileFilterBox.Text?.Trim() ?? string.Empty;
        return filter.Length == 0 || entry.Path.Contains(filter, StringComparison.OrdinalIgnoreCase);
    }

    private void UpdateFilterCounts()
    {
        UpdateCount(PermissionCountText, _permissionView, _viewModel.Permissions.Count);
        UpdateCount(ComponentCountText, _componentView, _viewModel.Components.Count);
        UpdateCount(FileCountText, _fileView, _viewModel.Files.Count);
    }

    private static void UpdateCount(TextBlock? target, ICollectionView? view, int total)
    {
        if (target is null)
        {
            return;
        }

        if (view is null)
        {
            target.Text = total > 0 ? $"({total})" : string.Empty;
            return;
        }

        int shown = view.Cast<object>().Count();
        target.Text = total == 0
            ? string.Empty
            : shown == total ? $"({total})" : $"({shown} of {total})";
    }

    private void PermissionFilter_TextChanged(object sender, TextChangedEventArgs e)
    {
        _permissionView?.Refresh();
        UpdateFilterCounts();
    }

    private void ComponentFilter_TextChanged(object sender, TextChangedEventArgs e)
    {
        _componentView?.Refresh();
        UpdateFilterCounts();
    }

    private void ComponentKind_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _componentView?.Refresh();
        UpdateFilterCounts();
    }

    private void FileFilter_TextChanged(object sender, TextChangedEventArgs e)
    {
        _fileView?.Refresh();
        UpdateFilterCounts();
    }

    private async void Open_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = S.L("S.Dialog.OpenTitle"),
            Filter = S.L("S.Dialog.ApkFiles"),
            CheckFileExists = true,
            Multiselect = false,
        };

        if (dialog.ShowDialog(this) == true)
        {
            await LoadFileAsync(dialog.FileName);
        }
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        ApkReport? report = _viewModel.Report;
        if (report is null)
        {
            return;
        }

        string baseName = string.IsNullOrWhiteSpace(report.Manifest.PackageName)
            ? Path.GetFileNameWithoutExtension(report.FileName)
            : report.Manifest.PackageName;

        var dialog = new SaveFileDialog
        {
            Title = S.L("S.Dialog.ExportTitle"),
            Filter = S.L("S.Dialog.ExportFilter"),
            FileName = baseName + "-report.txt",
            DefaultExt = ".txt",
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            bool json = dialog.FilterIndex == 2 || dialog.FileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
            string content = json ? ReportFormatter.ToJson(report, true) : ReportFormatter.ToText(report);
            File.WriteAllText(dialog.FileName, content, new UTF8Encoding(false));
            _viewModel.SetStatusMessage(S.F("S.Status.Exported", dialog.FileName));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            MessageBox.Show(this, ex.Message, S.L("S.Dialog.ExportFailed"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void CopySummary_Click(object sender, RoutedEventArgs e)
    {
        ApkReport? report = _viewModel.Report;
        if (report is null)
        {
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Application : {report.DisplayName}");
        sb.AppendLine($"File        : {report.FilePath}");
        sb.AppendLine($"Package     : {report.Manifest.PackageName}");
        sb.AppendLine($"Version     : {report.Manifest.VersionName} ({report.Manifest.VersionCode})");
        sb.AppendLine($"Size        : {Format.Size(report.FileSize)} ({report.FileSize:N0} bytes)");
        sb.AppendLine($"SDK         : min {report.Manifest.MinSdk?.ToString() ?? "?"}, target {report.Manifest.TargetSdk?.ToString() ?? "?"}, compile {report.Manifest.CompileSdkVersion ?? "?"}");
        sb.AppendLine($"ABIs        : {report.Contents.AbiSummary}");
        sb.AppendLine($"Signature   : {report.Signature.Status} [{report.Signature.SchemeSummary}]");
        sb.AppendLine($"Signer      : {report.Signature.Certificates.FirstOrDefault()?.Subject ?? "none"}");
        sb.AppendLine($"SHA-256     : {report.Sha256}");
        sb.AppendLine($"Components  : {report.Manifest.Components.Count}, permissions: {report.Manifest.Permissions.Count}");
        sb.AppendLine($"Entries     : {report.Contents.EntryCount:N0}");

        CopyToClipboard(sb.ToString());
    }

    private void CopySha256_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.Report is { } report)
        {
            CopyToClipboard(report.Sha256);
        }
    }

    private void CopyCertificate_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string fingerprint } && !string.IsNullOrWhiteSpace(fingerprint))
        {
            CopyToClipboard(fingerprint);
        }
    }

    private void CopyManifest_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(_viewModel.ManifestXml))
        {
            CopyToClipboard(_viewModel.ManifestXml);
        }
    }

    private void CopyToClipboard(string text)
    {
        try
        {
            Clipboard.SetText(text);
            _viewModel.SetStatusMessage(S.L("S.Status.Clipboard"));
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            MessageBox.Show(this, S.L("S.Dialog.ClipboardBusy"), AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void Register_Click(object sender, RoutedEventArgs e)
    {
        (bool ok, string message) = FileAssociation.Register();
        MessageBox.Show(
            this,
            message,
            ok ? S.L("S.Dialog.RegisterTitle") : S.L("S.Dialog.RegisterFailed"),
            MessageBoxButton.OK,
            ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private void More_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { ContextMenu: { } menu } button)
        {
            menu.PlacementTarget = button;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        }
    }

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string tag })
        {
            return;
        }

        _settings.Theme = tag;
        _settings.Save();
        ThemeManager.SetMode(ThemeModeText.Parse(tag));
        UpdateMenuChecks();
    }

    private void Language_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string tag })
        {
            return;
        }

        _settings.Language = tag;
        _settings.Save();
        S.Apply(tag);
        (Application.Current as App)?.RestartWindow(_currentPath);
    }

    private void DismissError_Click(object sender, RoutedEventArgs e) => _viewModel.ClearError();

    private void Window_DragEnter(object sender, DragEventArgs e) => UpdateDragState(e);

    private void Window_DragOver(object sender, DragEventArgs e) => UpdateDragState(e);

    private void UpdateDragState(DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            DropOverlay.Visibility = Visibility.Visible;
        }
        else
        {
            e.Effects = DragDropEffects.None;
            DropOverlay.Visibility = Visibility.Collapsed;
        }

        e.Handled = true;
    }

    private void Window_DragLeave(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;
    }

    private async void Window_Drop(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;

        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            return;
        }

        string[]? files = e.Data.GetData(DataFormats.FileDrop) as string[];
        if (files is null || files.Length == 0)
        {
            return;
        }

        string file = files.FirstOrDefault(f => f.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) ?? files[0];
        await LoadFileAsync(file);
    }

    private async void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.O && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            Open_Click(sender, new RoutedEventArgs());
            return;
        }

        if (e.Key == Key.E && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            Export_Click(sender, new RoutedEventArgs());
            return;
        }

        if (e.Key == Key.F5 && _viewModel.HasReport && !string.IsNullOrEmpty(_currentPath))
        {
            e.Handled = true;
            await LoadFileAsync(_currentPath);
            return;
        }

        if (e.Key == Key.Escape && _viewModel.HasError)
        {
            e.Handled = true;
            _viewModel.ClearError();
        }
    }
}
