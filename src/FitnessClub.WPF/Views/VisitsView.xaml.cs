using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FitnessClub.WPF.Common;
using FitnessClub.WPF.Dialogs;

namespace FitnessClub.WPF.Views;

public partial class VisitsView : UserControl
{
    public VisitsView()
    {
        InitializeComponent();
        Loaded += (s, e) =>
        {
            DpFrom.SelectedDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            DpTo.SelectedDate = DateTime.Today;
            LoadData();
        };
    }

    private void LoadData()
    {
        var from = DpFrom.SelectedDate ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var to = DpTo.SelectedDate ?? DateTime.Today;
        if (from > to)
        {
            MessageBox.Show("Дата начала больше даты окончания.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var table = Db.Query(@"
SELECT v.VisitID, v.VisitDate, c.LastName + N' ' + c.FirstName AS ClientName,
       cl.Title AS ClassTitle, t.LastName + N' ' + t.FirstName AS TrainerName,
       CASE WHEN v.Attended = 1 THEN N'Был' ELSE N'Не был' END AS AttendText
FROM fitness.Visits v
JOIN fitness.Clients c ON c.ClientID = v.ClientID
JOIN fitness.Classes cl ON cl.ClassID = v.ClassID
JOIN fitness.Trainers t ON t.TrainerID = cl.TrainerID
WHERE v.VisitDate >= @from AND v.VisitDate <= @to
  AND (@search = N'' OR c.LastName + N' ' + c.FirstName + N' ' + ISNULL(c.MiddleName, N'') LIKE @search)
ORDER BY v.VisitDate, v.VisitID",
            Db.P("@from", from.Date), Db.P("@to", to.Date),
            Db.P("@search", "%" + TbSearch.Text.Trim() + "%"));

        GridVisits.ItemsSource = table.DefaultView;
        TbCount.Text = "Найдено записей: " + table.Rows.Count;
    }

    private void BtnSearch_Click(object sender, RoutedEventArgs e) => LoadData();

    private void BtnReset_Click(object sender, RoutedEventArgs e)
    {
        DpFrom.SelectedDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        DpTo.SelectedDate = DateTime.Today;
        TbSearch.Text = "";
        LoadData();
    }

    private void TbSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) LoadData();
    }

    private DataRowView SelectedRow => GridVisits.SelectedItem as DataRowView;

    private void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new VisitEditWindow { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) LoadData();
    }

    private void BtnAttend_Click(object sender, RoutedEventArgs e)
    {
        var row = SelectedRow;
        if (row == null)
        {
            MessageBox.Show("Выберите запись в таблице.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var visitId = Convert.ToInt32(row["VisitID"]);
        var visitTable = Db.Query("SELECT * FROM fitness.Visits WHERE VisitID = @id", Db.P("@id", visitId));
        if (visitTable.Rows.Count == 0) return;
        var visit = visitTable.Rows[0];
        var clientId = Convert.ToInt32(visit["ClientID"]);
        var visitDate = Convert.ToDateTime(visit["VisitDate"]);
        var attended = Convert.ToBoolean(visit["Attended"]);

        if (attended)
        {
            MessageBox.Show("Посещение уже отмечено.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var membership = Db.Query(@"
SELECT TOP 1 MembershipID, VisitsLeft FROM fitness.Memberships
WHERE ClientID = @client AND StartDate <= @date AND EndDate >= @date
ORDER BY EndDate DESC", Db.P("@client", clientId), Db.P("@date", visitDate));
        if (membership.Rows.Count == 0)
        {
            MessageBox.Show("У клиента нет действующего абонемента на эту дату.", "Фитнес-клуб",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var membershipId = Convert.ToInt32(membership.Rows[0]["MembershipID"]);
        var visitsLeft = Convert.ToInt32(membership.Rows[0]["VisitsLeft"]);
        if (visitsLeft > 0)
            Db.Execute("UPDATE fitness.Memberships SET VisitsLeft = VisitsLeft - 1 WHERE MembershipID = @id",
                Db.P("@id", membershipId));

        Db.Execute("UPDATE fitness.Visits SET Attended = 1 WHERE VisitID = @id", Db.P("@id", visitId));
        LoadData();
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        var row = SelectedRow;
        if (row == null)
        {
            MessageBox.Show("Выберите запись в таблице.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (MessageBox.Show("Удалить запись о посещении?", "Фитнес-клуб",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        Db.Execute("DELETE FROM fitness.Visits WHERE VisitID = @id", Db.P("@id", Convert.ToInt32(row["VisitID"])));
        LoadData();
    }
}
