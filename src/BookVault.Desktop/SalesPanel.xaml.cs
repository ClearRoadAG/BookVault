using BookVault.Application;
using BookVault.Domain;
using System.Windows;
using System.Windows.Controls;

namespace BookVault.Desktop;

internal sealed class SalesViewModel(IReferenceSales service, Guid company, bool manager, bool clerk)
{
    public bool Manager => manager;
    public bool Clerk => clerk;
    public int Revision { get; set; }
    public async Task<SalesSnapshot> Apply(string run, SalesStep step, string id, string amount, string detail)
    {
        decimal Value() => ReferenceAmount.Parse(amount);
        SalesRequest request = step switch
        {
            SalesStep.Open => new(step, Detail: detail),
            SalesStep.Draft or SalesStep.Receive => new(step,id,Value()),
            SalesStep.Match => new(step,id,Value(),detail),
            SalesStep.Reverse => new(step,id,0,detail),
            _ => new(step)
        };
        var state = await service.Sales(company,run,Revision,request);
        Revision = state.Revision;
        return state;
    }
}

public partial class SalesPanel : UserControl
{
    public SalesPanel(IReferenceSales service, Guid company, bool manager, bool clerk)
    {
        InitializeComponent();
        DataContext = new SalesViewModel(service,company,manager,clerk);
    }
    private void ResetRun(object sender, TextChangedEventArgs e)
    {
        if (DataContext is not SalesViewModel model) return;
        model.Revision = 0;
        Notice.Text = Summary.Text = History.Text = "";
    }
    private async void Execute(object sender, RoutedEventArgs e)
    {
        IsEnabled = false;
        try
        {
            var step = Enum.Parse<SalesStep>((string)((Button)sender).Content);
            var s = await ((SalesViewModel)DataContext).Apply(RunId.Text,step,Reference.Text,Amount.Text,step == SalesStep.Open ? Accounts.Text : Detail.Text);
            if (s.History.FirstOrDefault()?.Request.Detail is { } accounts)
                Accounts.Text = accounts == "" ? "Bank,AR,Revenue" : accounts;
            Notice.Text = s.Revision == 0 ? "No run found." : s.Exceptions.Length == 0 ? $"Revision {s.Revision}" : string.Join(" · ",s.Exceptions);
            Summary.Text = $"{s.Invoice ?? "Unissued"} · {s.Currency}   Bank {s.Bank}   Revenue {s.Revenue}   AR {s.Receivable}   Statement due {s.StatementDue}   Matches {s.Matches}   Difference {s.Difference?.ToString() ?? "—"}";
            History.Text = string.Join(Environment.NewLine,s.History.Reverse().Select(x =>
                $"{DateTimeOffset.FromUnixTimeSeconds(x.At):u} {x.Request.Step} {x.Request.Reference} {x.Request.Amount} {x.Request.Detail}  " +
                (x.Value > 0 ? $"Dr {x.Debit} / Cr {x.Credit} {x.Value}  " : "") + x.Actor));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException or OverflowException or StorageException)
        {
            Notice.Text = ex is FormatException or OverflowException ? "Check amount and decimal point." : ex.Message;
            Summary.Text = History.Text = "";
        }
        finally { IsEnabled = true; }
    }
}
