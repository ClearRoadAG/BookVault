using BookVault.Application;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;

namespace BookVault.Desktop;

public partial class RecoveryPanel : UserControl
{
    private readonly IDatabase database;
    private readonly ShellViewModel shell;
    public RecoveryPanel(IDatabase database, ShellViewModel shell)
    {
        InitializeComponent();
        this.database = database;
        this.shell = shell;
    }

    private void Choose(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "BookVault backup (*.db)|*.db" };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        Selection.Text = dialog.FileName;
        Result.Text = "";
        Digest.Clear();
        Digest.Focus();
    }

    private async void Recover(object sender, RoutedEventArgs e)
    {
        var hash = Digest.Text.Trim();
        if (Selection.Text.Length == 0 || hash.Length != 64 || !hash.All(Uri.IsHexDigit))
        {
            Result.Text = "Select a backup and enter the 64 hexadecimal characters from your separate record.";
            return;
        }
        var window = Window.GetWindow(this);
        if (MessageBox.Show(window, "Install this backup in the empty profile? Keep the original recovery media.",
            "Confirm recovery", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        void Hold(object? source, System.ComponentModel.CancelEventArgs args) => args.Cancel = true;
        window.Closing += Hold;
        Inputs.IsEnabled = false;
        Result.Text = "Checking and recovering the backup…";
        try
        {
            await database.RecoverFreshAsync(Selection.Text, hash);
            shell.MaintenanceEvent(true, true);
            Result.Text = "Recovered. Close and reopen normally to sign in and check balances.";
        }
        catch
        {
            shell.MaintenanceEvent(true, false);
            Result.Text = "Recovery unconfirmed. Preserve all files. Check the destination, backup pair and digest before retrying.";
            Inputs.IsEnabled = true;
        }
        finally { window.Closing -= Hold; }
    }
}
