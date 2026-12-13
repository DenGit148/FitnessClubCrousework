using System;
using System.Text.RegularExpressions;
using System.Windows;
using FitnessClub.WPF.Common;

namespace FitnessClub.WPF.Dialogs;

public partial class TrainerEditWindow : Window
{
    private readonly int? _id;

    public TrainerEditWindow(int? id)
    {
        InitializeComponent();
        _id = id;
        if (id.HasValue)
        {
            TbTitle.Text = "Редактирование тренера";
            LoadData();
        }
    }

    private void LoadData()
    {
        var table = Db.Query("SELECT * FROM fitness.Trainers WHERE TrainerID = @id", Db.P("@id", _id.Value));
        if (table.Rows.Count == 0) return;
        var row = table.Rows[0];
        TbLastName.Text = row["LastName"].ToString();
        TbFirstName.Text = row["FirstName"].ToString();
        TbMiddleName.Text = row["MiddleName"].ToString();
        TbSpecialization.Text = row["Specialization"].ToString();
        TbPhone.Text = row["Phone"].ToString();
        CbActive.IsChecked = Convert.ToBoolean(row["IsActive"]);
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (TbLastName.Text.Trim().Length == 0 || TbFirstName.Text.Trim().Length == 0)
        {
            ShowError("Укажите фамилию и имя тренера.");
            return;
        }
        if (TbSpecialization.Text.Trim().Length == 0)
        {
            ShowError("Укажите специализацию.");
            return;
        }
        if (!Regex.IsMatch(TbPhone.Text.Trim(), @"^\+7\d{10}$"))
        {
            ShowError("Телефон должен быть в формате +7 и 10 цифр.");
            return;
        }

        var middle = string.IsNullOrWhiteSpace(TbMiddleName.Text) ? null : TbMiddleName.Text.Trim();
        if (_id.HasValue)
        {
            Db.Execute(@"UPDATE fitness.Trainers SET LastName = @last, FirstName = @first, MiddleName = @middle,
                         Specialization = @spec, Phone = @phone, IsActive = @active WHERE TrainerID = @id",
                Db.P("@last", TbLastName.Text.Trim()), Db.P("@first", TbFirstName.Text.Trim()),
                Db.P("@middle", middle), Db.P("@spec", TbSpecialization.Text.Trim()),
                Db.P("@phone", TbPhone.Text.Trim()), Db.P("@active", CbActive.IsChecked == true),
                Db.P("@id", _id.Value));
        }
        else
        {
            Db.Execute(@"INSERT INTO fitness.Trainers (LastName, FirstName, MiddleName, Specialization, Phone, IsActive)
                         VALUES (@last, @first, @middle, @spec, @phone, @active)",
                Db.P("@last", TbLastName.Text.Trim()), Db.P("@first", TbFirstName.Text.Trim()),
                Db.P("@middle", middle), Db.P("@spec", TbSpecialization.Text.Trim()),
                Db.P("@phone", TbPhone.Text.Trim()), Db.P("@active", CbActive.IsChecked == true));
        }
        DialogResult = true;
    }

    private void ShowError(string text)
    {
        TbError.Text = text;
        TbError.Visibility = Visibility.Visible;
    }
}
