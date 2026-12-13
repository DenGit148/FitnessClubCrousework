using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FitnessClub.API.Data;

public class User
{
    [Key] public int UserID { get; set; }
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "";
    public string FullName { get; set; } = "";
    public bool IsActive { get; set; }
}

public class Client
{
    [Key] public int ClientID { get; set; }
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string? MiddleName { get; set; }
    public string Phone { get; set; } = "";
    public DateTime BirthDate { get; set; }
    public string? Email { get; set; }
    public DateTime RegistrationDate { get; set; }
    public List<Membership> Memberships { get; set; } = new();
    public List<Visit> Visits { get; set; } = new();
}

public class MembershipType
{
    [Key] public int TypeID { get; set; }
    public string Name { get; set; } = "";
    public int DurationDays { get; set; }
    public int VisitsCount { get; set; }
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public List<Membership> Memberships { get; set; } = new();
}

public class Membership
{
    [Key] public int MembershipID { get; set; }
    public int ClientID { get; set; }
    public int TypeID { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int VisitsLeft { get; set; }
    public decimal Amount { get; set; }
    public Client? Client { get; set; }
    public MembershipType? Type { get; set; }
}

public class Trainer
{
    [Key] public int TrainerID { get; set; }
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string? MiddleName { get; set; }
    public string Specialization { get; set; } = "";
    public string Phone { get; set; } = "";
    public bool IsActive { get; set; }
    public List<GymClass> Classes { get; set; } = new();
}

[Table("Classes")]
public class GymClass
{
    [Key] public int ClassID { get; set; }
    public string Title { get; set; } = "";
    public int TrainerID { get; set; }
    public byte Weekday { get; set; }
    public TimeSpan StartTime { get; set; }
    public int DurationMin { get; set; }
    public string Hall { get; set; } = "";
    public int Capacity { get; set; }
    public string? Description { get; set; }
    public Trainer? Trainer { get; set; }
    public List<Visit> Visits { get; set; } = new();
}

public class Visit
{
    [Key] public int VisitID { get; set; }
    public int ClientID { get; set; }
    public int ClassID { get; set; }
    public DateTime VisitDate { get; set; }
    public bool Attended { get; set; }
    public Client? Client { get; set; }
    public GymClass? Class { get; set; }
}
