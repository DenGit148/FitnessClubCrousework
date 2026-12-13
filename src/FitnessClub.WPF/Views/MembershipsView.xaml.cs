using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FitnessClub.WPF.Common;
using FitnessClub.WPF.Dialogs;

namespace FitnessClub.WPF.Views;

public partial class MembershipsView : UserControl
{
    public MembershipsView()
    {
        InitializeComponent();
        Loaded += (s, e) =>
        {
            LoadStatuses();
            if (!Session.IsAdmin)
            {
                BtnAdd.Visibility = Visibility.Collapsed;
                BtnEdit.Visibility = Visibility.Collapsed;
                BtnDelete.Visibility = Visibility.Collapsed;
            }
            LoadData();
        };
    }

    private void LoadStatuses()
    {
        var table = new DataTable();
        table.Columns.Add("Value", typeof(string));
        table.Columns.Add("Name", typeof(string));
        table.Rows.Add("all", "Все абонементы");
        table.Rows.Add("active", "Действующие");
        table.Rows.Add("expired", "Истекшие");
        CbStatus.ItemsSource = table.DefaultView;
        CbStatus.SelectedIndex = 0;
    }

    private void LoadData()
    {
        var search = TbSearch == null ? "" : TbSearch.Text.Trim();
        var status = CbStatus.SelectedValue == null ? "all" : CbStatus.SelectedValue.ToString();

        var table = Db.Query(@"
SELECT m.MembershipID, c.LastName + N' ' + c.FirstName + N' ' + ISNULL(c.MiddleName, N'') AS ClientName,
       t.Name AS TypeName, m.StartDate, m.EndDate, m.VisitsLeft, m.Amount, m.ClientID, m.TypeID,
       CASE WHEN m.StartDate > CAST(GETDATE() AS date) THEN N'Не начался'
            WHEN m.EndDate < CAST(GETDATE() AS date) THEN N'Истек'
            ELSE N'Действует' END AS Status
FROM fitness.Memberships m
JOIN fitness.Clients c ON c.ClientID = m.ClientID
JOIN fitness.MembershipTypes t ON t.TypeID = m.TypeID
WHERE (@search = N'' OR c.LastName + N' ' + c.FirstName + N' ' + ISNULL(c.MiddleName, N'') LIKE @search)
  AND (@status = 'all'
       OR (@status = 'active' AND m.StartDate <= CAST(GETDATE() AS date) AND m.EndDate >= CAST(GETDATE() AS date))
       OR (@status = 'expired' AND m.EndDate < CAST(GETDATE() AS date)))
ORDER BY m.StartDate DESC, c.LastName",
            Db.P("@search", "%" + search + "%"), Db.P("@status", status));

        GridMemberships.ItemsSource = table.DefaultView;
        TbCount.Text = "Найдено записей: " + table.Rows.Count;
    }

    private void BtnSearch_Click(object sender, RoutedEventArgs e) => LoadData();

    private void BtnReset_Click(object sender, RoutedEventArgs e)
    {
        TbSearch.Text = "";
        CbStatus.SelectedIndex = 0;
        LoadData();
    }

    private void TbSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) LoadData();
    }

    private void CbStatus_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded) LoadData();
    }

    private int? SelectedId => GridMemberships.SelectedItem is DataRowView row
        ? Convert.ToInt32(row["MembershipID"]) : (int?)null;

    private void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new MembershipEditWindow(null) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) LoadData();
    }

    private void BtnEdit_Click(object sender, RoutedEventArgs e)
    {
        if (!SelectedId.HasValue)
        {
            MessageBox.Show("Выберите абонемент в таблице.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var dialog = new MembershipEditWindow(SelectedId.Value) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) LoadData();
    }

    private void GridMemberships_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Session.IsAdmin && SelectedId.HasValue) BtnEdit_Click(sender, e);
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (!SelectedId.HasValue)
        {
            MessageBox.Show("Выберите абонемент в таблице.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (MessageBox.Show("Удалить выбранный абонемент?", "Фитнес-клуб",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        Db.Execute("DELETE FROM fitness.Memberships WHERE MembershipID = @id", Db.P("@id", SelectedId.Value));
        LoadData();
    }
}
