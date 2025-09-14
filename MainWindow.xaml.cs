using System.Windows;
using System.Windows.Input;
using LiteMD.ViewModels;
using LiteMD.Services;
using Microsoft.Web.WebView2.Wpf;

namespace LiteMD
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private MainWindowViewModel _viewModel = null!;

        public MainWindow()
        {
            InitializeComponent();
            InitializeViewModel();
            InitializeKeyboardShortcuts();
        }

        private void InitializeViewModel()
        {
            var markdownService = new MarkdownService();
            var fileService = new FileService();
            _viewModel = new MainWindowViewModel(markdownService, fileService);
            DataContext = _viewModel;

            // Set up WebView2 reference in ViewModel
            Loaded += async (s, e) =>
            {
                var webViewBorder = FindName("WebViewBorder") as System.Windows.Controls.Border;
                if (webViewBorder != null)
                {
                    var webView = new WebView2();
                    webViewBorder.Child = webView;
                    _viewModel.WebView = webView;
                    await _viewModel.InitializeWebViewAsync();
                }
            };
        }

        private void InitializeKeyboardShortcuts()
        {
            // Keyboard shortcuts
            var openCommand = new RoutedCommand();
            var printCommand = new RoutedCommand();
            var searchCommand = new RoutedCommand();
            var zoomInCommand = new RoutedCommand();
            var zoomOutCommand = new RoutedCommand();
            var zoomResetCommand = new RoutedCommand();

            InputBindings.Add(new KeyBinding(openCommand, Key.O, ModifierKeys.Control));
            InputBindings.Add(new KeyBinding(printCommand, Key.P, ModifierKeys.Control));
            InputBindings.Add(new KeyBinding(searchCommand, Key.F, ModifierKeys.Control));
            InputBindings.Add(new KeyBinding(zoomInCommand, Key.OemPlus, ModifierKeys.Control));
            InputBindings.Add(new KeyBinding(zoomOutCommand, Key.OemMinus, ModifierKeys.Control));
            InputBindings.Add(new KeyBinding(zoomResetCommand, Key.D0, ModifierKeys.Control));

            CommandBindings.Add(new CommandBinding(openCommand, (s, e) => _viewModel.OpenFileCommand.Execute(null)));
            CommandBindings.Add(new CommandBinding(printCommand, (s, e) => _viewModel.PrintCommand.Execute(null)));
            CommandBindings.Add(new CommandBinding(searchCommand, (s, e) => _viewModel.SearchCommand.Execute(null)));
            CommandBindings.Add(new CommandBinding(zoomInCommand, (s, e) => _viewModel.ZoomInCommand.Execute(null)));
            CommandBindings.Add(new CommandBinding(zoomOutCommand, (s, e) => _viewModel.ZoomOutCommand.Execute(null)));
            CommandBindings.Add(new CommandBinding(zoomResetCommand, (s, e) => _viewModel.ZoomResetCommand.Execute(null)));
        }

        // Drag & Drop event handlers
        private async void Window_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                await _viewModel.HandleDropAsync(files);
            }
        }

        private void Window_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                e.Effects = _viewModel.CanHandleDrop(files)
                    ? DragDropEffects.Copy
                    : DragDropEffects.None;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }
    }
}