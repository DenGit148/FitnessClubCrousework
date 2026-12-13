using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using FitnessClub.WPF.Common;

namespace FitnessClub.WPF.Views;

public partial class ReportsView : UserControl
{
    public ReportsView()
    {
        InitializeComponent();
        Loaded += (s, e) =>
        {
            DpFrom.SelectedDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            DpTo.SelectedDate = DateTime.Today;
            BuildAttendance();
            LoadExpiring();
        };
    }

    private void BtnBuild_Click(object sender, RoutedEventArgs e) => BuildAttendance();

    private void BuildAttendance()
    {
        var from = DpFrom.SelectedDate ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var to = DpTo.SelectedDate ?? DateTime.Today;
        if (from > to)
        {
            MessageBox.Show("Дата начала больше даты окончания.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var table = Db.Query(@"
SELECT v.VisitDate, c.LastName + N' ' + c.FirstName AS ClientName, c.ClientID,
       cl.Title AS ClassTitle, t.LastName + N' ' + t.FirstName AS TrainerName,
       CASE WHEN v.Attended = 1 THEN N'Был' ELSE N'Не был' END AS AttendText,
       v.Attended
FROM fitness.Visits v
JOIN fitness.Clients c ON c.ClientID = v.ClientID
JOIN fitness.Classes cl ON cl.ClassID = v.ClassID
JOIN fitness.Trainers t ON t.TrainerID = cl.TrainerID
WHERE v.VisitDate >= @from AND v.VisitDate <= @to
ORDER BY v.VisitDate, v.VisitID", Db.P("@from", from.Date), Db.P("@to", to.Date));

        var attended = 0;
        var clients = new System.Collections.Generic.HashSet<int>();
        foreach (DataRow row in table.Rows)
        {
            if (Convert.ToBoolean(row["Attended"])) attended++;
            clients.Add(Convert.ToInt32(row["ClientID"]));
        }

        TbTotal.Text = table.Rows.Count.ToString();
        TbAttended.Text = attended.ToString();
        TbMissed.Text = (table.Rows.Count - attended).ToString();
        TbClients.Text = clients.Count.ToString();
        GridReport.ItemsSource = table.DefaultView;
    }

    private void BtnExpiring_Click(object sender, RoutedEventArgs e) => LoadExpiring();

    private void LoadExpiring()
    {
        if (!int.TryParse(TbDays.Text.Trim(), out var days) || days < 1 || days > 365)
        {
            MessageBox.Show("Период должен быть от 1 до 365 дней.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var table = Db.Query(@"
SELECT c.LastName + N' ' + c.FirstName AS ClientName, c.Phone, t.Name AS TypeName, m.EndDate,
       DATEDIFF(day, CAST(GETDATE() AS date), m.EndDate) AS DaysLeft, m.VisitsLeft
FROM fitness.Memberships m
JOIN fitness.Clients c ON c.ClientID = m.ClientID
JOIN fitness.MembershipTypes t ON t.TypeID = m.TypeID
WHERE m.EndDate >= CAST(GETDATE() AS date)
  AND m.EndDate <= DATEADD(day, @days, CAST(GETDATE() AS date))
ORDER BY m.EndDate", Db.P("@days", days));

        GridExpiring.ItemsSource = table.DefaultView;
    }
}
