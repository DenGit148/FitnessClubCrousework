using System.Text.RegularExpressions;

namespace FitnessClub.API.Services;

public static class Validation
{
    public static bool IsPhone(string? value) =>
        !string.IsNullOrWhiteSpace(value) && Regex.IsMatch(value, @"^\+7\d{10}$");

    public static bool IsEmail(string? value) =>
        string.IsNullOrWhiteSpace(value) || Regex.IsMatch(value, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
}
