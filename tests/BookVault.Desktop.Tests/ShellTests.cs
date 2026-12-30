using BookVault.Application;
using BookVault.Desktop;
using Microsoft.Extensions.DependencyInjection;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

public class ShellTests
{
    [Fact]
    public async Task ShellDatabaseFailureAndLogging()
    {
        Assert.Throws<ArgumentException>(() => App.CreateHost(""));
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            using var host = App.CreateHost(folder.FullName);
            await host.StartAsync();
            var shell = host.Services.GetRequiredService<ShellViewModel>();
            File.WriteAllText(Path.Combine(folder.FullName, "Data"), "blocked");
            await shell.InitializeAsync(host.Services.GetRequiredService<IDatabase>());
            Assert.Contains("unavailable", shell.DatabaseStatus);
            shell.Settings.Execute(null);
            await host.StopAsync();
            var lines = File.ReadAllLines(Path.Combine(folder.FullName, "events.log"));
            Assert.Contains("level=Error event=8", Assert.Single(lines));
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public void HostResolvesServicesAndRestoresStartup()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            using var host = App.CreateHost(folder.FullName);
            var model = host.Services.GetRequiredService<ShellViewModel>();
            Assert.Same(host.Services.GetRequiredService<NavigationService>(), model.Navigation);
            Assert.IsType<DashboardViewModel>(model.Navigation.Current);
            model.Settings.Execute(null);
            Assert.IsType<SettingsViewModel>(model.Navigation.Current);
            model.StartInSettings = true;
            model.Dark = true;
            using var reopened = App.CreateHost(folder.FullName);
            var restored = reopened.Services.GetRequiredService<ShellViewModel>();
            Assert.True(restored.Dark);
            Assert.IsType<SettingsViewModel>(restored.Navigation.Current);
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public void WindowRendersEverySelectionAtMinimumSize()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            var folder = Directory.CreateTempSubdirectory();
            MainWindow? window = null;
            try
            {
                using var host = App.CreateHost(folder.FullName);
                window = host.Services.GetRequiredService<MainWindow>();
                window.Width = window.MinWidth;
                window.Height = window.MinHeight;
                window.ShowActivated = false;
                window.Show();
                var nav = host.Services.GetRequiredService<NavigationService>();
                var list = Children(window).OfType<ListBox>().Single();
                string[] titles = ["Dashboard", "Customers", "Vendors", "Sales", "Purchases",
                    "Banking", "Accounting", "Inventory", "Reports", "Data Import", "Settings"];
                Assert.Equal(titles, nav.Pages.Select(page => page.Title));
                foreach (var page in nav.Pages)
                {
                    list.SetCurrentValue(ListBox.SelectedItemProperty, page);
                    list.ScrollIntoView(page);
                    window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                    window.UpdateLayout();
                    Assert.Same(page, nav.Current);
                    var item = (ListBoxItem)list.ItemContainerGenerator.ContainerFromItem(page);
                    Assert.True(item.IsSelected);
                    var labels = Children(window).OfType<TextBlock>().Where(t => t.IsVisible).ToList();
                    Assert.Contains(labels, t => t.FontSize == 32 && t.Text == page.Title);
                    Assert.Contains(labels, t => t.Text == page.Description);
                }
                var shell = host.Services.GetRequiredService<ShellViewModel>();
                var startup = shell.InitializeAsync(host.Services.GetRequiredService<IDatabase>());
                while (!startup.IsCompleted)
                    window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Assert.Contains("ready", shell.DatabaseStatus);
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int i = 0; i < 55; i++)
                    {
                        nav.Current = nav.Pages[i % nav.Pages.Count];
                        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                        window.UpdateLayout();
                    }
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    using var process = System.Diagnostics.Process.GetCurrentProcess();
                    Console.WriteLine($"METRIC navigation {pass} {GC.GetTotalMemory(true)} managed {process.PrivateMemorySize64} private");
                }
                var boxes = Children(window).OfType<CheckBox>().ToList();
                Assert.Equal(2, boxes.Count);
                boxes[0].SetCurrentValue(CheckBox.IsCheckedProperty, true);
                Assert.True(host.Services.GetRequiredService<ShellViewModel>().Dark);
                Assert.Equal("#FF111B29", window.Background.ToString());
                Console.WriteLine($"DPI scale {VisualTreeHelper.GetDpi(window).DpiScaleX}");
            }
            catch (Exception error) { failure = error; }
            finally
            {
                window?.Close();
                folder.Delete(true);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(60)));
        Assert.Null(failure);
    }

    private static IEnumerable<DependencyObject> Children(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            yield return child;
            foreach (var descendant in Children(child)) yield return descendant;
        }
    }
}
