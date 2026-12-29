using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Markdig.Renderers.Html;
using Markdig.Extensions.TaskLists;
using M = Markdig.Syntax;
using I = Markdig.Syntax.Inlines;
using T = Markdig.Extensions.Tables;

public partial class Reader
{
    readonly List<(Paragraph, double)> headings = new();
    readonly Dictionary<string, Paragraph> anchors = new();
    static readonly FontFamily Mono = new("Cascadia Mono, Consolas, Microsoft YaHei UI");
    static Paragraph Para() => new() { Margin = new Thickness(0, 5, 0, 10), LineHeight = double.NaN };
    static void Wash(TextElement el) => el.SetResourceReference(TextElement.BackgroundProperty, "Wash");
    static void Accent(TextElement el) => el.SetResourceReference(TextElement.ForegroundProperty, "Accent");

    Block Render(M.Block block, string file)
    {
        switch (block)
        {
            case M.LinkReferenceDefinitionGroup: return new Section();
            case M.ListBlock items:
                var list = new System.Windows.Documents.List
                {
                    MarkerStyle = items.IsOrdered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc,
                    Margin = new Thickness(0, 2, 0, 8),
                    Padding = new Thickness(28, 0, 0, 0)
                };
                if (int.TryParse(items.OrderedStart, out int start) && start > 0) list.StartIndex = start;
                foreach (M.ListItemBlock item in items)
                {
                    var li = new ListItem();
                    foreach (var child in item)
                    {
                        var content = Render(child, file);
                        content.Margin = new Thickness(0, 2, 0, 3);
                        li.Blocks.Add(content);
                    }
                    list.ListItems.Add(li);
                }
                return list;
            case T.Table source:
                var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 10, 0, 16) };
                var rows = new TableRowGroup();
                table.RowGroups.Add(rows);
                foreach (T.TableRow row in source)
                {
                    var tr = new TableRow();
                    if (row.IsHeader) { Wash(tr); tr.FontWeight = FontWeights.SemiBold; }
                    rows.Rows.Add(tr);
                    foreach (T.TableCell cell in row)
                    {
                        var td = new TableCell { Padding = new Thickness(10, 7, 10, 7), BorderThickness = new Thickness(0, 0, 0, 1) };
                        td.SetResourceReference(TableCell.BorderBrushProperty, "Line");
                        foreach (var child in cell)
                        {
                            var content = Render(child, file);
                            content.Margin = new Thickness(0);
                            td.Blocks.Add(content);
                        }
                        tr.Cells.Add(td);
                    }
                }
                return table;
            case M.ContainerBlock group:
                var section = new Section();
                if (group is M.QuoteBlock)
                {
                    section.BorderThickness = new Thickness(3, 0, 0, 0);
                    section.SetResourceReference(Block.BorderBrushProperty, "Accent");
                    section.Padding = new Thickness(16, 5, 14, 2);
                    section.Margin = new Thickness(0, 8, 0, 15);
                    Wash(section);
                }
                foreach (var child in group) section.Blocks.Add(Render(child, file));
                return section;
            case M.ThematicBreakBlock:
                var rule = new Paragraph { FontSize = 1, BorderThickness = new Thickness(0, 1, 0, 0), Margin = new Thickness(0, 15, 0, 15) };
                rule.SetResourceReference(Block.BorderBrushProperty, "Line");
                return rule;
            case M.LeafBlock leaf:
                var p = Para();
                if (leaf.Inline != null) Inlines(p.Inlines, leaf.Inline, file);
                else p.Inlines.Add(new Run(leaf.Lines.ToString()));
                if (leaf is M.CodeBlock)
                {
                    Wash(p);
                    p.FontFamily = Mono;
                    p.Padding = new Thickness(16, 13, 16, 13);
                }
                if (leaf is M.HeadingBlock h)
                {
                    p.FontWeight = FontWeights.Bold;
                    p.Margin = new Thickness(0, h.Level == 1 ? 10 : 19, 0, 9);
                    p.Tag = h.Level;
                    headings.Add((p, h.Level switch { 1 => 1.85, 2 => 1.43, 3 => 1.2, _ => 1.05 }));
                    if (h.GetAttributes().Id is string key) anchors[key] = p;
                }
                return p;
            default: return new Section();
        }
    }
    void BuildOutline()
    {
        if (Contents.Children.Count > 0) return;
        foreach (var (p, scale) in headings)
        {
            var title = new TextRange(p.ContentStart, p.ContentEnd).Text;
            var entry = new Button
            {
                Content = new TextBlock { Text = title, TextTrimming = TextTrimming.CharacterEllipsis },
                ToolTip = title,
                Margin = new Thickness(((int)p.Tag - 1) * 10, 1, 0, 1),
                HorizontalAlignment = HorizontalAlignment.Left,
                MaxWidth = 180 - ((int)p.Tag - 1) * 10
            };
            entry.Click += (_, _) => p.BringIntoView();
            Contents.Children.Add(entry);
        }
        if (Contents.Children.Count == 0) Contents.Children.Add(new TextBlock { Text = "  暂无标题" });
    }
    void Inlines(InlineCollection target, I.ContainerInline source, string file)
    {
        foreach (var item in source)
        {
            switch (item)
            {
                case I.LineBreakInline br:
                    target.Add(br.IsHard ? new LineBreak() : new Run(" ")); break;
                case I.CodeInline code:
                    var run = new Run(code.Content) { FontFamily = Mono };
                    Wash(run); Accent(run); target.Add(run); break;
                case TaskList task: target.Add(new Run(task.Checked ? "☑ " : "☐ ")); break;
                case I.EmphasisInline em:
                    var span = new Span();
                    if (em.DelimiterChar == '~') span.TextDecorations = TextDecorations.Strikethrough;
                    else if (em.DelimiterCount == 2) span.FontWeight = FontWeights.Bold;
                    else span.FontStyle = FontStyles.Italic;
                    Inlines(span.Inlines, em, file);
                    target.Add(span); break;
                case I.LinkInline link:
                    var url = link.Url ?? "";
                    if (link.IsImage)
                    {
                        if (!ImageAt(target, url, file))
                        {
                            target.Add(new Run("[图片] "));
                            Inlines(target, link, file);
                        }
                        break;
                    }
                    var a = Anchor(url, file);
                    Inlines(a.Inlines, link, file);
                    target.Add(a); break;
                case I.AutolinkInline auto:
                    var anchor = Anchor(auto.Url, file);
                    anchor.Inlines.Add(new Run(auto.Url));
                    target.Add(anchor); break;
                case I.ContainerInline nested: Inlines(target, nested, file); break;
                case I.HtmlEntityInline entity: target.Add(new Run(entity.Transcoded.ToString())); break;
                default: target.Add(new Run(item.ToString())); break;
            }
        }
    }
    Hyperlink Anchor(string url, string file)
    {
        var a = new Hyperlink { ToolTip = url };
        Accent(a);
        a.Click += (_, _) => Navigate(url, file);
        return a;
    }
    bool ImageAt(InlineCollection target, string url, string file)
    {
        try
        {
            var path = Local(url, file);
            if (path == null || !System.IO.File.Exists(path)) return false;
            using var stream = System.IO.File.OpenRead(path);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.StreamSource = stream;
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            var frame = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            if (frame.PixelWidth > 1200 || frame.PixelHeight > 1200)
            {
                if (frame.PixelWidth >= frame.PixelHeight) bmp.DecodePixelWidth = 1200;
                else bmp.DecodePixelHeight = 1200;
            }
            stream.Position = 0;
            bmp.EndInit();
            bmp.Freeze();
            var image = new Image { Source = bmp, MaxHeight = 540, StretchDirection = StretchDirection.DownOnly };
            image.SetBinding(FrameworkElement.MaxWidthProperty, new System.Windows.Data.Binding("ActualWidth")
            {
                Source = PageView,
                Converter = new PictureWidth()
            });
            target.Add(new InlineUIContainer(image));
            return true;
        }
        catch (Exception) { return false; }
    }
    sealed class PictureWidth : System.Windows.Data.IValueConverter
    {
        public object Convert(object value, Type type, object parameter, System.Globalization.CultureInfo culture)
            => Math.Clamp((double)value - 82, 1, 722);
        public object ConvertBack(object value, Type type, object parameter, System.Globalization.CultureInfo culture)
            => throw new NotSupportedException();
    }
}
