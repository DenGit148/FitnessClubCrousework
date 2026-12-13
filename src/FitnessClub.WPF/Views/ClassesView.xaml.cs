using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FitnessClub.WPF.Common;
using FitnessClub.WPF.Dialogs;

namespace FitnessClub.WPF.Views;

public partial class ClassesView : UserControl
{
    public ClassesView()
    {
        InitializeComponent();
        Loaded += (s, e) =>
        {
            LoadWeekdays();
            if (!Session.IsAdmin)
            {
                BtnAdd.Visibility = Visibility.Collapsed;
                BtnEdit.Visibility = Visibility.Collapsed;
                BtnDelete.Visibility = Visibility.Collapsed;
            }
            LoadData();
        };
    }

    private void LoadWeekdays()
    {
        var table = new DataTable();
        table.Columns.Add("Value", typeof(int));
        table.Columns.Add("Name", typeof(string));
        table.Rows.Add(0, "Все дни");
        table.Rows.Add(1, "Понедельник");
        table.Rows.Add(2, "Вторник");
        table.Rows.Add(3, "Среда");
        table.Rows.Add(4, "Четверг");
        table.Rows.Add(5, "Пятница");
        table.Rows.Add(6, "Суббота");
        table.Rows.Add(7, "Воскресенье");
        CbWeekday.ItemsSource = table.DefaultView;
        CbWeekday.SelectedIndex = 0;
    }

    private void LoadData()
    {
        var weekday = CbWeekday.SelectedValue == null ? 0 : Convert.ToInt32(CbWeekday.SelectedValue);
        var table = Db.Query(@"
SELECT cl.ClassID, cl.Title, t.LastName + N' ' + t.FirstName AS TrainerName, cl.Weekday,
       CASE cl.Weekday WHEN 1 THEN N'Пн' WHEN 2 THEN N'Вт' WHEN 3 THEN N'Ср'
            WHEN 4 THEN N'Чт' WHEN 5 THEN N'Пт' WHEN 6 THEN N'Сб' ELSE N'Вс' END AS WeekdayName,
       CONVERT(varchar(5), cl.StartTime, 108) AS TimeText, cl.DurationMin, cl.Hall, cl.Capacity,
       (SELECT COUNT(*) FROM fitness.Visits v WHERE v.ClassID = cl.ClassID AND v.VisitDate >= CAST(GETDATE() AS date)) AS Booked
FROM fitness.Classes cl
JOIN fitness.Trainers t ON t.TrainerID = cl.TrainerID
WHERE (@weekday = 0 OR cl.Weekday = @weekday)
ORDER BY cl.Weekday, cl.StartTime", Db.P("@weekday", weekday));

        GridClasses.ItemsSource = table.DefaultView;
        TbCount.Text = "Найдено записей: " + table.Rows.Count;
    }

    private void BtnSearch_Click(object sender, RoutedEventArgs e) => LoadData();

    private void BtnReset_Click(object sender, RoutedEventArgs e)
    {
        CbWeekday.SelectedIndex = 0;
        LoadData();
    }

    private void CbWeekday_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded) LoadData();
    }

    private int? SelectedId => GridClasses.SelectedItem is DataRowView row
        ? Convert.ToInt32(row["ClassID"]) : (int?)null;

    private void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ClassEditWindow(null) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) LoadData();
    }

    private void BtnEdit_Click(object sender, RoutedEventArgs e)
    {
        if (!SelectedId.HasValue)
        {
            MessageBox.Show("Выберите занятие в таблице.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var dialog = new ClassEditWindow(SelectedId.Value) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) LoadData();
    }

    private void GridClasses_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Session.IsAdmin && SelectedId.HasValue) BtnEdit_Click(sender, e);
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (!SelectedId.HasValue)
        {
            MessageBox.Show("Выберите занятие в таблице.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var id = SelectedId.Value;
        if (Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM fitness.Visits WHERE ClassID = @id", Db.P("@id", id))) > 0)
        {
            MessageBox.Show("Нельзя удалить занятие, на которое записаны клиенты.", "Фитнес-клуб",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (MessageBox.Show("Удалить выбранное занятие?", "Фитнес-клуб",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        Db.Execute("DELETE FROM fitness.Classes WHERE ClassID = @id", Db.P("@id", id));
        LoadData();
    }
}
