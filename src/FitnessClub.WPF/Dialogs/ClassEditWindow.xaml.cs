using System;
using System.Data;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using FitnessClub.WPF.Common;

namespace FitnessClub.WPF.Dialogs;

public partial class ClassEditWindow : Window
{
    private readonly int? _id;

    public ClassEditWindow(int? id)
    {
        InitializeComponent();
        _id = id;
        LoadLookups();
        TbDuration.Text = "60";
        TbCapacity.Text = "15";
        TbTime.Text = "18:00";
        if (id.HasValue)
        {
            TbTitle.Text = "Редактирование занятия";
            LoadData();
        }
    }

    private void LoadLookups()
    {
        CbTrainer.ItemsSource = Db.Query(
            "SELECT TrainerID, LastName + N' ' + FirstName + N' ' + ISNULL(MiddleName, N'') AS FullName FROM fitness.Trainers WHERE IsActive = 1 ORDER BY LastName").DefaultView;

        var days = new DataTable();
        days.Columns.Add("Value", typeof(int));
        days.Columns.Add("Name", typeof(string));
        days.Rows.Add(1, "Понедельник");
        days.Rows.Add(2, "Вторник");
        days.Rows.Add(3, "Среда");
        days.Rows.Add(4, "Четверг");
        days.Rows.Add(5, "Пятница");
        days.Rows.Add(6, "Суббота");
        days.Rows.Add(7, "Воскресенье");
        CbWeekday.ItemsSource = days.DefaultView;
        CbWeekday.SelectedIndex = 0;
    }

    private void LoadData()
    {
        var table = Db.Query("SELECT * FROM fitness.Classes WHERE ClassID = @id", Db.P("@id", _id.Value));
        if (table.Rows.Count == 0) return;
        var row = table.Rows[0];
        TbTitle2.Text = row["Title"].ToString();
        CbTrainer.SelectedValue = row["TrainerID"];
        CbWeekday.SelectedValue = Convert.ToInt32(row["Weekday"]);
        TbTime.Text = ((TimeSpan)row["StartTime"]).ToString(@"hh\:mm");
        TbDuration.Text = row["DurationMin"].ToString();
        TbHall.Text = row["Hall"].ToString();
        TbCapacity.Text = row["Capacity"].ToString();
        TbDescription.Text = row["Description"].ToString();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        var title = TbTitle2.Text.Trim();
        if (title.Length == 0)
        {
            ShowError("Укажите название занятия.");
            return;
        }
        if (CbTrainer.SelectedValue == null)
        {
            ShowError("Выберите тренера.");
            return;
        }
        if (CbWeekday.SelectedValue == null)
        {
            ShowError("Выберите день недели.");
            return;
        }
        if (!Regex.IsMatch(TbTime.Text.Trim(), @"^\d{2}:\d{2}$") || !TimeSpan.TryParse(TbTime.Text.Trim(), out var time))
        {
            ShowError("Укажите время в формате ЧЧ:ММ.");
            return;
        }
        if (!int.TryParse(TbDuration.Text.Trim(), out var duration) || duration < 15 || duration > 180)
        {
            ShowError("Длительность должна быть от 15 до 180 минут.");
            return;
        }
        var hall = TbHall.Text.Trim();
        if (hall.Length == 0)
        {
            ShowError("Укажите зал.");
            return;
        }
        if (!int.TryParse(TbCapacity.Text.Trim(), out var capacity) || capacity <= 0)
        {
            ShowError("Количество мест должно быть положительным числом.");
            return;
        }

        var trainerId = Convert.ToInt32(CbTrainer.SelectedValue);
        var weekday = Convert.ToInt32(CbWeekday.SelectedValue);
        var description = string.IsNullOrWhiteSpace(TbDescription.Text) ? null : TbDescription.Text.Trim();

        if (_id.HasValue)
        {
            Db.Execute(@"UPDATE fitness.Classes SET Title = @title, TrainerID = @trainer, Weekday = @weekday,
                         StartTime = @time, DurationMin = @duration, Hall = @hall, Capacity = @capacity, Description = @desc
                         WHERE ClassID = @id",
                Db.P("@title", title), Db.P("@trainer", trainerId), Db.P("@weekday", weekday),
                Db.P("@time", time), Db.P("@duration", duration), Db.P("@hall", hall),
                Db.P("@capacity", capacity), Db.P("@desc", description), Db.P("@id", _id.Value));
        }
        else
        {
            Db.Execute(@"INSERT INTO fitness.Classes (Title, TrainerID, Weekday, StartTime, DurationMin, Hall, Capacity, Description)
                         VALUES (@title, @trainer, @weekday, @time, @duration, @hall, @capacity, @desc)",
                Db.P("@title", title), Db.P("@trainer", trainerId), Db.P("@weekday", weekday),
                Db.P("@time", time), Db.P("@duration", duration), Db.P("@hall", hall),
                Db.P("@capacity", capacity), Db.P("@desc", description));
        }
        DialogResult = true;
    }

    private void ShowError(string text)
    {
        TbError.Text = text;
        TbError.Visibility = Visibility.Visible;
    }
}
