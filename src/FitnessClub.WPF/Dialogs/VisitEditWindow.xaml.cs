using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using FitnessClub.WPF.Common;

namespace FitnessClub.WPF.Dialogs;

public partial class VisitEditWindow : Window
{
    public VisitEditWindow()
    {
        InitializeComponent();
        CbClient.ItemsSource = Db.Query(
            "SELECT ClientID, LastName + N' ' + FirstName + N' ' + ISNULL(MiddleName, N'') AS FullName FROM fitness.Clients ORDER BY LastName").DefaultView;
        CbClass.ItemsSource = Db.Query(@"
SELECT ClassID, Weekday, Title + N' (' +
    CASE Weekday WHEN 1 THEN N'Пн' WHEN 2 THEN N'Вт' WHEN 3 THEN N'Ср' WHEN 4 THEN N'Чт'
                 WHEN 5 THEN N'Пт' WHEN 6 THEN N'Сб' ELSE N'Вс' END + N', ' +
    CONVERT(varchar(5), StartTime, 108) + N')' AS Title
FROM fitness.Classes ORDER BY Weekday, StartTime").DefaultView;
    }

    private void CbClass_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        CbDate.ItemsSource = null;
        CbDate.IsEnabled = false;
        TbDateHint.Text = "Сначала выберите занятие";

        var row = CbClass.SelectedItem as DataRowView;
        if (row == null) return;

        var weekday = Convert.ToInt32(row["Weekday"]);
        var table = new DataTable();
        table.Columns.Add("Date", typeof(DateTime));
        table.Columns.Add("Text", typeof(string));

        var date = DateTime.Today;
        var count = 0;
        while (count < 16)
        {
            if (WeekdayOf(date) == weekday)
            {
                table.Rows.Add(date, date.ToString("dd.MM.yyyy") + " (" + WeekdayName(weekday) + ")");
                count++;
            }
            date = date.AddDays(1);
        }

        CbDate.ItemsSource = table.DefaultView;
        CbDate.SelectedIndex = 0;
        CbDate.IsEnabled = true;
        TbDateHint.Text = "Доступны только даты, совпадающие с днём недели занятия";
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (CbClient.SelectedValue == null)
        {
            ShowError("Выберите клиента.");
            return;
        }
        if (CbClass.SelectedValue == null)
        {
            ShowError("Выберите занятие.");
            return;
        }
        if (CbDate.SelectedValue == null)
        {
            ShowError("Выберите дату занятия.");
            return;
        }

        var clientId = Convert.ToInt32(CbClient.SelectedValue);
        var classId = Convert.ToInt32(CbClass.SelectedValue);
        var date = Convert.ToDateTime(CbDate.SelectedValue).Date;
        if (date < DateTime.Today)
        {
            ShowError("Нельзя записаться на прошедшую дату.");
            return;
        }

        var classRow = CbClass.SelectedItem as DataRowView;
        var classWeekday = classRow == null ? 0 : Convert.ToInt32(classRow["Weekday"]);
        if (WeekdayOf(date) != classWeekday)
        {
            ShowError("Дата не совпадает с днём недели занятия.");
            return;
        }

        var duplicate = Convert.ToInt32(Db.Scalar(
            "SELECT COUNT(*) FROM fitness.Visits WHERE ClientID = @client AND ClassID = @class AND VisitDate = @date",
            Db.P("@client", clientId), Db.P("@class", classId), Db.P("@date", date)));
        if (duplicate > 0)
        {
            ShowError("Клиент уже записан на это занятие.");
            return;
        }

        var capacity = Convert.ToInt32(Db.Scalar("SELECT Capacity FROM fitness.Classes WHERE ClassID = @id",
            Db.P("@id", classId)));
        var booked = Convert.ToInt32(Db.Scalar(
            "SELECT COUNT(*) FROM fitness.Visits WHERE ClassID = @class AND VisitDate = @date",
            Db.P("@class", classId), Db.P("@date", date)));
        if (booked >= capacity)
        {
            ShowError("На занятии нет свободных мест.");
            return;
        }

        var membership = Db.Query(@"
SELECT TOP 1 m.MembershipID, m.VisitsLeft, t.VisitsCount
FROM fitness.Memberships m
JOIN fitness.MembershipTypes t ON t.TypeID = m.TypeID
WHERE m.ClientID = @client AND m.StartDate <= @date AND m.EndDate >= @date
ORDER BY m.EndDate DESC", Db.P("@client", clientId), Db.P("@date", date));
        if (membership.Rows.Count == 0)
        {
            ShowError("У клиента нет действующего абонемента на выбранную дату.");
            return;
        }
        var visitsCount = Convert.ToInt32(membership.Rows[0]["VisitsCount"]);
        var visitsLeft = Convert.ToInt32(membership.Rows[0]["VisitsLeft"]);
        if (visitsCount > 0 && visitsLeft <= 0)
        {
            ShowError("У абонемента закончились посещения.");
            return;
        }

        Db.Execute(@"INSERT INTO fitness.Visits (ClientID, ClassID, VisitDate, Attended)
                     VALUES (@client, @class, @date, 0)",
            Db.P("@client", clientId), Db.P("@class", classId), Db.P("@date", date));
        DialogResult = true;
    }

    private static int WeekdayOf(DateTime date) =>
        date.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)date.DayOfWeek;

    private static string WeekdayName(int weekday)
    {
        switch (weekday)
        {
            case 1: return "Пн";
            case 2: return "Вт";
            case 3: return "Ср";
            case 4: return "Чт";
            case 5: return "Пт";
            case 6: return "Сб";
            default: return "Вс";
        }
    }

    private void ShowError(string text)
    {
        TbError.Text = text;
        TbError.Visibility = Visibility.Visible;
    }
}
