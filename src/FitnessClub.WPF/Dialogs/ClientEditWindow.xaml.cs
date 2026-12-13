using System;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Windows;
using FitnessClub.WPF.Common;

namespace FitnessClub.WPF.Dialogs;

public partial class ClientEditWindow : Window
{
    private readonly int? _id;

    public ClientEditWindow(int? id)
    {
        InitializeComponent();
        _id = id;
        if (id.HasValue)
        {
            TbTitle.Text = "Редактирование клиента";
            LoadData();
        }
        else
        {
            DpBirthDate.SelectedDate = DateTime.Today.AddYears(-20);
        }
    }

    private void LoadData()
    {
        var table = Db.Query("SELECT * FROM fitness.Clients WHERE ClientID = @id", Db.P("@id", _id.Value));
        if (table.Rows.Count == 0) return;
        var row = table.Rows[0];
        TbLastName.Text = row["LastName"].ToString();
        TbFirstName.Text = row["FirstName"].ToString();
        TbMiddleName.Text = row["MiddleName"].ToString();
        TbPhone.Text = row["Phone"].ToString();
        DpBirthDate.SelectedDate = Convert.ToDateTime(row["BirthDate"]);
        TbEmail.Text = row["Email"].ToString();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        var lastName = TbLastName.Text.Trim();
        var firstName = TbFirstName.Text.Trim();
        var phone = TbPhone.Text.Trim();

        if (lastName.Length == 0 || firstName.Length == 0)
        {
            ShowError("Укажите фамилию и имя клиента.");
            return;
        }
        if (!Regex.IsMatch(phone, @"^\+7\d{10}$"))
        {
            ShowError("Телефон должен быть в формате +7 и 10 цифр.");
            return;
        }
        if (!DpBirthDate.SelectedDate.HasValue || DpBirthDate.SelectedDate.Value >= DateTime.Today)
        {
            ShowError("Укажите корректную дату рождения.");
            return;
        }
        var email = TbEmail.Text.Trim();
        if (email.Length > 0 && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            ShowError("Укажите корректный адрес электронной почты.");
            return;
        }

        try
        {
            if (_id.HasValue)
            {
                Db.Execute(@"UPDATE fitness.Clients SET LastName = @last, FirstName = @first, MiddleName = @middle,
                             Phone = @phone, BirthDate = @birth, Email = @email WHERE ClientID = @id",
                    Db.P("@last", lastName), Db.P("@first", firstName),
                    Db.P("@middle", string.IsNullOrWhiteSpace(TbMiddleName.Text) ? null : TbMiddleName.Text.Trim()),
                    Db.P("@phone", phone), Db.P("@birth", DpBirthDate.SelectedDate.Value.Date),
                    Db.P("@email", email.Length == 0 ? null : email), Db.P("@id", _id.Value));
            }
            else
            {
                Db.Execute(@"INSERT INTO fitness.Clients (LastName, FirstName, MiddleName, Phone, BirthDate, Email, RegistrationDate)
                             VALUES (@last, @first, @middle, @phone, @birth, @email, GETDATE())",
                    Db.P("@last", lastName), Db.P("@first", firstName),
                    Db.P("@middle", string.IsNullOrWhiteSpace(TbMiddleName.Text) ? null : TbMiddleName.Text.Trim()),
                    Db.P("@phone", phone), Db.P("@birth", DpBirthDate.SelectedDate.Value.Date),
                    Db.P("@email", email.Length == 0 ? null : email));
            }
            DialogResult = true;
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
        {
            ShowError("Клиент с таким телефоном уже существует.");
        }
        catch (SqlException)
        {
            ShowError("Не удалось сохранить данные клиента.");
        }
    }

    private void ShowError(string text)
    {
        TbError.Text = text;
        TbError.Visibility = Visibility.Visible;
    }
}
