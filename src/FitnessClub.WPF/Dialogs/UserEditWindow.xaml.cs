using System;
using System.Windows;
using System.Windows.Controls;
using FitnessClub.WPF.Common;

namespace FitnessClub.WPF.Dialogs;

public partial class UserEditWindow : Window
{
    private readonly int? _id;

    public UserEditWindow(int? id)
    {
        InitializeComponent();
        _id = id;
        CbRole.SelectedIndex = 0;
        if (id.HasValue)
        {
            TbTitle.Text = "Редактирование пользователя";
            LbPassword.Text = "Новый пароль";
            TbPasswordHint.Text = "Оставьте пустым, чтобы сохранить текущий пароль";
            LoadData();
        }
    }

    private void LoadData()
    {
        var table = Db.Query("SELECT * FROM fitness.Users WHERE UserID = @id", Db.P("@id", _id.Value));
        if (table.Rows.Count == 0) return;
        var row = table.Rows[0];
        TbLogin.Text = row["Login"].ToString();
        TbFullName.Text = row["FullName"].ToString();
        CbRole.SelectedIndex = row["Role"].ToString() == "Администратор" ? 1 : 0;
        CbActive.IsChecked = Convert.ToBoolean(row["IsActive"]);
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        var login = TbLogin.Text.Trim();
        var password = PbPassword.Password;
        var fullName = TbFullName.Text.Trim();
        var role = CbRole.SelectedIndex == 1 ? "Администратор" : "Сотрудник";

        if (login.Length < 4 || login.Length > 14)
        {
            ShowError("Логин должен содержать от 4 до 14 символов.");
            return;
        }
        if (!_id.HasValue && password.Length == 0)
        {
            ShowError("Укажите пароль.");
            return;
        }
        if (password.Length > 0 && (password.Length < 6 || password.Length > 20))
        {
            ShowError("Пароль должен содержать от 6 до 20 символов.");
            return;
        }
        if (fullName.Length == 0)
        {
            ShowError("Укажите ФИО пользователя.");
            return;
        }

        var duplicate = Convert.ToInt32(Db.Scalar(
            "SELECT COUNT(*) FROM fitness.Users WHERE Login = @login AND UserID <> @id",
            Db.P("@login", login), Db.P("@id", _id ?? 0)));
        if (duplicate > 0)
        {
            ShowError("Пользователь с таким логином уже существует.");
            return;
        }

        var active = CbActive.IsChecked == true;
        if (_id.HasValue)
        {
            if (password.Length > 0)
            {
                Db.Execute(@"UPDATE fitness.Users SET Login = @login, PasswordHash = @hash, FullName = @name,
                             Role = @role, IsActive = @active WHERE UserID = @id",
                    Db.P("@login", login), Db.P("@hash", PasswordHasher.Hash(password)),
                    Db.P("@name", fullName), Db.P("@role", role), Db.P("@active", active), Db.P("@id", _id.Value));
            }
            else
            {
                Db.Execute(@"UPDATE fitness.Users SET Login = @login, FullName = @name,
                             Role = @role, IsActive = @active WHERE UserID = @id",
                    Db.P("@login", login), Db.P("@name", fullName),
                    Db.P("@role", role), Db.P("@active", active), Db.P("@id", _id.Value));
            }
        }
        else
        {
            Db.Execute(@"INSERT INTO fitness.Users (Login, PasswordHash, Role, FullName, IsActive)
                         VALUES (@login, @hash, @role, @name, @active)",
                Db.P("@login", login), Db.P("@hash", PasswordHasher.Hash(password)),
                Db.P("@role", role), Db.P("@name", fullName), Db.P("@active", active));
        }
        DialogResult = true;
    }

    private void ShowError(string text)
    {
        TbError.Text = text;
        TbError.Visibility = Visibility.Visible;
    }
}
