using Microsoft.Win32;
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

public partial class Reader
{
    [DllImport("shell32.dll")]
    static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);

    static readonly string[] Targets = [
        @"Directory", @"Directory\Background", @"SystemFileAssociations\.md",
        @"SystemFileAssociations\.markdown", @"SystemFileAssociations\.mkd",
        @"SystemFileAssociations\.mdown"
    ];

    static string Verb(string target) => $@"Software\Classes\{target}\shell\QuickReader";
    static string Command(string target) =>
        $"\"{Environment.ProcessPath}\" \"{(target == Targets[1] ? @"%V\." : "%1")}\"";

    static bool Registered(string target)
    {
        using var key = Registry.CurrentUser.OpenSubKey(Verb(target) + @"\command");
        return SamePath(key?.GetValue("") as string, Command(target));
    }

    void More(object sender, RoutedEventArgs e)
    {
        try
        {
            bool remove = Array.TrueForAll(Targets, Registered);
            var menu = new ContextMenu { PlacementTarget = (Button)sender, Placement = PlacementMode.Bottom };
            menu.Items.Add(WheelMenu());
            var explorer = new MenuItem { Header = remove ? "移除资源管理器右键菜单" : "添加资源管理器右键菜单" };
            explorer.Click += (_, _) => ConfigureExplorer(remove);
            menu.Items.Add(explorer);
            var about = new MenuItem { Header = "关于 QuickReader 与第三方许可" };
            about.Click += (_, _) => ShowLicenses();
            menu.Items.Add(about);
            menu.IsOpen = true;
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "无法读取右键菜单设置"); }
    }

    void ConfigureExplorer(bool remove)
    {
        try
        {
            foreach (var target in Targets)
            {
                if (remove)
                {
                    if (Registered(target)) Registry.CurrentUser.DeleteSubKeyTree(Verb(target), false);
                    continue;
                }
                using var verb = Registry.CurrentUser.CreateSubKey(Verb(target));
                verb.SetValue("", "通过 QuickReader 打开");
                verb.SetValue("Icon", $"\"{Environment.ProcessPath}\",0");
                using var command = verb.CreateSubKey("command");
                command.SetValue("", Command(target));
            }
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
            MessageBox.Show(this, remove ? "已移除右键菜单。" : "已添加“通过 QuickReader 打开”。\n移动程序后，请在新位置重新添加菜单。", "QuickReader");
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "无法更新右键菜单"); }
    }

    void ShowLicenses()
    {
        var assembly = typeof(Reader).Assembly;
        var text = new System.Text.StringBuilder("QuickReader  " + assembly.GetName().Version.ToString(3));
        foreach (var name in assembly.GetManifestResourceNames())
        {
            if (!name.StartsWith("Notice.")) continue;
            using var reader = new StreamReader(assembly.GetManifestResourceStream(name));
            text.AppendLine().AppendLine().AppendLine(name.Substring(7)).AppendLine(reader.ReadToEnd());
        }
        new Window {
            Owner = this, Title = "关于 QuickReader", Width = 650, Height = 470,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new TextBox { IsReadOnly = true, Text = text.ToString(), Padding = new Thickness(18),
                TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }
        }.ShowDialog();
    }
}
