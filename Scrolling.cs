using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

public partial class Reader
{
    const string Preferences = @"HKEY_CURRENT_USER\Software\QuickReader";
    const string SpeedKey = "WheelSpeed";
    int wheelSpeed = ReadWheelSpeed();
    double? wheelTarget;

    static int ReadWheelSpeed()
    {
        try
        {
            if (Registry.GetValue(Preferences, SpeedKey, null) is int speed and >= 1 and <= 4)
                return speed;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
        return 2;
    }

    MenuItem WheelMenu()
    {
        var menu = new MenuItem { Header = "正文滚轮速度" };
        foreach (var speed in new[] { 1, 2, 3, 4 })
        {
            var item = new MenuItem
            {
                Header = speed switch { 1 => "1×（原速）", 2 => "2×（默认）", _ => $"{speed}×" },
                IsChecked = wheelSpeed == speed
            };
            item.Click += (_, _) =>
            {
                wheelSpeed = speed;
                try { Registry.SetValue(Preferences, SpeedKey, speed); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
                {
                    MessageBox.Show(this, "已调整本次阅读速度，但无法保存设置。", "QuickReader");
                }
            };
            menu.Items.Add(item);
        }
        return menu;
    }

    void ScrollDocument(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.None || wheelSpeed == 1 || PageView.Document == null) return;
        int lines = SystemParameters.WheelScrollLines;
        if (lines <= 0 || PageView.Template.FindName("PART_ContentHost", PageView) is not ScrollViewer scroll ||
            scroll.ScrollableHeight <= 0) return;

        // WPF uses 16 device-independent pixels per scroll line. Respect partial wheel deltas.
        double distance = Math.Min(16.0 * lines * wheelSpeed, scroll.ViewportHeight * 0.9);
        // ScrollViewer applies offsets at layout time. Accumulate bursts before that pass.
        if (wheelTarget == null)
            Dispatcher.InvokeAsync(() => wheelTarget = null, DispatcherPriority.Input);
        wheelTarget = Math.Clamp((wheelTarget ?? scroll.VerticalOffset) - distance * e.Delta / Mouse.MouseWheelDeltaForOneLine,
            0, scroll.ScrollableHeight);
        scroll.ScrollToVerticalOffset(wheelTarget.Value);
        e.Handled = true;
    }
}
