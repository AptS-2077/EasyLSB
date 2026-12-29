using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Wpf.Ui.Appearance;
using SymbolIcon = Wpf.Ui.Controls.SymbolIcon;

namespace EasyLSB.UiChecks;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        var app = new App();
        app.InitializeComponent();
        // This test host has a different entry assembly from the application.
        app.StartupUri = new Uri("/EasyLSB;component/MainWindow.xaml", UriKind.Relative);
        app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            try
            {
                Verify((MainWindow)app.MainWindow);
                app.Shutdown(0);
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                app.Shutdown(1);
            }
        }));
        return app.Run();
    }

    private static void Verify(MainWindow window)
    {
        var model = (MainViewModel)window.DataContext;
        var tabs = Descendants<RadioButton>(window).Where(b => b.GroupName == "Pages").ToList();
        var hide = tabs.Single(b => b.IsChecked == true);
        var about = (RadioButton)window.FindName("AboutTab");
        var read = tabs.Single(b => b != hide && b != about);
        var page = Descendants<AboutPage>(window).Single();
        if (window.Icon is null || page.IsVisible)
            throw new InvalidOperationException("Expected the editor and application icon at startup.");

        model.Draft = "EasyLSB 测试";
        foreach (var theme in new[] { ApplicationTheme.Dark, ApplicationTheme.Light, ApplicationTheme.Dark })
        {
            ApplicationThemeManager.Apply(theme);
            foreach (var tab in new[] { read, about, hide })
            {
                tab.IsChecked = true;
                tab.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                window.UpdateLayout();
                if (page.IsVisible != (tab == about) || tabs.Single(b => b.IsChecked == true) != tab)
                    throw new InvalidOperationException("Navigation and visible page disagree.");
                if (tab == about)
                {
                    if (!Descendants<TextBlock>(page).Any(t => t.Text == AboutPage.VersionLabel)
                        || !Descendants<Image>(page).Any(i => i.Source?.Width > 0))
                        throw new InvalidOperationException("Missing About version or banner.");
                }
                else if (model.Reading != (tab == read) || model.Draft != "EasyLSB 测试")
                    throw new InvalidOperationException("Editor mode or draft was lost during navigation.");

                foreach (var button in tabs)
                {
                    var content = (StackPanel)button.Content;
                    var label = content.Children.OfType<TextBlock>().Single();
                    var icon = content.Children.OfType<SymbolIcon>().Single();
                    foreach (var brush in new[] { label.Foreground, icon.Foreground })
                    {
                        if (brush is not SolidColorBrush color || color.Color.A < 180 ||
                            (theme == ApplicationTheme.Dark ? color.Color.R < 200 : color.Color.R > 55))
                            throw new InvalidOperationException($"{theme} / {label.Text} has unexpected foreground {brush}.");
                    }
                }
            }
            Console.WriteLine($"{theme}: navigation colors, About {AboutPage.VersionLabel}, banner and draft passed.");
        }
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) yield return match;
            foreach (var nested in Descendants<T>(child)) yield return nested;
        }
    }
}
