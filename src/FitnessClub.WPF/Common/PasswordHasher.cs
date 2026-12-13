using System.Security.Cryptography;
using System.Text;

namespace FitnessClub.WPF.Common;

public static class PasswordHasher
{
    public static string Hash(string password)
    {
        using (var sha = SHA256.Create())
        {
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            var builder = new StringBuilder();
            foreach (var b in bytes) builder.Append(b.ToString("X2"));
            return builder.ToString();
        }
    }
}
