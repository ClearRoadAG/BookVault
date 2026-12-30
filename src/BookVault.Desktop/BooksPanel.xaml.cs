using BookVault.Application;
using BookVault.Domain;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Figure=BookVault.Application.Figure;
using System.Windows.Automation;
using System.Globalization;
using System.Text.Json;
using static BookVault.Application.Work;
namespace BookVault.Desktop;

public partial class BooksPanel : UserControl
{
    readonly IBooks service;
    readonly Guid company;
    readonly string name;
    Books data=new("",[]);
    readonly Dictionary<string,Control> inputs=new();
    DataGrid? lines;
    bool initialised;
    Statement shown;
    public sealed class Line
    {
        public string Description {get;set;}="";
        public string Account {get;set;}="";
        public string Quantity {get;set;}="1";
        public string Price {get;set;}="";
        public string Discount {get;set;}="0";
        public string Taxes {get;set;}="";
        public bool Inclusive {get;set;}
    }
    public BooksPanel(IBooks service,Guid company,PageViewModel page,string name)
    {
        InitializeComponent();
        this.service=service; this.company=company; this.name=name;
        Title.Text=page.Title; Description.Text=page.Description;
        Start.SelectedDate=new DateTime(DateTime.Today.Year,1,1);
        End.SelectedDate=DateTime.Today;
        View.ItemsSource=Enum.GetValues<Statement>();
        View.SelectedItem=page.Title switch {"Customers"=>Statement.Customers,"Vendors"=>Statement.Vendors,
            "Reports"=>Statement.TrialBalance,"Accounting"=>Statement.Chart,_=>Statement.History};
        Kind.ItemsSource=Enum.GetValues<Work>();
        Kind.SelectedItem=page.Title switch {"Customers"=>Customer,"Vendors"=>Vendor,"Purchases"=>Bill,"Sales"=>Invoice,_=>Account};
        if(page.Title=="Reports") Fields.Visibility=Tools.Visibility=Visibility.Collapsed;
        Loaded+=Run;
    }
    async void Run(object sender,RoutedEventArgs args)=>await Refresh(null);
    async Task Refresh(Command? command)
    {
        IsEnabled=false;
        try
        {
            var from=DateOnly.FromDateTime(Start.SelectedDate??DateTime.MinValue);
            var to=DateOnly.FromDateTime(End.SelectedDate??DateTime.MaxValue);
            if(from>to) throw new ArgumentException("Check period.");
            var report=(Statement)View.SelectedItem;
            var code=report is Statement.PartyStatement or Statement.AccountTransactions?Code.Text.Trim():"";
            if(code=="" && report is Statement.PartyStatement or Statement.AccountTransactions)
                throw new ArgumentException("Enter an account or party number beside the dates.");
            data=await service.Book(company,data.Revision,command);
            var snapshot=data;
            var rows=await Task.Run(()=>snapshot.Report(report,from,to,code));
            data=snapshot;
            shown=report;
            Caption.Text=$"{name} · {data.Currency} · {shown} {code} · {from:yyyy-MM-dd} to {to:yyyy-MM-dd}";
            Grid.ItemsSource=rows;
            Search.Clear();
            Status.Text=$"Synthetic books · Revision {data.Revision} · {rows.Length} rows";
            Notice.Text=command==null?"":$"Saved {command.Action} {command.Number}";
            if(command!=null || inputs.Count==0 || !initialised) Render(null);
            initialised=true;
        }
        catch(Exception ex) { Error(ex); }
        finally { IsEnabled=true; }
    }
    void Error(Exception ex)=>Status.Text=Notice.Text=ex is ArgumentException or FormatException or OverflowException?
        ex.Message:"Unable to complete operation. Check permissions, session and file access. Refresh before retrying.";
    void Filter(object sender,TextChangedEventArgs e)
    {
        var text=Search.Text.Trim();
        Grid.Items.Filter=x=>x.ToString()?.Contains(text,StringComparison.OrdinalIgnoreCase)==true;
    }
    void Inspect(object sender,SelectionChangedEventArgs args)
    {
        if(Grid.SelectedItem is not Figure r) { Details.Clear(); return; }
        Code.Text=r.Code;
        var selected=data.Events.Where(e=>r.Source!=""?
            (r.Document!="" && e.Document==r.Document || e.Input.Number==r.Source && e.Input.Action is not (Account or Customer or Vendor or Tax)):
            e.Input.Number==r.Code && e.Input.Action is Account or Customer or Vendor);
        Details.Text=string.Join(Environment.NewLine,selected.Select(e=>JsonSerializer.Serialize(e,new JsonSerializerOptions{
            WriteIndented=true,Converters={new System.Text.Json.Serialization.JsonStringEnumConverter()}})));
    }
    void Form(object sender,RoutedEventArgs args)=>Render(null);
    void Edit(object sender,RoutedEventArgs args)
    {
        if(Grid.SelectedItem is not Figure r || Kind.SelectedItem is not Work op) return;
        var selected=data.Masters(op).FirstOrDefault(x=>x.Number==r.Code);
        if(op is Account or Customer or Vendor && selected!=null) Render(selected);
        else if(op is Approve or Post) ((TextBox)inputs["Number"]).Text=r.Document;
        else if(inputs.TryGetValue("Reference",out var box)) ((TextBox)box).Text=op==Reverse?r.Source:r.Document;
    }
    void Render(Command? c)
    {
        if(Kind.SelectedItem is not Work op) return;
        Fields.Children.Clear(); inputs.Clear(); lines=null;
        void Add(string key,Control control,string? label=null)
        {
            inputs[key]=control; control.MinWidth=145;
            AutomationProperties.SetName(control,label??key);
            var stack=new StackPanel{Margin=new Thickness(0,0,10,8)};
            stack.Children.Add(new TextBlock{Text=label??key});
            stack.Children.Add(control);
            Fields.Children.Add(stack);
        }
        void Box(string key,string? label=null,string? value=null)=>Add(key,new TextBox{Text=value??typeof(Command).GetProperty(key)?.GetValue(c??new Command(op,"",default))?.ToString()??"",MaxWidth=260},label);
        void Choice(string key,string[] choices,string? value=null)=>Add(key,new ComboBox{ItemsSource=choices,SelectedItem=value??choices.FirstOrDefault()});
        Box("Number",op is Approve or Post?"Document number":"Number");
        Add("Date",new DatePicker{SelectedDate=DateTime.Today},op==Close?"Close through":"Date");
        if(op is Account or Customer or Vendor or Reverse or Journal or Opening) Box("Name",op is Reverse or Journal or Opening?"Reason / memo":"Name");
        if(op==Account)
        {
            Choice("Class",["Asset","Liability","Equity","Income","Expense"],c?.Class);
            Box("Subtype"); Box("Parent");
        }
        if(op is Customer or Vendor)
        {
            Box("Contacts","Contacts (separate with ;)"); Box("Billing"); Box("ShippingOrPayment",op==Customer?"Shipping":"Payment address");
            Box("Registration","Tax registration"); Box("Terms","Terms in days");
            if(op==Customer) Box("Limit","Credit limit (0 unlimited)",(c?.Limit??0).ToString(CultureInfo.InvariantCulture));
        }
        if(op is Account or Customer or Vendor) Add("Inactive",new CheckBox{IsChecked=c?.Inactive??false});
        if(op==Tax) Choice("Class",["GST","HST","PST"]);
        if(op is Invoice or Bill)
        {
            var parties=data.Masters(op==Invoice?Customer:Vendor).Where(p=>!p.Inactive).ToArray();
            Choice("Party",parties.Select(p=>p.Number).ToArray());
            var due=new DatePicker();
            Add("Due",due);
            void Terms()=>due.SelectedDate=((DatePicker)inputs["Date"]).SelectedDate?.AddDays(parties.FirstOrDefault(p=>p.Number==TextOf("Party"))?.Terms??0);
            ((ComboBox)inputs["Party"]).SelectionChanged+=(_,_)=>Terms();
            ((DatePicker)inputs["Date"]).SelectedDateChanged+=(_,_)=>Terms();
            Terms();
        }
        if(op is Bill or Payment or Credit or Reverse) Box("Reference",op==Bill?"Vendor reference":op==Reverse?"Original number":"Document number");
        if(op is Payment or Opening or Journal or Tax or Invoice or Bill) Box("Account",op switch{
            Tax=>"Tax payable",Payment=>"Bank",Invoice=>"Receivables",Bill=>"Payables",_=>"Debit (+) / credit (-)"});
        if(op is Tax or Opening or Journal) Box("Offset",op==Tax?"Input tax / expense":"Offset");
        if(op is Tax or Payment or Credit or Journal or Opening) Box("Amount",op==Tax?"Rate (%)":"Amount");
        if(op is Invoice or Bill)
        {
            lines=new DataGrid{HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,ItemsSource=new System.Collections.ObjectModel.ObservableCollection<Line>{new()},Height=155,Width=Math.Clamp(ActualWidth-90,300,760)};
            Add("Lines",lines,"Lines · discount in currency · comma-separated tax codes or blank for exempt");
        }
    }
    string TextOf(string key)=>inputs.GetValueOrDefault(key) switch{TextBox t=>t.Text.Trim(),ComboBox b=>b.SelectedItem?.ToString()??"",_=>""};
    static decimal Number(string value)=>value.StartsWith('-')?-ReferenceAmount.Parse(value[1..]):ReferenceAmount.Parse(value);
    async void Save(object sender,RoutedEventArgs args)
    {
        try
        {
            DateOnly Date(string key)=>inputs.GetValueOrDefault(key) is DatePicker p?DateOnly.FromDateTime(p.SelectedDate??throw new ArgumentException("Enter "+key)):default;
            decimal Amount(string key)=>inputs.ContainsKey(key)?Number(TextOf(key)):0;
            lines?.CommitEdit(); lines?.CommitEdit();
            var c=new Command((Work)Kind.SelectedItem,TextOf("Number"),Date("Date"),TextOf("Name"),TextOf("Class"),TextOf("Subtype"),TextOf("Parent"),
                inputs.GetValueOrDefault("Inactive") is CheckBox{IsChecked:true},TextOf("Contacts"),TextOf("Billing"),TextOf("ShippingOrPayment"),
                TextOf("Registration"),inputs.ContainsKey("Terms")?int.Parse(TextOf("Terms")):0,Amount("Limit"),TextOf("Party"),Date("Due"),
                TextOf("Reference"),TextOf("Account"),TextOf("Offset"),Amount("Amount"),
                lines?.ItemsSource.Cast<Line>().Select(l=>new Item(l.Description,l.Account,Number(l.Quantity),Number(l.Price),Number(l.Discount),l.Taxes,l.Inclusive)).ToArray());
            var original=c.Action==Reverse?c.Reference:c.Number;
            var source=data.Events.FirstOrDefault(e=>e.Input.Number==original && e.Legs.Length>0);
            var amount=c.Action is Approve or Post or Reverse?source?.Total:c.Amount;
            var summary=c.Action is Approve or Post or Reverse?$"{source?.Party} · {source?.Input.Date:d} · {amount}":
                c.Action is Account or Customer or Vendor?$"{c.Name} · {(c.Inactive?"Deactivate":"Active")}":
                c.Action is Invoice or Bill?$"{c.Party} · {c.Lines?.Length} lines (draft)":$"{c.Reference} {amount}";
            if(MessageBox.Show($"Confirm {c.Action} {c.Number} for {name}?\n{c.Date:d} · {summary} {data.Currency}\nPosted records cannot be edited.",
                "BookVault",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes) await Refresh(c);
        }
        catch(Exception ex){Error(ex);}
    }
    async void Export(object sender,RoutedEventArgs args)
    {
        try
        {
            var action=(string)((Button)sender).Content;
            var current=await service.Book(company);
            if(!IsLoaded || current.Revision!=data.Revision) throw new ArgumentException("Refresh before export.");
            var selected=Grid.SelectedItem as Figure;
            var snapshot=data;
            var caption=Caption.Text;
            var rows=(Figure[])Grid.ItemsSource;
            var content=await Task.Run(()=>action.Contains("invoice",StringComparison.OrdinalIgnoreCase)?
                Output.Invoice(snapshot,name,selected?.Document):Output.Rows(caption,rows,action=="CSV"));
            if(!IsLoaded) return;
            if(action=="Print invoice")
            {
                var dialog=new PrintDialog();
                if(dialog.ShowDialog()==true)
                {
                    var doc=new FlowDocument(new Paragraph(new Run(content))){PageWidth=dialog.PrintableAreaWidth,ColumnWidth=dialog.PrintableAreaWidth};
                    dialog.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator,"Invoice");
                }
                return;
            }
            var save=new Microsoft.Win32.SaveFileDialog{Filter=action=="CSV"?"CSV|*.csv":"PDF|*.pdf"};
            if(save.ShowDialog()==true)
            {
                var path=save.FileName;
                var bytes=await Task.Run(()=>action=="CSV"?System.Text.Encoding.UTF8.GetBytes(content):Output.Pdf(content));
                await System.IO.File.WriteAllBytesAsync(path,bytes);
            }
        }
        catch(Exception ex){Error(ex);}
    }
}
