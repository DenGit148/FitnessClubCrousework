using System;
using System.Windows;
using FitnessClub.WPF.Common;

namespace FitnessClub.WPF;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        Loaded += (s, e) => TbLogin.Focus();
    }

    private void BtnLogin_Click(object sender, RoutedEventArgs e)
    {
        TbError.Visibility = Visibility.Collapsed;
        var login = TbLogin.Text.Trim();
        var password = PbPassword.Password;

        if (login.Length == 0 || password.Length == 0)
        {
            ShowError("Введите логин и пароль.");
            return;
        }

        try
        {
            var table = Db.Query(
                "SELECT UserID, Login, FullName, Role FROM fitness.Users WHERE Login = @login AND PasswordHash = @hash AND IsActive = 1",
                Db.P("@login", login), Db.P("@hash", PasswordHasher.Hash(password)));

            if (table.Rows.Count == 0)
            {
                ShowError("Неверный логин или пароль.");
                PbPassword.Clear();
                return;
            }

            var row = table.Rows[0];
            Session.UserId = Convert.ToInt32(row["UserID"]);
            Session.Login = row["Login"].ToString();
            Session.FullName = row["FullName"].ToString();
            Session.Role = row["Role"].ToString();

            var main = new MainWindow();
            Application.Current.MainWindow = main;
            main.Show();
            Close();
        }
        catch (Exception)
        {
            ShowError("Не удалось подключиться к базе данных. Проверьте работу SQL Server.");
        }
    }

    private void ShowError(string text)
    {
        TbError.Text = text;
        TbError.Visibility = Visibility.Visible;
    }
}
