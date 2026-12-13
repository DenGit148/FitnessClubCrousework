using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FitnessClub.WPF.Common;
using FitnessClub.WPF.Dialogs;

namespace FitnessClub.WPF.Views;

public partial class TrainersView : UserControl
{
    public TrainersView()
    {
        InitializeComponent();
        Loaded += (s, e) =>
        {
            if (!Session.IsAdmin)
            {
                BtnAdd.Visibility = Visibility.Collapsed;
                BtnEdit.Visibility = Visibility.Collapsed;
                BtnDelete.Visibility = Visibility.Collapsed;
            }
            LoadData();
        };
    }

    private void LoadData()
    {
        var search = TbSearch == null ? "" : TbSearch.Text.Trim();
        var table = Db.Query(@"
SELECT TrainerID, LastName + N' ' + FirstName + N' ' + ISNULL(MiddleName, N'') AS FullName,
       Specialization, Phone, CASE WHEN IsActive = 1 THEN N'Да' ELSE N'Нет' END AS ActiveText
FROM fitness.Trainers
WHERE (@search = N'' OR LastName + N' ' + FirstName + N' ' + ISNULL(MiddleName, N'') LIKE @search
       OR Specialization LIKE @search)
ORDER BY LastName", Db.P("@search", "%" + search + "%"));

        GridTrainers.ItemsSource = table.DefaultView;
        TbCount.Text = "Найдено записей: " + table.Rows.Count;
    }

    private void BtnSearch_Click(object sender, RoutedEventArgs e) => LoadData();

    private void BtnReset_Click(object sender, RoutedEventArgs e)
    {
        TbSearch.Text = "";
        LoadData();
    }

    private void TbSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) LoadData();
    }

    private int? SelectedId => GridTrainers.SelectedItem is DataRowView row
        ? Convert.ToInt32(row["TrainerID"]) : (int?)null;

    private void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new TrainerEditWindow(null) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) LoadData();
    }

    private void BtnEdit_Click(object sender, RoutedEventArgs e)
    {
        if (!SelectedId.HasValue)
        {
            MessageBox.Show("Выберите тренера в таблице.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var dialog = new TrainerEditWindow(SelectedId.Value) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) LoadData();
    }

    private void GridTrainers_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Session.IsAdmin && SelectedId.HasValue) BtnEdit_Click(sender, e);
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (!SelectedId.HasValue)
        {
            MessageBox.Show("Выберите тренера в таблице.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var id = SelectedId.Value;
        if (Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM fitness.Classes WHERE TrainerID = @id", Db.P("@id", id))) > 0)
        {
            MessageBox.Show("Нельзя удалить тренера, за которым закреплены занятия.", "Фитнес-клуб",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (MessageBox.Show("Удалить выбранного тренера?", "Фитнес-клуб",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        Db.Execute("DELETE FROM fitness.Trainers WHERE TrainerID = @id", Db.P("@id", id));
        LoadData();
    }
}
