using System;
using System.Windows;
using System.Windows.Controls;
using FitnessClub.WPF.Common;

namespace FitnessClub.WPF.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
        Loaded += (s, e) => LoadData();
    }

    private void LoadData()
    {
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        TbClients.Text = Db.Scalar("SELECT COUNT(*) FROM fitness.Clients").ToString();
        TbMemberships.Text = Db.Scalar(
            "SELECT COUNT(*) FROM fitness.Memberships WHERE StartDate <= @today AND EndDate >= @today",
            Db.P("@today", today)).ToString();
        TbClasses.Text = Db.Scalar("SELECT COUNT(*) FROM fitness.Classes").ToString();
        TbVisits.Text = Db.Scalar(
            "SELECT COUNT(*) FROM fitness.Visits WHERE Attended = 1 AND VisitDate >= @start",
            Db.P("@start", monthStart)).ToString();

        GridClasses.ItemsSource = Db.Query(@"
SELECT cl.Title, t.LastName + N' ' + t.FirstName AS TrainerName, cl.Hall,
       CASE cl.Weekday WHEN 1 THEN N'Пн' WHEN 2 THEN N'Вт' WHEN 3 THEN N'Ср'
            WHEN 4 THEN N'Чт' WHEN 5 THEN N'Пт' WHEN 6 THEN N'Сб' ELSE N'Вс' END AS WeekdayName,
       CONVERT(varchar(5), cl.StartTime, 108) AS TimeText,
       cl.Capacity - ISNULL((SELECT COUNT(*) FROM fitness.Visits v WHERE v.ClassID = cl.ClassID AND v.VisitDate >= CAST(GETDATE() AS date)), 0) AS FreePlaces
FROM fitness.Classes cl
JOIN fitness.Trainers t ON t.TrainerID = cl.TrainerID
ORDER BY cl.Weekday, cl.StartTime").DefaultView;

        GridExpiring.ItemsSource = Db.Query(@"
SELECT TOP 5 c.LastName + N' ' + c.FirstName AS ClientName, c.Phone, m.EndDate,
       DATEDIFF(day, CAST(GETDATE() AS date), m.EndDate) AS DaysLeft
FROM fitness.Memberships m
JOIN fitness.Clients c ON c.ClientID = m.ClientID
WHERE m.EndDate >= CAST(GETDATE() AS date) AND m.EndDate <= DATEADD(day, 14, CAST(GETDATE() AS date))
ORDER BY m.EndDate").DefaultView;
    }

    private void BtnOpenSchedule_Click(object sender, RoutedEventArgs e)
    {
        var main = Window.GetWindow(this) as MainWindow;
        if (main == null) return;
        main.NavigateTo("classes", true);
    }
}
