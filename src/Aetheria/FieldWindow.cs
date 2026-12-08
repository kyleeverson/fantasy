using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Aetheria;

public sealed class FieldWindow : Window
{
    public StackPanel Body { get; } = new() { Margin = new Thickness(28, 22, 28, 22) };

    public FieldWindow(Window owner, string title, string subtitle, double width = 760)
    {
        Style = (Style)Application.Current.FindResource(typeof(Window));
        Owner = owner;
        Title = $"{title} - Aetheria";
        Width = width;
        MaxWidth = SystemParameters.WorkArea.Width - 40;
        MaxHeight = SystemParameters.WorkArea.Height - 70;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.CanResize;
        ShowInTaskbar = false;
        Icon = owner.Icon;
        var root = new DockPanel();
        var heading = new StackPanel { Margin = new Thickness(28, 23, 28, 18) };
        heading.Children.Add(new TextBlock { Text = subtitle.ToUpperInvariant(), FontSize = 10, Foreground = Theme.Gold });
        heading.Children.Add(new TextBlock { Text = title, FontSize = 30, FontFamily = Theme.Serif, Margin = new Thickness(0, 7, 0, 0) });
        DockPanel.SetDock(heading, Dock.Top); root.Children.Add(heading);
        var footer = new Button { Content = "Return to the journey   [Esc]", Margin = new Thickness(28, 10, 28, 20), HorizontalAlignment = HorizontalAlignment.Right, IsCancel = true };
        footer.Click += (_, _) => Close();
        DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        root.Children.Add(new ScrollViewer { Content = Body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = Math.Max(220, SystemParameters.WorkArea.Height - 280) });
        Content = root;
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
    }
}
