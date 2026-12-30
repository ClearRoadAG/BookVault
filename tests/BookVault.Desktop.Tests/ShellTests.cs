using BookVault.Infrastructure;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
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
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(window.Dispatcher));
                void Until(Func<bool> completed)
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    while (!completed())
                    {
                        if (watch.Elapsed.TotalSeconds > 20) throw new TimeoutException();
                        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                    }
                    window.UpdateLayout();
                }
                var database = host.Services.GetRequiredService<IDatabase>();
                var recovery = window.StartAsync(database, recover: true);
                Until(() => recovery.IsCompletedSuccessfully);
                var view = Assert.IsType<RecoveryPanel>(((ContentControl)window.FindName("Gate")).Content);
                Assert.False(File.Exists(Path.Combine(folder.FullName, "Data", "Vault.db")));
                var inputs = (StackPanel)view.FindName("Inputs");
                ((Button)inputs.Children[^1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Contains("64", ((TextBlock)view.FindName("Result")).Text);
                Assert.False(File.Exists(Path.Combine(folder.FullName, "Data", "Vault.db")));
                var start = window.StartAsync(database);
                Until(() => start.IsCompleted);
                var gate = (ContentControl)window.FindName("Gate");
                Assert.True(gate.Content is IdentityPanel, gate.Content?.ToString());
                var panel = Assert.IsType<IdentityPanel>(gate.Content);
                T Field<T>(string name) where T : FrameworkElement => (T)panel.FindName(name);
                void Click(string name)
                {
                    var button = Field<Button>(name);
                    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Until(() => Field<StackPanel>("Form").IsEnabled);
                }
                void Account()
                {
                    ((Button)window.FindName("Profile")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Until(() => gate.Content == panel);
                }
                var secret = Guid.NewGuid().ToString();
                Assert.False(((Grid)window.FindName("Workspace")).IsVisible);
                Field<TextBox>("Login").Text = "owner";
                Field<TextBox>("Display").Text = "Owner";
                Field<TextBox>("Initial").Text = "Alpha";
                Field<PasswordBox>("Secret").Password = secret;
                Click("Enter");
                Assert.Null(gate.Content);
                Account();
                Assert.True(Field<Button>("Backup").IsVisible);
                if (Environment.GetEnvironmentVariable("BOOKVAULT_BACKUPS") == null)
                {
                    Click("Backup");
                    Assert.Contains("SHA-256", Field<TextBox>("Receipt").Text);
                }
                Field<TextBox>("CompanyName").Text = "Beta";
                Click("AddCompany");
                Assert.Equal("Beta", ((TextBlock)window.FindName("ContextLabel")).Text);
                Account();
                Field<ComboBox>("Companies").SelectedIndex = 0;
                Click("Switch");
                Assert.Equal("Alpha", ((TextBlock)window.FindName("ContextLabel")).Text);
                Account();
                Click("Exit");
                Assert.False(((Grid)window.FindName("Workspace")).IsVisible);
                Field<TextBox>("Login").Text = "owner";
                Click("Enter");
                Assert.Contains("failed", Field<TextBlock>("Notice").Text);
                Field<PasswordBox>("Secret").Password = secret;
                Click("Enter");
                Assert.Null(gate.Content);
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
                    if(page.Title is "Customers" or "Vendors" or "Sales" or "Purchases" or "Accounting" or "Reports")
                    {
                        var books=Assert.Single(Children(window).OfType<BooksPanel>());
                        Until(()=>books.IsEnabled);
                        Assert.Contains("Revision 0",((TextBlock)books.FindName("Status")).Text);
                        Assert.Contains("Alpha",((TextBlock)books.FindName("Caption")).Text);
                        Assert.NotNull(((DataGrid)books.FindName("Grid")).ItemsSource);
                        if(page.Title=="Accounting")
                        {
                            var op=(ComboBox)books.FindName("Kind");
                            var original=op.SelectedItem;
                            foreach(var operation in new[]{Work.Customer,Work.ImportBank,Work.MatchBank,Work.VoidStatement,Work.Series})
                            {
                                op.SelectedItem=operation;
                                window.UpdateLayout();
                                var fields=(WrapPanel)books.FindName("Fields");
                                foreach(var input in fields.Children.OfType<StackPanel>().SelectMany(p=>p.Children.OfType<Control>()))
                                {
                                    Assert.True(input.IsTabStop && input.Focusable ||
                                        Children(input).OfType<Control>().Any(x=>x.IsTabStop && x.Focusable && x.IsVisible),
                                        $"{operation} {input.GetType().Name} has no keyboard target");
                                    Assert.False(string.IsNullOrWhiteSpace(System.Windows.Automation.AutomationProperties.GetName(input)));
                                }
                                foreach(var factor in new[]{1d,1.25,1.5,2})
                                {
                                    fields.LayoutTransform=new ScaleTransform(factor,factor);
                                    window.UpdateLayout();
                                    Assert.True(fields.ActualHeight>0 && fields.ActualWidth>0);
                                    Assert.All(fields.Children.OfType<StackPanel>(),child=>Assert.True(child.ActualWidth>0));
                                }
                                fields.LayoutTransform=Transform.Identity;
                            }
                            op.SelectedItem=original;
                        }
                    }
                    if (page.Title == "Sales")
                    {
                        var sales = Assert.Single(Children(window).OfType<SalesPanel>());
                        foreach (var action in new[] { "Open", "Draft", "Issue", "Issue" })
                        {
                            var button = Children(sales).OfType<Button>().Single(b => Equals(b.Content, action));
                            Assert.True(button.IsEnabled);
                            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            Until(() => sales.IsEnabled);
                        }
                        Assert.Contains("AR 120", ((TextBlock)sales.FindName("Summary")).Text);
                        Assert.Equal("Revision 3", ((TextBlock)sales.FindName("Notice")).Text);
                    }
                    if(page.Title=="Data Import"){
                        var imports=Assert.Single(Children(window).OfType<ImportPanel>());
                        Assert.False(((Button)imports.FindName("Commit")).IsEnabled);
                        Assert.True(((TextBox)imports.FindName("Columns")).IsVisible);
                    }
                }
                var shell = host.Services.GetRequiredService<ShellViewModel>();

                Assert.Contains("ready", shell.DatabaseStatus);
                for (int pass = 0; pass < (Environment.GetEnvironmentVariable("BV_EXTENDED") == "1" ? 60 : 3); pass++)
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
                    Console.WriteLine($"METRIC navigation {pass} {GC.GetTotalMemory(true)} managed {process.PrivateMemorySize64} private {process.WorkingSet64} ws {process.HandleCount} handles");
                }
                var boxes = Children(window).OfType<CheckBox>().ToList();
                Assert.Equal(2, boxes.Count);
                boxes[0].SetCurrentValue(CheckBox.IsCheckedProperty, true);
                Assert.True(host.Services.GetRequiredService<ShellViewModel>().Dark);
                Assert.Equal("#FF111B29", window.Background.ToString());
                Account();
                Assert.True(Field<Expander>("People").IsVisible);
                Field<Expander>("People").IsExpanded = true;
                Field<TextBox>("Username").Text = "Reader";
                Field<TextBox>("FullName").Text = "Read only";
                Field<PasswordBox>("NewSecret").Password = secret;
                var roles = Field<ComboBox>("Assignment");
                roles.SelectedItem = roles.Items.Cast<Role>().Single(x => x.Name == "Read-only User");
                Click("Create");
                Assert.Equal(2, Field<ComboBox>("Members").Items.Count);
                Click("Exit");
                Field<TextBox>("Login").Text = "Reader";
                Field<PasswordBox>("Secret").Password = secret;
                Click("Enter");
                Assert.Null(gate.Content);
                Account();
                Assert.False(Field<Expander>("People").IsVisible);
                Assert.False(Field<Expander>("Roles").IsVisible);
                Click("Exit");
                Assert.True(Field<Button>("Enter").IsVisible);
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
        Assert.True(thread.Join(TimeSpan.FromSeconds(Environment.GetEnvironmentVariable("BV_EXTENDED")=="1"?900:180)));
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

    [Theory]
    [InlineData("valid", "ready")]
    [InlineData("legacy", "ready")]
    [InlineData("drift", "Incompatible")]
    [InlineData("corrupt", "damaged")]
    [InlineData("locked", "interrupted")]
    [InlineData("scale", "Unsupported")]
    public async Task StorageStatus(string fixture, string expected)
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            using var host = App.CreateHost(folder.FullName);
            var shell = host.Services.GetRequiredService<ShellViewModel>();

            var path = Path.Combine(folder.FullName, "synthetic");
            IDatabase database = new LocalDatabase(path, Path.Combine(folder.FullName, "copies"));
            if (fixture == "corrupt") File.WriteAllText(path, "invalid file");
            else
            {
                using var c = LocalDatabase.Open(path, Microsoft.Data.Sqlite.SqliteOpenMode.ReadWriteCreate);
                using var context = LocalDatabase.Context(c);
                context.GetService<IMigrator>().Migrate(Policies.Id);
                if (fixture == "drift") LocalDatabase.Scalar(c, "DROP TRIGGER FixedOwner");
                if (fixture == "locked") LocalDatabase.Scalar(c, "INSERT INTO __EFMigrationsLock VALUES(1,'2026')");
                if (fixture == "scale")
                {
                    context.Add(new CompanyRow
                    {
                        Id = Guid.NewGuid(),
                        Version = 1,
                        Created = DateTime.UtcNow,
                        Modified = DateTime.UtcNow,
                        Profile = new("Synthetic", null, "US", "USD", 8, "UTC", 1, 1)
                    });
                    context.SaveChanges();
                }
            }
            if (fixture == "valid") await database.InitializeAsync();
            await shell.InitializeAsync(database);
            Assert.Contains(expected, shell.DatabaseStatus);
            Assert.DoesNotContain(folder.FullName, shell.DatabaseStatus);
            if (expected != "ready") await Assert.ThrowsAsync<StorageException>(() => database.CheckAsync());
            else
            {
                Assert.False(await shell.RestoreAsync(database, path + ".missing", "invalid"));
                Assert.Contains("Restore failed", shell.DatabaseStatus);
                await database.CheckAsync();
            }
        }
        finally { folder.Delete(true); }
    }
}
