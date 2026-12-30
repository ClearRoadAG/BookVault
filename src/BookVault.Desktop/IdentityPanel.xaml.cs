using BookVault.Application;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace BookVault.Desktop;

public partial class IdentityPanel : UserControl
{
    private IdentityViewModel Model => (IdentityViewModel)DataContext;
    public event Action<bool>? ShowShell;
    internal ShellViewModel? Shell { get; set; }
    internal IDatabase? Database { get; set; }
    internal bool Busy => !Form.IsEnabled;
    public IdentityPanel()
    {
        InitializeComponent();
        foreach (var p in Permissions.All) Grants.Children.Add(new CheckBox { Content = p, Width = 195 });
    }
    private static Visibility Visible(bool value) => value ? Visibility.Visible : Visibility.Collapsed;
    private void ClearPasswords()
    {
        Secret.Clear(); Old.Clear(); Replacement.Clear(); NewSecret.Clear();
    }
    internal async Task Render()
    {
        Notice.Text = "";
        ClearPasswords();
        Members.ItemsSource = RoleList.ItemsSource = Assignment.ItemsSource = Companies.ItemsSource = null;
        Username.Clear(); FullName.Clear(); Email.Clear(); Status.Text = ""; RoleName.Clear(); Search.Clear(); Expiry.Clear();
        Login.Clear(); Initial.Clear(); Display.Clear(); CompanyName.Clear();
        People.IsExpanded = Roles.IsExpanded = false;
        Filter.SelectedIndex = 0;
        Who.Text = ""; Enabled.IsChecked = Active.IsChecked = false;
        foreach (CheckBox box in Grants.Children) box.IsChecked = false;
        var s = Model.Session;
        Receipt.Clear();
        Receipt.Visibility = Visibility.Collapsed;
        Backup.Visibility = Visible(s?.Owner == true && Database != null);
        Entry.Visibility = Visible(s == null);
        Account.Visibility = Visible(s != null);
        Heading.Text = Model.Setup ? "Set up your administrator" : "Welcome back";
        First.Visibility = Visible(Model.Setup);
        Enter.Content = Model.Setup ? "Create administrator" : "Sign in";
        Enter.IsDefault = s == null;
        if (s == null) { Login.Focus(); return; }
        Who.Text = s.Display + "   /   " + (s.Companies.FirstOrDefault(x => x.Id == s.Company)?.Name ?? "Select a company");
        Companies.ItemsSource = s.Companies;
        Companies.SelectedValue = s.Company;
        Back.Visibility = Visible(s.Company != Guid.Empty);
        NewCompany.Visibility = Visible(s.Owner);
        Management.Visibility = Visible(s.Owner && Model.Can("users.manage"));
        Membership.Visibility = Visible(Model.Can("users.manage"));
        People.Visibility = Visible(Model.Can("users.view"));
        Roles.Visibility = Visible(Model.Can("roles.view"));
        RoleActions.Visibility = Visible(Model.Can("roles.manage"));
        RoleName.IsEnabled = Active.IsEnabled = Grants.IsEnabled = Model.Can("roles.manage");
        if (Model.Can("roles.view"))
        {
            var roles = await Model.Access.Roles(s.Company);
            RoleList.ItemsSource = roles;
            Assignment.ItemsSource = roles.Where(r => r.Active).ToArray();
        }
        if (Model.Can("users.view")) Members.ItemsSource = await Model.Access.Members(s.Company);
    }
    private void SelectMember(object sender, SelectionChangedEventArgs e)
    {
        if (Members.SelectedItem is not Member m) return;
        Username.Text = m.Login; FullName.Text = m.Display; Email.Text = m.Email;
        Enabled.IsChecked = m.Enabled; Assignment.SelectedValue = m.Role;
        Expiry.Text = m.Expires is long end ? DateTimeOffset.FromUnixTimeSeconds(end).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";
        Status.Text = $"{m.Display} · {m.Email} · Account {(m.Enabled ? "enabled" : "disabled")} · Membership {(m.Active ? "enabled" : "removed")} · {Expiry.Text}";
        string Date(long? value) => value is long time ? DateTimeOffset.FromUnixTimeSeconds(time).UtcDateTime.ToString("u") : "never";
        Status.Text += $"\nCreated {Date(m.Created)} · Modified {Date(m.Modified)}\nLast sign-in {Date(m.LastLogin)} · Password changed {Date(m.Changed)}";
        NewSecret.Clear();
    }
    private void SelectRole(object sender, SelectionChangedEventArgs e)
    {
        if (RoleList.SelectedItem is not Role r) return;
        RoleName.Text = r.Name; Active.IsChecked = r.Active;
        SaveRole.IsEnabled = !r.Builtin;
        foreach (CheckBox box in Grants.Children) box.IsChecked = r.Permissions.Contains((string)box.Content);
    }
    private async void Run(object sender, RoutedEventArgs e)
    {
        if (Busy) return;
        Form.IsEnabled = false;
        Notice.Text = "Working…";
        try
        {
            if (sender == Backup)
            {
                Receipt.Clear();
                Receipt.Visibility = Visibility.Collapsed;
                try
                {
                    if (Model.Session?.Owner != true || Database == null) throw new InvalidOperationException();
                    var file = await Database.BackupAsync();
                    var info = await Database.VerifyAsync(file);
                    await Model.Refresh();
                    if (Model.Session?.Owner != true)
                    {
                        await Render();
                        ShowShell?.Invoke(false);
                        throw new InvalidOperationException();
                    }
                    Shell?.MaintenanceEvent(false, true);
                    Receipt.Text = $"{file}\n{info.Utc:u}\nSHA-256  {info.Sha256}";
                    Receipt.Visibility = Visibility.Visible;
                    Notice.Text = "Verified. Protect the .db and .db.json together. Keep the digest separately.";
                }
                catch { Shell?.MaintenanceEvent(false, false); Notice.Text = "Backup unconfirmed. Check owner access and local backup storage."; }
                return;
            }
            var c = Model.Company;
            Guid RoleId() => Assignment.SelectedValue is Guid id ? id : throw new ArgumentException("Select an active role.");
            Guid UserId() => Members.SelectedItem is Member m && Username.Text == m.Login ? m.Id : throw new ArgumentException("Select the matching account.");
            if (sender == Enter) await Model.Enter(Login.Text, Display.Text, Secret.Password, Initial.Text, Canada.IsChecked==true);
            else if (sender == Exit) await Model.Authentication.Logout();
            else if (sender == Change) await Model.Authentication.ChangePassword(Old.Password, Replacement.Password);
            else if (sender == AddCompany) await Model.AddCompany(CompanyName.Text, Canadian.IsChecked==true);
            else if (sender == Switch) await Model.Access.Switch(Companies.SelectedValue is Guid id ? id : throw new ArgumentException("Select a company."));
            else if (sender == Find)
            {
                var matches = await Model.Access.Members(c, Search.Text);
                Members.ItemsSource = matches.Where(m => Filter.SelectedIndex switch
                {
                    1 => m.Enabled, 2 => !m.Enabled, 3 => !m.Active, _ => true
                }).ToArray();
                Status.Text = ""; Notice.Text = $"{Members.Items.Count} matches"; return;
            }
            else if (sender == Create) await Model.Accounts.Create(c, Username.Text, FullName.Text, Email.Text, NewSecret.Password, RoleId());
            else if (sender == Edit) await Model.Accounts.Edit(c, UserId(), FullName.Text, Email.Text, Enabled.IsChecked == true);
            else if (sender == Reset) await Model.Accounts.Reset(c, UserId(), NewSecret.Password);
            else if (sender == Assign || sender == Remove)
            {
                long? end = null;
                if (Expiry.Text.Length != 0)
                {
                    if (!DateTimeOffset.TryParseExact(Expiry.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date))
                        throw new ArgumentException("Use yyyy-MM-dd.");
                    end = date.ToUnixTimeSeconds();
                }
                await Model.Access.Assign(c, Username.Text, sender == Remove ? Guid.Empty : RoleId(), sender == Assign, end);
            }
            else if (sender == CreateRole || sender == SaveRole)
            {
                Guid? role = sender == CreateRole ? null : RoleList.SelectedItem is Role r ? r.Id : throw new ArgumentException("Select a role.");
                await Model.Access.SaveRole(c, role, RoleName.Text, Active.IsChecked == true,
                    Grants.Children.Cast<CheckBox>().Where(b => b.IsChecked == true).Select(b => (string)b.Content).ToArray());
            }
            await Model.Refresh(true);
            await Render();
            Notice.Text = Model.Session == null ? "Please sign in." : sender == Enter ? "No active company. Contact your administrator." : "Saved";
            ShowShell?.Invoke(Model.Company != Guid.Empty && (sender == Back || sender == Enter || sender == Switch || sender == AddCompany));
        }
        catch (ArgumentException error) { Notice.Text = error.Message; }
        catch (InvalidOperationException) { Notice.Text = "Access denied. Check your session and company."; }
        catch { Notice.Text = "Could not complete the operation. Check names and database availability."; }
        finally { ClearPasswords(); Form.IsEnabled = true; }
    }
}
