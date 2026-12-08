using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Aetheria;

public static class Theme
{
    private static readonly Dictionary<string, SolidColorBrush> Brushes = [];
    public static SolidColorBrush Color(string hex)
    {
        if (!Brushes.TryGetValue(hex, out var brush))
        {
            brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            Brushes[hex] = brush;
        }
        return brush;
    }

    public static SolidColorBrush Gold => Color("#CAB67E");
    public static SolidColorBrush Muted => Color("#A0B192");
    public static FontFamily Serif { get; } = new("Georgia");
    public static TextBlock Text(string text, double size = 13, bool muted = false) => new()
    {
        Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap, LineHeight = size * 1.75,
        Foreground = muted ? Muted : Color("#DFE1C9"), Margin = new Thickness(0, 0, 0, 12)
    };
    public static TextBlock Heading(string text, double size = 23) => new()
    {
        Text = text, FontFamily = Serif, FontSize = size, Foreground = Gold,
        TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 10)
    };
    public static Button Button(string text, Action onClick, bool primary = false)
    {
        var button = new Button { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Foreground = primary ? Color("#18251A") : Color("#D0D9BE") }, HorizontalContentAlignment = HorizontalAlignment.Left };
        if (primary) button.Style = (Style)Application.Current.FindResource("PrimaryButton");
        button.Click += (_, _) => onClick();
        return button;
    }
}
