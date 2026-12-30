using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Diagnostics;
using System.Windows.Media;
using System.Windows.Threading;

public partial class Reader
{
    const string Preferences = @"HKEY_CURRENT_USER\Software\QuickReader";
    const string SpeedKey = "WheelSpeed";
    int wheelSpeed = ReadWheelSpeed();
    ScrollViewer movingView;
    double wheelTarget, wheelPosition, wheelVelocity;
    long lastFrame;

    ScrollViewer DocumentScroll => PageView.Template?.FindName("PART_ContentHost", PageView) as ScrollViewer;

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
        if (Keyboard.Modifiers != ModifierKeys.None || PageView.Document == null || e.Delta == 0) return;
        int lines = SystemParameters.WheelScrollLines;
        var scroll = DocumentScroll;
        if (lines <= 0 || scroll == null || scroll.ScrollableHeight <= 0) return;

        // WPF uses 16 device-independent pixels per line. Keep partial wheel deltas.
        double distance = Math.Min(16.0 * lines * wheelSpeed, scroll.ViewportHeight * 0.9);
        double delta = -distance * e.Delta / Mouse.MouseWheelDeltaForOneLine;
        e.Handled = true;
        if (movingView != scroll)
        {
            StopScrolling();
            wheelPosition = wheelTarget = scroll.VerticalOffset;
            lastFrame = Stopwatch.GetTimestamp();
            movingView = scroll;
            CompositionTarget.Rendering += ScrollFrame;
        }

        // A reversal cancels the unfinished distance in the old direction.
        if ((wheelTarget - wheelPosition) * delta < 0)
        {
            wheelTarget = wheelPosition = scroll.VerticalOffset;
            wheelVelocity = 0;
            lastFrame = Stopwatch.GetTimestamp();
        }
        wheelTarget = Math.Clamp(wheelTarget + delta, 0, scroll.ScrollableHeight);
    }

    void ScrollFrame(object sender, EventArgs e)
    {
        var scroll = movingView;
        if (scroll == null) return;
        long now = Stopwatch.GetTimestamp();
        double elapsed = Stopwatch.GetElapsedTime(lastFrame, now).TotalMilliseconds;
        lastFrame = now;

        // Critically damped motion keeps velocity continuous across wheel events.
        const double responseMs = 26;
        wheelTarget = Math.Min(wheelTarget, scroll.ScrollableHeight);
        double offset = wheelPosition - wheelTarget;
        double decay = Math.Exp(-elapsed / responseMs);
        double change = (wheelVelocity + offset / responseMs) * elapsed;
        wheelPosition = wheelTarget + (offset + change) * decay;
        wheelVelocity = (wheelVelocity - change / responseMs) * decay;
        bool done = Math.Abs(wheelTarget - wheelPosition) < 0.5;
        scroll.ScrollToVerticalOffset(done ? wheelTarget : wheelPosition);
        if (done) StopScrolling();
    }

    void StopScrolling()
    {
        if (movingView == null) return;
        CompositionTarget.Rendering -= ScrollFrame;
        movingView = null;
        wheelVelocity = 0;
    }

    void ResetDocumentScroll()
    {
        // Focus and FlowDocument layout may enqueue their own scrolling commands.
        var document = PageView.Document;
        DocumentScroll?.ScrollToTop();
        Dispatcher.InvokeAsync(() =>
        {
            if (PageView.Document == document && movingView == null)
                DocumentScroll?.ScrollToTop();
        }, DispatcherPriority.Loaded);
    }
}
