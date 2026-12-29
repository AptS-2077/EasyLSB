using System.Windows.Controls;

namespace EasyLSB;

public partial class AboutPage : UserControl
{
    public static string VersionLabel { get; } = $"v{typeof(AboutPage).Assembly.GetName().Version!.ToString(3)}";

    public AboutPage() => InitializeComponent();
}
