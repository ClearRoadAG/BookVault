using System.Windows;

namespace BookVault.Desktop;

public partial class MainWindow : Window
{
    public MainWindow(ShellViewModel model)
    {
        InitializeComponent();
        DataContext = model;
        void ApplyTheme()
        {
            var file = model.Dark ? "Dark.xaml" : "Light.xaml";
            Resources.MergedDictionaries.Clear();
            Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/BookVault.Desktop;component/" + file, UriKind.Relative) });
        }
        ApplyTheme();
        model.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(model.Dark)) ApplyTheme();
        };
    }
}

