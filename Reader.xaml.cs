using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Threading.Tasks;
using Markdig;
using Microsoft.Win32;

public partial class Reader : Window
{
    [STAThread]
    static void Main(string[] args)
    {
        var app = new Application();
        var reader = new Reader();
        if (args.Length > 0) reader.Loaded += async (_, _) => await reader.Open(args[0]);
        app.Run(reader);
    }

    bool dark;
    int size = 17, request;
    public Reader()
    {
        InitializeComponent();
        Palette();
        PreviewMouseDown += (_, _) => StopScrolling();
        Closed += (_, _) => StopScrolling();
        PageView.SizeChanged += (_, _) => Margins();
        PreviewDragOver += (_, e) =>
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        };
        PreviewDrop += async (_, e) =>
        {
            e.Handled = true;
            if (e.Data.GetData(DataFormats.FileDrop) is string[] paths && paths.Length > 0) await Open(paths[0]);
        };
        PreviewKeyDown += (_, e) =>
        {
            StopScrolling();
            if (e.Key == Key.O && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                e.Handled = true;
                PickFolder(null, null);
                return;
            }
            if (e.Key == Key.F5 && folder != null)
            {
                e.Handled = true;
                RefreshFolder(null, null);
                return;
            }
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            switch (e.Key)
            {
                case Key.O: Pick(null, null); break;
                case Key.B: ToggleFiles(null, null); break;
                case Key.T: Outline(null, null); break;
                case Key.F: if (PageView.Document != null) PageView.Find(); break;
                case Key.OemPlus: case Key.Add: Larger(null, null); break;
                case Key.OemMinus: case Key.Subtract: Smaller(null, null); break;
                case Key.D0: Reset(null, null); break;
                default: return;
            }
            e.Handled = true;
        };
    }
    void Palette()
    {
        void Set(string key, string day, string night) =>
            Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? night : day));
        Set("Paper", "#FEFEFC", "#1C2025");
        Set("Ink", "#243237", "#E1E7EC");
        Set("Muted", "#607276", "#A6B6BE");
        Set("Line", "#DEE6E4", "#39444D");
        Set("Wash", "#EFF5F3", "#262E36");
        Set("Accent", "#117367", "#71D7C3");
        Theme.Content = dark ? "\uE706" : "\uE708";
    }
    void Toggle(object s, RoutedEventArgs e) { dark = !dark; Palette(); }
    void Outline(object s, RoutedEventArgs e)
    {
        if (PageView.Document == null) return;
        if (Side.IsVisible && folder != null) { ShowFiles(); return; }
        Browser.Visibility = Visibility.Collapsed;
        BuildOutline();
        Side.Visibility = Side.IsVisible ? Visibility.Collapsed : Visibility.Visible;
    }
    void Smaller(object s, RoutedEventArgs e) => Resize(size - 1);
    void Larger(object s, RoutedEventArgs e) => Resize(size + 1);
    void Reset(object s, RoutedEventArgs e) => Resize(17);
    void Resize(int value)
    {
        size = Math.Clamp(value, 12, 30);
        SizeLabel.Content = size.ToString();
        if (PageView.Document == null) return;
        PageView.Document.FontSize = size;
        PageView.Document.LineHeight = size * 1.55;
        foreach (var (heading, scale) in headings) heading.FontSize = size * scale;
    }
    void Margins()
    {
        if (PageView.Document is FlowDocument doc)
            doc.PagePadding = new Thickness(Math.Max(26, (PageView.ActualWidth - 754) / 2), 24,
                Math.Max(26, (PageView.ActualWidth - 754) / 2), 70);
    }
    async void Pick(object s, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Markdown 和文本|*.md;*.markdown;*.mdown;*.mkd;*.txt|所有文件|*.*" };
        if (dialog.ShowDialog(this) == true) await Open(dialog.FileName);
    }
    static readonly Lazy<MarkdownPipeline> Pipeline = new(() => new MarkdownPipelineBuilder()
        .UsePipeTables().UseTaskLists().UseEmphasisExtras().UseAutoLinks().UseAutoIdentifiers().Build());
    async Task Open(string file, bool fromList = false)
    {
        if (Directory.Exists(file)) { await Browse(file); return; }
        int id = ++request;
        Status.Text = "正在打开…";
        Status.Visibility = Visibility.Visible;
        try
        {
            file = Path.GetFullPath(file);
            var parsed = await Task.Run(() =>
            {
                var source = File.ReadAllText(file);
                return Markdown.Parse(source, Pipeline.Value);
            });
            if (id != request) return;
            var doc = new FlowDocument
            {
                FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI"),
                FontSize = size,
                TextAlignment = TextAlignment.Left
            };
            doc.SetResourceReference(FlowDocument.ForegroundProperty, "Ink");
            headings.Clear();
            anchors.Clear();
            Contents.Children.Clear();
            foreach (var block in parsed) doc.Blocks.Add(Render(block, file));
            bool loadSiblings = !fromList && IsMarkdown(file);
            if (loadSiblings) Side.Visibility = Visibility.Collapsed;
            else if (Side.Visibility == Visibility.Visible) BuildOutline();
            bool switching = !SamePath(currentFile, file);
            StopScrolling();
            currentFile = file;
            if (!loadSiblings) SelectCurrent();
            EmptyFolder.Visibility = Visibility.Collapsed;
            Filename.Text = Path.GetFileName(file);
            Filename.ToolTip = file;
            Title = Filename.Text + " · QuickReader";
            Home.Visibility = Visibility.Collapsed;
            Reading.Visibility = Visibility.Visible;
            PageView.Document = doc;
            Resize(size);
            Margins();
            PageView.Focus();
            if (switching) ResetDocumentScroll();
            if (loadSiblings)
            {
                Status.Visibility = Visibility.Collapsed;
                await ShowSiblings(file, id);
            }
        }
        catch (Exception ex)
        {
            if (id == request) { SelectCurrent(); MessageBox.Show(this, ex.Message, "无法打开文件"); }
        }
        finally { if (id == request) Status.Visibility = Visibility.Collapsed; }
    }
    async void Navigate(string url, string file)
    {
        try
        {
            if (url.StartsWith('#'))
            {
                if (anchors.TryGetValue(Uri.UnescapeDataString(url.Substring(1)), out var target)) target.BringIntoView();
            }
            else if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
                Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            else if (Local(url, file) is string path && Path.GetExtension(path).ToLowerInvariant() is ".md" or ".markdown" or ".txt")
                await Open(path);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "无法打开链接"); }
    }
    static string Local(string url, string file)
    {
        var relative = Uri.UnescapeDataString(url);
        if (Path.IsPathRooted(relative) || relative.Contains(':')) return null;
        return Path.GetFullPath(relative, Path.GetDirectoryName(file));
    }
}
