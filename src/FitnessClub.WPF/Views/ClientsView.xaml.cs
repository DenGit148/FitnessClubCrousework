using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FitnessClub.WPF.Common;
using FitnessClub.WPF.Dialogs;

namespace FitnessClub.WPF.Views;

public partial class ClientsView : UserControl
{
    public ClientsView()
    {
        InitializeComponent();
        Loaded += (s, e) =>
        {
            LoadTypes();
            if (!Session.IsAdmin)
            {
                BtnAdd.Visibility = Visibility.Collapsed;
                BtnEdit.Visibility = Visibility.Collapsed;
                BtnDelete.Visibility = Visibility.Collapsed;
            }
            LoadData();
        };
    }

    private void LoadTypes()
    {
        CbType.ItemsSource = Db.Query(@"
SELECT * FROM (
    SELECT 0 AS TypeID, N'Все виды абонементов' AS Name
    UNION ALL
    SELECT TypeID, Name FROM fitness.MembershipTypes
) x
ORDER BY CASE WHEN TypeID = 0 THEN 0 ELSE 1 END, Name").DefaultView;
        CbType.SelectedIndex = 0;
    }

    private void LoadData()
    {
        var search = TbSearch == null ? "" : TbSearch.Text.Trim();
        var typeId = CbType.SelectedValue == null ? 0 : Convert.ToInt32(CbType.SelectedValue);

        var table = Db.Query(@"
SELECT c.ClientID,
       c.LastName + N' ' + c.FirstName + N' ' + ISNULL(c.MiddleName, N'') AS FullName,
       c.Phone, c.BirthDate,
       m.TypeName, m.EndDate, m.VisitsLeft
FROM fitness.Clients c
OUTER APPLY (
    SELECT TOP 1 t.Name AS TypeName, mm.EndDate, mm.VisitsLeft
    FROM fitness.Memberships mm
    JOIN fitness.MembershipTypes t ON t.TypeID = mm.TypeID
    WHERE mm.ClientID = c.ClientID AND mm.StartDate <= CAST(GETDATE() AS date) AND mm.EndDate >= CAST(GETDATE() AS date)
    ORDER BY mm.EndDate DESC
) m
WHERE (@search = N'' OR c.LastName + N' ' + c.FirstName + N' ' + ISNULL(c.MiddleName, N'') LIKE @search OR c.Phone LIKE @search)
  AND (@type = 0 OR EXISTS (
      SELECT 1 FROM fitness.Memberships mm2
      WHERE mm2.ClientID = c.ClientID AND mm2.TypeID = @type
        AND mm2.StartDate <= CAST(GETDATE() AS date) AND mm2.EndDate >= CAST(GETDATE() AS date)))
ORDER BY c.LastName, c.FirstName",
            Db.P("@search", "%" + search + "%"), Db.P("@type", typeId));

        table.Columns.Add("MembershipName", typeof(string));
        foreach (DataRow row in table.Rows)
            row["MembershipName"] = row["TypeName"] == DBNull.Value ? "Нет абонемента" : row["TypeName"];

        GridClients.ItemsSource = table.DefaultView;
        TbCount.Text = "Найдено записей: " + table.Rows.Count;
    }

    private void BtnSearch_Click(object sender, RoutedEventArgs e) => LoadData();

    private void BtnReset_Click(object sender, RoutedEventArgs e)
    {
        TbSearch.Text = "";
        CbType.SelectedIndex = 0;
        LoadData();
    }

    private void TbSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) LoadData();
    }

    private void CbType_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded) LoadData();
    }

    private int? SelectedId => GridClients.SelectedItem is DataRowView row
        ? Convert.ToInt32(row["ClientID"]) : (int?)null;

    private void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ClientEditWindow(null) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) LoadData();
    }

    private void BtnEdit_Click(object sender, RoutedEventArgs e)
    {
        if (!SelectedId.HasValue)
        {
            MessageBox.Show("Выберите клиента в таблице.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var dialog = new ClientEditWindow(SelectedId.Value) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) LoadData();
    }

    private void GridClients_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Session.IsAdmin && SelectedId.HasValue) BtnEdit_Click(sender, e);
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (!SelectedId.HasValue)
        {
            MessageBox.Show("Выберите клиента в таблице.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var id = SelectedId.Value;
        var linked = Convert.ToInt32(Db.Scalar(
            "SELECT (SELECT COUNT(*) FROM fitness.Memberships WHERE ClientID = @id) + (SELECT COUNT(*) FROM fitness.Visits WHERE ClientID = @id)",
            Db.P("@id", id)));
        if (linked > 0)
        {
            MessageBox.Show("Нельзя удалить клиента, у которого есть абонементы или посещения.", "Фитнес-клуб",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (MessageBox.Show("Удалить выбранного клиента?", "Фитнес-клуб",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        try
        {
            Db.Execute("DELETE FROM fitness.Clients WHERE ClientID = @id", Db.P("@id", id));
            LoadData();
        }
        catch (SqlException)
        {
            MessageBox.Show("Не удалось удалить запись.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
