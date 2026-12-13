using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using FitnessClub.WPF.Common;

namespace FitnessClub.WPF.Dialogs;

public partial class MembershipEditWindow : Window
{
    private readonly int? _id;
    private bool _loading;

    public MembershipEditWindow(int? id)
    {
        InitializeComponent();
        _id = id;
        _loading = true;
        LoadLookups();
        DpStart.SelectedDate = DateTime.Today;
        _loading = false;

        if (id.HasValue)
        {
            TbTitle.Text = "Редактирование абонемента";
            LoadData();
        }
        else
        {
            CbType.SelectedIndex = 0;
            ApplyTypeDefaults();
        }
    }

    private void LoadLookups()
    {
        CbClient.ItemsSource = Db.Query(
            "SELECT ClientID, LastName + N' ' + FirstName + N' ' + ISNULL(MiddleName, N'') AS FullName FROM fitness.Clients ORDER BY LastName").DefaultView;
        CbType.ItemsSource = Db.Query(
            "SELECT TypeID, Name, DurationDays, VisitsCount, Price FROM fitness.MembershipTypes ORDER BY Name").DefaultView;
    }

    private void LoadData()
    {
        var table = Db.Query("SELECT * FROM fitness.Memberships WHERE MembershipID = @id", Db.P("@id", _id.Value));
        if (table.Rows.Count == 0) return;
        var row = table.Rows[0];
        _loading = true;
        CbClient.SelectedValue = row["ClientID"];
        CbType.SelectedValue = row["TypeID"];
        DpStart.SelectedDate = Convert.ToDateTime(row["StartDate"]);
        TbVisitsLeft.Text = row["VisitsLeft"].ToString();
        TbAmount.Text = Convert.ToDecimal(row["Amount"]).ToString("0");
        _loading = false;
        UpdateEndDate();
    }

    private void CbType_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_loading) ApplyTypeDefaults();
    }

    private void ApplyTypeDefaults()
    {
        if (CbType.SelectedItem is not DataRowView row) return;
        TbVisitsLeft.Text = row["VisitsCount"].ToString();
        TbAmount.Text = Convert.ToDecimal(row["Price"]).ToString("0");
        UpdateEndDate();
    }

    private void DpStart_SelectedDateChanged(object sender, SelectionChangedEventArgs e) => UpdateEndDate();

    private void UpdateEndDate()
    {
        if (TbEndDate == null || CbType.SelectedItem is not DataRowView row || !DpStart.SelectedDate.HasValue)
            return;
        var days = Convert.ToInt32(row["DurationDays"]);
        TbEndDate.Text = DpStart.SelectedDate.Value.AddDays(days).ToString("dd.MM.yyyy");
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (!(CbClient.SelectedValue is int clientId))
        {
            ShowError("Выберите клиента.");
            return;
        }
        if (!(CbType.SelectedValue is int typeId))
        {
            ShowError("Выберите вид абонемента.");
            return;
        }
        if (!DpStart.SelectedDate.HasValue)
        {
            ShowError("Укажите дату начала.");
            return;
        }
        if (!int.TryParse(TbVisitsLeft.Text.Trim(), out var visits) || visits < 0)
        {
            ShowError("Количество посещений должно быть неотрицательным числом.");
            return;
        }
        if (!decimal.TryParse(TbAmount.Text.Trim(), out var amount) || amount < 0)
        {
            ShowError("Стоимость должна быть неотрицательным числом.");
            return;
        }

        var typeRow = ((DataRowView)CbType.SelectedItem).Row;
        var days = Convert.ToInt32(typeRow["DurationDays"]);
        var start = DpStart.SelectedDate.Value.Date;
        var end = start.AddDays(days);

        if (_id.HasValue)
        {
            Db.Execute(@"UPDATE fitness.Memberships SET ClientID = @client, TypeID = @type, StartDate = @start,
                         EndDate = @end, VisitsLeft = @visits, Amount = @amount WHERE MembershipID = @id",
                Db.P("@client", clientId), Db.P("@type", typeId), Db.P("@start", start),
                Db.P("@end", end), Db.P("@visits", visits), Db.P("@amount", amount), Db.P("@id", _id.Value));
        }
        else
        {
            Db.Execute(@"INSERT INTO fitness.Memberships (ClientID, TypeID, StartDate, EndDate, VisitsLeft, Amount)
                         VALUES (@client, @type, @start, @end, @visits, @amount)",
                Db.P("@client", clientId), Db.P("@type", typeId), Db.P("@start", start),
                Db.P("@end", end), Db.P("@visits", visits), Db.P("@amount", amount));
        }
        DialogResult = true;
    }

    private void ShowError(string text)
    {
        TbError.Text = text;
        TbError.Visibility = Visibility.Visible;
    }
}
