using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FitnessClub.WPF.Common;
using FitnessClub.WPF.Dialogs;

namespace FitnessClub.WPF.Views;

public partial class UsersView : UserControl
{
    public UsersView()
    {
        InitializeComponent();
        Loaded += (s, e) => LoadData();
    }

    private void LoadData()
    {
        var table = Db.Query(@"
SELECT UserID, Login, FullName, Role,
       CASE WHEN IsActive = 1 THEN N'Да' ELSE N'Нет' END AS ActiveText
FROM fitness.Users ORDER BY Login");
        GridUsers.ItemsSource = table.DefaultView;
        TbCount.Text = "Всего записей: " + table.Rows.Count;
    }

    private int? SelectedId => GridUsers.SelectedItem is DataRowView row
        ? Convert.ToInt32(row["UserID"]) : (int?)null;

    private void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new UserEditWindow(null) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) LoadData();
    }

    private void BtnEdit_Click(object sender, RoutedEventArgs e)
    {
        if (!SelectedId.HasValue)
        {
            MessageBox.Show("Выберите пользователя в таблице.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var dialog = new UserEditWindow(SelectedId.Value) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true) LoadData();
    }

    private void GridUsers_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (SelectedId.HasValue) BtnEdit_Click(sender, e);
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (!SelectedId.HasValue)
        {
            MessageBox.Show("Выберите пользователя в таблице.", "Фитнес-клуб", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var id = SelectedId.Value;
        if (id == Session.UserId)
        {
            MessageBox.Show("Нельзя удалить текущую учётную запись.", "Фитнес-клуб",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (MessageBox.Show("Удалить выбранного пользователя?", "Фитнес-клуб",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        Db.Execute("DELETE FROM fitness.Users WHERE UserID = @id", Db.P("@id", id));
        LoadData();
    }
}
