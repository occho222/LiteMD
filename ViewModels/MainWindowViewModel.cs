using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows;
using Microsoft.Win32;
using System.IO;
using LiteMD.Models;
using LiteMD.Services;
using LiteMD.Commands;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;
using System.Diagnostics;
using System.Text.Json;

namespace LiteMD.ViewModels
{
    public class MainWindowViewModel : ViewModelBase
    {
        private readonly IMarkdownService _markdownService;
        private readonly IFileService _fileService;

        private string _currentFilePath = string.Empty;
        private string _statusText = "ファイルをドラッグ&ドロップして開くか、メニューからファイルを選択してください";
        private string _windowTitle = "LiteMD v1.0.0 - Lightweight Markdown Viewer";
        private string _searchText = string.Empty;
        private Visibility _searchPanelVisibility = Visibility.Collapsed;
        private Visibility _placeholderVisibility = Visibility.Visible;
        private string _memoText = "読みながら気になったことをメモできます...";
        private TocItem? _selectedTocItem;
        private int _selectedFontSizeIndex = 2;

        public ApplicationSettings Settings { get; }
        public ObservableCollection<TocItem> TocItems { get; }
        public ObservableCollection<string> FontSizes { get; }

        // Commands
        public ICommand OpenFileCommand { get; }
        public ICommand ToggleThemeCommand { get; }
        public ICommand PrintCommand { get; }
        public ICommand ExportPdfCommand { get; }
        public ICommand SearchCommand { get; }
        public ICommand CloseSearchCommand { get; }
        public ICommand FindNextCommand { get; }
        public ICommand FindPreviousCommand { get; }
        public ICommand ToggleTocCommand { get; }
        public ICommand ClearMemoCommand { get; }
        public ICommand ZoomInCommand { get; }
        public ICommand ZoomOutCommand { get; }
        public ICommand ZoomResetCommand { get; }
        public ICommand ExitCommand { get; }
        public ICommand TocItemSelectedCommand { get; }
        public ICommand FontSizeChangedCommand { get; }

        public MainWindowViewModel(IMarkdownService markdownService, IFileService fileService)
        {
            _markdownService = markdownService ?? throw new ArgumentNullException(nameof(markdownService));
            _fileService = fileService ?? throw new ArgumentNullException(nameof(fileService));

            Settings = new ApplicationSettings();
            TocItems = new ObservableCollection<TocItem>();
            FontSizes = new ObservableCollection<string> { "10", "12", "14", "16", "18", "20", "24" };

            // Initialize commands
            OpenFileCommand = new RelayCommand(OpenFile);
            ToggleThemeCommand = new RelayCommand(ToggleTheme);
            PrintCommand = new RelayCommand(Print, () => !string.IsNullOrEmpty(CurrentFilePath));
            ExportPdfCommand = new RelayCommand(ExportPdf, () => !string.IsNullOrEmpty(CurrentFilePath));
            SearchCommand = new RelayCommand(ToggleSearch);
            CloseSearchCommand = new RelayCommand(CloseSearch);
            FindNextCommand = new RelayCommand(FindNext, () => !string.IsNullOrWhiteSpace(SearchText));
            FindPreviousCommand = new RelayCommand(FindPrevious, () => !string.IsNullOrWhiteSpace(SearchText));
            ToggleTocCommand = new RelayCommand(ToggleToc);
            ClearMemoCommand = new RelayCommand(() => MemoText = string.Empty);
            ZoomInCommand = new RelayCommand(ZoomIn, () => Settings.ZoomLevel < 3.0);
            ZoomOutCommand = new RelayCommand(ZoomOut, () => Settings.ZoomLevel > 0.3);
            ZoomResetCommand = new RelayCommand(ZoomReset);
            ExitCommand = new RelayCommand(Exit);
            TocItemSelectedCommand = new RelayCommand(item => NavigateToTocItem(item as TocItem));
            FontSizeChangedCommand = new RelayCommand(FontSizeChanged);

            _ = LoadSettingsAsync();
        }

        #region Properties

        public string CurrentFilePath
        {
            get => _currentFilePath;
            set => SetProperty(ref _currentFilePath, value);
        }

        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        public string WindowTitle
        {
            get => _windowTitle;
            set => SetProperty(ref _windowTitle, value);
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    _ = PerformSearchAsync();
                }
            }
        }

        public Visibility SearchPanelVisibility
        {
            get => _searchPanelVisibility;
            set => SetProperty(ref _searchPanelVisibility, value);
        }

        public Visibility PlaceholderVisibility
        {
            get => _placeholderVisibility;
            set => SetProperty(ref _placeholderVisibility, value);
        }

        public string MemoText
        {
            get => _memoText;
            set => SetProperty(ref _memoText, value);
        }

        public TocItem? SelectedTocItem
        {
            get => _selectedTocItem;
            set => SetProperty(ref _selectedTocItem, value);
        }

        public int SelectedFontSizeIndex
        {
            get => _selectedFontSizeIndex;
            set => SetProperty(ref _selectedFontSizeIndex, value);
        }

        #endregion

        #region Commands Implementation

        private void OpenFile()
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Markdown files (*.md)|*.md|Text files (*.txt)|*.txt|All files (*.*)|*.*",
                Title = "Markdownファイルを選択"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                _ = LoadMarkdownFileAsync(openFileDialog.FileName);
            }
        }

        private void ToggleTheme()
        {
            Settings.IsDarkTheme = !Settings.IsDarkTheme;
            if (!string.IsNullOrEmpty(CurrentFilePath))
            {
                _ = RefreshContentAsync();
            }
            _ = SaveSettingsAsync();
        }

        private void Print()
        {
            if (WebView?.CoreWebView2 != null)
            {
                try
                {
                    WebView.CoreWebView2.ShowPrintUI();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"印刷に失敗しました: {ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void ExportPdf()
        {
            if (WebView?.CoreWebView2 == null || string.IsNullOrEmpty(CurrentFilePath))
            {
                MessageBox.Show("先にMarkdownファイルを読み込んでください。", "エラー", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var saveFileDialog = new SaveFileDialog
            {
                Filter = "PDF files (*.pdf)|*.pdf",
                Title = "PDF として保存",
                FileName = System.IO.Path.GetFileNameWithoutExtension(CurrentFilePath) + ".pdf"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    await WebView.CoreWebView2.PrintToPdfAsync(saveFileDialog.FileName);
                    MessageBox.Show("PDFの出力が完了しました。", "完了", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"PDF出力に失敗しました: {ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ToggleSearch()
        {
            SearchPanelVisibility = SearchPanelVisibility == Visibility.Visible
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        private void CloseSearch()
        {
            SearchPanelVisibility = Visibility.Collapsed;
            _ = ClearSearchAsync();
        }

        private async void FindNext()
        {
            if (WebView?.CoreWebView2 != null && !string.IsNullOrWhiteSpace(SearchText))
            {
                try
                {
                    await WebView.CoreWebView2.ExecuteScriptAsync(@"
                        const highlights = document.querySelectorAll('.highlight');
                        if (highlights.length > 0) {
                            if (window.currentSearchIndex >= highlights.length) {
                                window.currentSearchIndex = 0;
                            }
                            highlights[window.currentSearchIndex].scrollIntoView({ behavior: 'smooth', block: 'center' });
                            window.currentSearchIndex++;
                        }
                    ");
                }
                catch { }
            }
        }

        private async void FindPrevious()
        {
            if (WebView?.CoreWebView2 != null && !string.IsNullOrWhiteSpace(SearchText))
            {
                try
                {
                    await WebView.CoreWebView2.ExecuteScriptAsync(@"
                        const highlights = document.querySelectorAll('.highlight');
                        if (highlights.length > 0) {
                            window.currentSearchIndex -= 2;
                            if (window.currentSearchIndex < 0) {
                                window.currentSearchIndex = highlights.length - 1;
                            }
                            highlights[window.currentSearchIndex].scrollIntoView({ behavior: 'smooth', block: 'center' });
                            window.currentSearchIndex++;
                        }
                    ");
                }
                catch { }
            }
        }

        private void ToggleToc()
        {
            Settings.IsTocVisible = !Settings.IsTocVisible;
        }

        private void ZoomIn()
        {
            if (Settings.ZoomLevel < 3.0)
            {
                Settings.ZoomLevel += 0.1;
                ApplyZoom();
            }
        }

        private void ZoomOut()
        {
            if (Settings.ZoomLevel > 0.3)
            {
                Settings.ZoomLevel -= 0.1;
                ApplyZoom();
            }
        }

        private void ZoomReset()
        {
            Settings.ZoomLevel = 1.0;
            ApplyZoom();
        }

        private void Exit()
        {
            _ = SaveSettingsAsync();
            Application.Current.Shutdown();
        }

        private async void NavigateToTocItem(TocItem? item)
        {
            if (item != null && WebView?.CoreWebView2 != null)
            {
                try
                {
                    await WebView.CoreWebView2.ExecuteScriptAsync($@"
                        const element = document.querySelector('h{item.Level}');
                        if (element && element.textContent.includes('{item.Title.Replace("'", "\\'")}')) {{
                            element.scrollIntoView({{ behavior: 'smooth', block: 'start' }});
                        }}
                    ");
                }
                catch { }
            }
        }

        private void FontSizeChanged()
        {
            if (SelectedFontSizeIndex >= 0 && SelectedFontSizeIndex < FontSizes.Count)
            {
                if (int.TryParse(FontSizes[SelectedFontSizeIndex], out int size))
                {
                    Settings.FontSize = size;
                    if (!string.IsNullOrEmpty(CurrentFilePath))
                    {
                        _ = RefreshContentAsync();
                    }
                    _ = SaveSettingsAsync();
                }
            }
        }

        #endregion

        #region WebView2 Integration

        public WebView2? WebView { get; set; }

        public async Task InitializeWebViewAsync()
        {
            if (WebView != null)
            {
                await WebView.EnsureCoreWebView2Async();

                WebView.CoreWebView2.NavigationStarting += (s, e) =>
                {
                    if (e.Uri.StartsWith("http://") || e.Uri.StartsWith("https://"))
                    {
                        e.Cancel = true;
                        Process.Start(new ProcessStartInfo(e.Uri) { UseShellExecute = true });
                    }
                };

                WebView.CoreWebView2.DOMContentLoaded += (s, e) => ApplyZoom();
            }
        }

        private void ApplyZoom()
        {
            if (WebView != null)
            {
                WebView.ZoomFactor = Settings.ZoomLevel;
            }
        }

        #endregion

        #region File Operations

        public async Task LoadMarkdownFileAsync(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    MessageBox.Show("ファイルが見つかりません。", "エラー", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var content = await _fileService.ReadTextFileAsync(filePath);
                if (string.IsNullOrEmpty(content))
                {
                    MessageBox.Show("ファイルの読み込みに失敗しました。", "エラー", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var fileName = System.IO.Path.GetFileName(filePath);
                var htmlContent = _markdownService.ConvertToHtml(content, fileName, Settings.IsDarkTheme, Settings.FontSize);

                if (WebView?.CoreWebView2 != null)
                {
                    WebView.CoreWebView2.NavigateToString(htmlContent);
                    PlaceholderVisibility = Visibility.Collapsed;
                }

                CurrentFilePath = filePath;
                WindowTitle = $"LiteMD v1.0.0 - {fileName}";
                StatusText = $"読み込み完了: {fileName}";

                AddToRecentFiles(filePath);
                var tocItems = _markdownService.GenerateTableOfContents(content);
                UpdateTocItems(tocItems);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"ファイルの読み込みに失敗しました: {ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task RefreshContentAsync()
        {
            if (!string.IsNullOrEmpty(CurrentFilePath))
            {
                await LoadMarkdownFileAsync(CurrentFilePath);
            }
        }

        private void AddToRecentFiles(string filePath)
        {
            Settings.RecentFiles.Remove(filePath);
            Settings.RecentFiles.Insert(0, filePath);
            if (Settings.RecentFiles.Count > 10)
            {
                Settings.RecentFiles.RemoveAt(10);
            }
        }

        private void UpdateTocItems(List<TocItem> items)
        {
            TocItems.Clear();
            foreach (var item in items)
            {
                TocItems.Add(item);
            }
        }

        #endregion

        #region Search Operations

        private async Task PerformSearchAsync()
        {
            if (WebView?.CoreWebView2 == null || string.IsNullOrWhiteSpace(SearchText))
            {
                await ClearSearchAsync();
                return;
            }

            try
            {
                await WebView.CoreWebView2.ExecuteScriptAsync($@"
                    clearHighlight();
                    highlightSearch('{SearchText.Replace("'", "\\'")}');
                    window.searchTerm = '{SearchText.Replace("'", "\\'")}';
                    window.currentSearchIndex = 0;
                ");
            }
            catch { }
        }

        private async Task ClearSearchAsync()
        {
            if (WebView?.CoreWebView2 != null)
            {
                try
                {
                    await WebView.CoreWebView2.ExecuteScriptAsync("clearHighlight();");
                }
                catch { }
            }
        }

        #endregion

        #region Drag & Drop

        public async Task HandleDropAsync(string[] files)
        {
            if (files.Length > 0 && _fileService.IsValidMarkdownFile(files[0]))
            {
                await LoadMarkdownFileAsync(files[0]);
            }
        }

        public bool CanHandleDrop(string[] files)
        {
            return files.Length > 0 && _fileService.IsValidMarkdownFile(files[0]);
        }

        #endregion

        #region Settings

        private async Task LoadSettingsAsync()
        {
            try
            {
                var settingsPath = _fileService.GetSettingsPath();
                var settings = await _fileService.LoadSettingsAsync<Dictionary<string, object>>(settingsPath);

                if (settings != null)
                {
                    if (settings.TryGetValue("isDarkTheme", out var theme) && bool.TryParse(theme.ToString(), out var darkTheme))
                    {
                        Settings.IsDarkTheme = darkTheme;
                    }

                    if (settings.TryGetValue("fontSize", out var fontSize) && int.TryParse(fontSize.ToString(), out var size))
                    {
                        Settings.FontSize = size;
                        var index = Array.IndexOf(new[] { 10, 12, 14, 16, 18, 20, 24 }, size);
                        if (index >= 0) SelectedFontSizeIndex = index;
                    }

                    if (settings.TryGetValue("recentFiles", out var files))
                    {
                        var fileArray = JsonSerializer.Deserialize<string[]>(files.ToString()!);
                        if (fileArray != null)
                        {
                            Settings.RecentFiles.Clear();
                            foreach (var file in fileArray.Where(File.Exists))
                            {
                                Settings.RecentFiles.Add(file);
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private async Task SaveSettingsAsync()
        {
            try
            {
                var settingsPath = _fileService.GetSettingsPath();
                var settings = new Dictionary<string, object>
                {
                    ["isDarkTheme"] = Settings.IsDarkTheme,
                    ["fontSize"] = Settings.FontSize,
                    ["recentFiles"] = Settings.RecentFiles.Take(10).ToArray()
                };
                await _fileService.SaveSettingsAsync(settingsPath, settings);
            }
            catch { }
        }

        #endregion
    }
}