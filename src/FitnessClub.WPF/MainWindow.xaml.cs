using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FitnessClub.WPF.Common;
using FitnessClub.WPF.Views;

namespace FitnessClub.WPF;

public partial class MainWindow : Window
{
    private string _currentTag;

    public MainWindow()
    {
        InitializeComponent();
        TbUser.Text = Session.FullName;
        TbRole.Text = Session.Role;
        TbInitials.Text = GetInitials(Session.FullName);
        TbDate.Text = DateTime.Now.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("ru-RU"));
        if (!Session.IsAdmin) NavUsers.Visibility = Visibility.Collapsed;
        NavDashboard.IsChecked = true;
    }

    private static string GetInitials(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        var parts = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 1 ? (parts[0][0].ToString() + parts[1][0]).ToUpper() : parts[0][0].ToString().ToUpper();
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        NavigateTo((sender as RadioButton)?.Tag?.ToString());
    }

    private void Nav_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        NavigateTo((sender as RadioButton)?.Tag?.ToString(), true);
    }

    public void NavigateTo(string tag, bool force = false)
    {
        if (ContentHost == null) return;
        if (string.IsNullOrEmpty(tag)) tag = "dashboard";
        if (!force && tag == _currentTag) return;
        _currentTag = tag;
        UserControl view;
        switch (tag)
        {
            case "clients":
                view = new ClientsView();
                SetHeader("Клиенты", "База клиентов, поиск и действующие абонементы");
                break;
            case "memberships":
                view = new MembershipsView();
                SetHeader("Абонементы", "Оформление и контроль сроков действия абонементов");
                break;
            case "trainers":
                view = new TrainersView();
                SetHeader("Тренеры", "Список тренеров и их специализации");
                break;
            case "classes":
                view = new ClassesView();
                SetHeader("Расписание", "Групповые занятия и загрузка залов");
                break;
            case "visits":
                view = new VisitsView();
                SetHeader("Посещения", "Запись клиентов на занятия и отметки о посещении");
                break;
            case "reports":
                view = new ReportsView();
                SetHeader("Отчёты", "Посещаемость и контроль абонементов");
                break;
            case "users":
                view = new UsersView();
                SetHeader("Пользователи", "Учётные записи и права доступа");
                break;
            default:
                view = new DashboardView();
                SetHeader("Обзор", "Основные показатели работы клуба");
                break;
        }
        ContentHost.Content = view;
        SelectSection(tag);
    }

    public void SelectSection(string tag)
    {
        switch (tag)
        {
            case "clients": NavClients.IsChecked = true; break;
            case "memberships": NavMemberships.IsChecked = true; break;
            case "trainers": NavTrainers.IsChecked = true; break;
            case "classes": NavClasses.IsChecked = true; break;
            case "visits": NavVisits.IsChecked = true; break;
            case "reports": NavReports.IsChecked = true; break;
            case "users": NavUsers.IsChecked = true; break;
            default: NavDashboard.IsChecked = true; break;
        }
    }

    private void SetHeader(string title, string subtitle)
    {
        TbPageTitle.Text = title;
        TbPageSubtitle.Text = subtitle;
    }

    private void BtnLogout_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Завершить работу в системе?", "Фитнес-клуб",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        var login = new LoginWindow();
        Application.Current.MainWindow = login;
        login.Show();
        Close();
    }
}
