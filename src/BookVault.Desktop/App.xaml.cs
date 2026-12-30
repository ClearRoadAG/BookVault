using BookVault.Application;
using BookVault.Domain;
using BookVault.Infrastructure;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Windows;

namespace BookVault.Desktop;

public partial class App : System.Windows.Application
{
    private IHost? host;
    private ILogger<App>? log;
    private static readonly string Folder = ProfileFolder();

    private static string ProfileFolder()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.IsPathFullyQualified(root) ? Path.Combine(root, "BookVault") : "";
    }

    public static IHost CreateHost(string folder)
    {
        if (!Path.IsPathFullyQualified(folder) || folder.StartsWith(@"\\"))
            throw new ArgumentException("A local profile folder is required.");
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory
        });
        builder.Services.AddVault(folder, Environment.GetEnvironmentVariable("BOOKVAULT_BACKUPS"));
        builder.Logging.AddProvider(new EventLogProvider(folder));
        builder.Services.AddSingleton<IPreferenceStore>(new JsonPreferenceStore(folder));
        builder.Services.AddSingleton<PreferenceService>();
        builder.Services.AddSingleton(new Workspace());
        builder.Services.AddSingleton<NavigationService>();
        builder.Services.AddSingleton<ShellViewModel>();
        builder.Services.AddSingleton<IdentityViewModel>();
        builder.Services.AddSingleton<MainWindow>();
        return builder.Build();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) =>
        {
            args.Handled = true;
            Fail();
        };
        AppDomain.CurrentDomain.UnhandledException += (_, _) => EventLogProvider.Write(Folder, 3);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            EventLogProvider.Write(Folder, 4);
            args.SetObserved();
        };
        try
        {
            base.OnStartup(e);
            host = CreateHost(Folder);
            log = host.Services.GetRequiredService<ILogger<App>>();
            host.Start();
            MainWindow = host.Services.GetRequiredService<MainWindow>();
            MainWindow.Show();
            var startup = ((MainWindow)MainWindow).StartAsync(host.Services.GetRequiredService<IDatabase>(),
                e.Args.Contains("--recover", StringComparer.OrdinalIgnoreCase));
            bool closing = false;
            MainWindow.Closing += async (_, args) =>
            {
                if (startup.IsCompleted) return;
                args.Cancel = true;
                if (closing) return;
                closing = true;
                await startup;
                await System.Windows.Threading.Dispatcher.Yield();
                MainWindow.Close();
            };
            log.LogInformation(new EventId(1), "Started");
        }
        catch { Fail(); }
    }

    private void Fail()
    {
        EventLogProvider.Write(Folder, 3);
        MessageBox.Show("BookVault encountered an unexpected error and must close.", "BookVault",
            MessageBoxButton.OK, MessageBoxImage.Error);
        Shutdown(1);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            host?.Services.GetRequiredService<IAuthentication>().Logout().GetAwaiter().GetResult();
            host?.StopAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();
            log?.LogInformation(new EventId(5), "Stopped");
        }
        catch { EventLogProvider.Write(Folder, 6); }
        finally
        {
            host?.Dispose();
            base.OnExit(e);
        }
    }
}
