using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

public partial class Reader
{
    sealed class Entry(string path, bool directory, string hint = null) : System.ComponentModel.INotifyPropertyChanged
    {
        public string FullName => path;
        public string Name => hint ?? Path.GetFileName(path);
        public bool IsFolder => directory;
        public bool IsHint => hint != null;
        public string Icon => IsFolder
            ? "M1,2 H6 L8,4 H15 V13 H1 Z M1,6 H15"
            : "M3,1 H10 L14,5 V15 H3 Z M10,1 V5 H14 M6,8 H11 M6,11 H10";

        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
        void Changed([System.Runtime.CompilerServices.CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new(name));

        public bool Current { get; set { field = value; Changed(); } }
        public bool Expanded { get; set { field = value; Changed(); } }
        public Entry[] Children { get; private set { field = value; Changed(); } }
        Task loading;

        public Task Expand()
        {
            Expanded = true;
            return loading ??= Load();
        }

        async Task Load()
        {
            Children = [new Entry(path, false, "正在读取…")];
            try
            {
                var items = await ReadEntries(new DirectoryInfo(path));
                Children = items.Length == 0 ? [new Entry(path, false, "空文件夹")] : items;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Children = [new Entry(path, false, "无法读取，按 F5 重试")];
            }
        }
    }

    Entry active;
    string folder, currentFile;
    static bool SamePath(string a, string b) => StringComparer.OrdinalIgnoreCase.Equals(a, b);
    static bool IsMarkdown(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".md" or ".markdown" or ".mkd" or ".mdown";

    async void PickFolder(object sender, RoutedEventArgs e)
    {
        var picker = new OpenFolderDialog { Title = "打开 Markdown 文件夹" };
        if (folder != null) picker.InitialDirectory = folder;
        if (picker.ShowDialog(this) == true) await Browse(picker.FolderName);
    }

    void ShowFiles()
    {
        Side.Visibility = Visibility.Collapsed;
        Browser.Visibility = Visibility.Visible;
    }

    void ToggleFiles(object sender, RoutedEventArgs e)
    {
        if (folder == null) return;
        if (Browser.IsVisible) Browser.Visibility = Visibility.Collapsed;
        else ShowFiles();
    }

    async void GoUp(object sender, RoutedEventArgs e)
    {
        if (Directory.GetParent(folder) is DirectoryInfo parent) await Browse(parent.FullName);
    }

    async void RefreshFolder(object sender, RoutedEventArgs e) => await Browse(folder);

    async Task Activate(Entry entry)
    {
        if (entry.IsHint) return;
        if (!entry.IsFolder) await Open(entry.FullName, fromList: true);
        else if (entry.Expanded) entry.Expanded = false;
        else
        {
            await entry.Expand();
            if (active == null) SelectCurrent();
        }
    }

    async void ChooseEntry(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: Entry entry }) await Activate(entry);
    }

    async void TreeKey(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (Files.SelectedItem is not Entry entry || entry.IsHint) return;
        if (e.Key is System.Windows.Input.Key.Enter or System.Windows.Input.Key.Space ||
            (entry.IsFolder && ((e.Key == System.Windows.Input.Key.Right && !entry.Expanded) ||
                                (e.Key == System.Windows.Input.Key.Left && entry.Expanded))))
        {
            e.Handled = true;
            await Activate(entry);
        }
    }

    void SelectCurrent()
    {
        if (active != null) active.Current = false;
        active = null;
        if (!InTree(currentFile) || Files.ItemsSource is not Entry[] items) return;
        foreach (var part in Path.GetRelativePath(folder, currentFile).Split(Path.DirectorySeparatorChar))
        {
            var node = Array.Find(items, item => SamePath(item.Name, part));
            if (node == null) return;
            if (!node.IsFolder)
            {
                active = node;
                node.Current = true;
                return;
            }
            if (node.Children == null) return;
            items = node.Children;
        }
    }

    static void Remember(Entry[] items, System.Collections.Generic.HashSet<string> paths)
    {
        foreach (var node in items)
        {
            if (!node.Expanded) continue;
            paths.Add(node.FullName);
            if (node.Children != null) Remember(node.Children, paths);
        }
    }

    static async Task Restore(Entry[] items, System.Collections.Generic.HashSet<string> paths)
    {
        foreach (var node in items)
        {
            if (!node.IsFolder || !paths.Contains(node.FullName)) continue;
            await node.Expand();
            await Restore(node.Children, paths);
        }
    }

    async Task<Entry[]> LoadTree(DirectoryInfo dir, string reveal = null)
    {
        var paths = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (SamePath(folder, dir.FullName) && Files.ItemsSource is Entry[] previous)
            Remember(previous, paths);
        if (reveal != null)
        {
            for (var parent = Directory.GetParent(reveal); parent != null && !SamePath(parent.FullName, dir.FullName); parent = parent.Parent)
                paths.Add(parent.FullName);
        }
        var entries = await ReadEntries(dir);
        if (paths.Count > 0) await Restore(entries, paths);
        return entries;
    }

    bool InTree(string file) => folder != null && file != null &&
        file.StartsWith(folder.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);

    static Task<Entry[]> ReadEntries(DirectoryInfo dir) => Task.Run(() => dir.EnumerateFileSystemInfos()
                .Where(info => info is DirectoryInfo || IsMarkdown(info.Name))
                .Select(info => new Entry(info.FullName, info is DirectoryInfo))
                .OrderByDescending(item => item.IsFolder)
                .ThenBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToArray());

    void BindFolder(DirectoryInfo dir, Entry[] entries)
    {
        folder = dir.FullName;
        FolderName.Text = dir.Name;
        FolderName.ToolTip = folder;
        UpButton.IsEnabled = dir.Parent != null;
        Files.ItemsSource = entries;
        FilesButton.Visibility = Reading.Visibility = Visibility.Visible;
        Home.Visibility = Visibility.Collapsed;
        ShowFiles();
    }

    async Task ShowSiblings(string file, int id)
    {
        var dir = new DirectoryInfo(InTree(file) ? folder : Path.GetDirectoryName(file));
        if (!SamePath(folder, dir.FullName))
        {
            Browser.Visibility = FilesButton.Visibility = Visibility.Collapsed;
            Files.ItemsSource = null;
            folder = null;
        }
        Entry[] entries;
        try { entries = await LoadTree(dir, file); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A readable file can have a parent without directory listing permission.
            dir = new DirectoryInfo(Path.GetDirectoryName(file));
            entries = new[] { new Entry(file, false) };
        }
        if (id != request) return;
        BindFolder(dir, entries);
        SelectCurrent();
        if (active != null) RevealFile(file);
    }

    // Realize only the containers on the path to a directly opened document.
    void RevealFile(string file)
    {
        ItemsControl host = Files;
        foreach (var part in Path.GetRelativePath(folder, file).Split(Path.DirectorySeparatorChar))
        {
            if (host.ItemsSource is not Entry[] items) return;
            int index = Array.FindIndex(items, item => SamePath(item.Name, part));
            if (index < 0) return;
            host.UpdateLayout();
            if (host.ItemContainerGenerator.ContainerFromIndex(index) == null)
            {
                var panel = FindPanel(host);
                panel?.BringIndexIntoViewPublic(index);
                host.UpdateLayout();
            }
            if (host.ItemContainerGenerator.ContainerFromIndex(index) is not TreeViewItem row) return;
            host = row;
        }
        host.BringIntoView();
    }

    static VirtualizingPanel FindPanel(DependencyObject parent)
    {
        if (parent is VirtualizingPanel panel) return panel;
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is not TreeViewItem && FindPanel(child) is { } found) return found;
        }
        return null;
    }

    async Task Browse(string path)
    {
        int id = ++request;
        Status.Text = "正在读取文件夹…";
        Status.Visibility = Visibility.Visible;
        try
        {
            var dir = new DirectoryInfo(path);
            bool refresh = SamePath(folder, dir.FullName) && InTree(currentFile) && File.Exists(currentFile);
            var entries = await LoadTree(dir);
            if (id != request) return;
            var first = Array.Find(entries, item => !item.IsFolder && SamePath(item.FullName, currentFile))
                ?? Array.Find(entries, item => SamePath(item.Name, "README.md") && !item.IsFolder)
                ?? Array.Find(entries, item => !item.IsFolder);
            BindFolder(dir, entries);
            if (refresh)
            {
                await Open(currentFile, fromList: true);
                return;
            }
            if (first != null)
            {
                await Open(first.FullName, fromList: true);
                return;
            }
            currentFile = null;
            active = null;
            StopScrolling();
            PageView.Document = null;
            Contents.Children.Clear();
            headings.Clear();
            anchors.Clear();
            Filename.Text = dir.Name;
            Filename.ToolTip = folder;
            Title = dir.Name + " · QuickReader";
            EmptyFolder.Visibility = Visibility.Visible;
            Resize(size);
        }
        catch (Exception ex)
        {
            if (id != request) return;
            SelectCurrent();
            MessageBox.Show(this, ex.Message, "无法打开文件夹");
        }
        finally { if (id == request) Status.Visibility = Visibility.Collapsed; }
    }
}
