namespace FitnessClub.API.Models;

public record LoginRequest(string Login, string Password);
public record LoginResponse(string Token, string FullName, string Role, DateTime ExpiresAt);

public record MembershipTypeDto(int TypeID, string Name, int DurationDays, int VisitsCount, decimal Price, string? Description);

public class ClientDto
{
    public int ClientID { get; set; }
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public DateTime BirthDate { get; set; }
    public string? Email { get; set; }
    public string? CurrentMembership { get; set; }
    public DateTime? MembershipEnd { get; set; }
    public int? VisitsLeft { get; set; }
}

public class ClientSaveDto
{
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string? MiddleName { get; set; }
    public string Phone { get; set; } = "";
    public DateTime BirthDate { get; set; }
    public string? Email { get; set; }
}

public class ClientDetailsDto : ClientDto
{
    public List<MembershipDto> Memberships { get; set; } = new();
    public List<VisitDto> Visits { get; set; } = new();
}

public class MembershipDto
{
    public int MembershipID { get; set; }
    public int ClientID { get; set; }
    public string ClientName { get; set; } = "";
    public int TypeID { get; set; }
    public string TypeName { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int VisitsLeft { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = "";
}

public class MembershipSaveDto
{
    public int ClientID { get; set; }
    public int TypeID { get; set; }
    public DateTime StartDate { get; set; }
    public int? VisitsLeft { get; set; }
    public decimal? Amount { get; set; }
}

public class TrainerDto
{
    public int TrainerID { get; set; }
    public string FullName { get; set; } = "";
    public string Specialization { get; set; } = "";
    public string Phone { get; set; } = "";
    public bool IsActive { get; set; }
}

public class TrainerSaveDto
{
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string? MiddleName { get; set; }
    public string Specialization { get; set; } = "";
    public string Phone { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public class ClassDto
{
    public int ClassID { get; set; }
    public string Title { get; set; } = "";
    public int TrainerID { get; set; }
    public string TrainerName { get; set; } = "";
    public int Weekday { get; set; }
    public string StartTime { get; set; } = "";
    public int DurationMin { get; set; }
    public string Hall { get; set; } = "";
    public int Capacity { get; set; }
    public int Booked { get; set; }
}

public class ClassSaveDto
{
    public string Title { get; set; } = "";
    public int TrainerID { get; set; }
    public int Weekday { get; set; }
    public string StartTime { get; set; } = "08:00";
    public int DurationMin { get; set; }
    public string Hall { get; set; } = "";
    public int Capacity { get; set; }
    public string? Description { get; set; }
}

public class VisitDto
{
    public int VisitID { get; set; }
    public int ClientID { get; set; }
    public string ClientName { get; set; } = "";
    public int ClassID { get; set; }
    public string ClassTitle { get; set; } = "";
    public DateTime VisitDate { get; set; }
    public bool Attended { get; set; }
}

public record VisitCreateDto(int ClientID, int ClassID, DateTime VisitDate);
public record VisitAttendDto(bool Attended);

public class AttendanceRowDto
{
    public int VisitID { get; set; }
    public DateTime VisitDate { get; set; }
    public string ClientName { get; set; } = "";
    public string ClassTitle { get; set; } = "";
    public string TrainerName { get; set; } = "";
    public bool Attended { get; set; }
}

public class AttendanceReportDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int TotalRecords { get; set; }
    public int Attended { get; set; }
    public int Missed { get; set; }
    public int UniqueClients { get; set; }
    public List<AttendanceRowDto> Items { get; set; } = new();
}

public class ExpiringMembershipDto
{
    public int MembershipID { get; set; }
    public string ClientName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string TypeName { get; set; } = "";
    public DateTime EndDate { get; set; }
    public int DaysLeft { get; set; }
    public int VisitsLeft { get; set; }
}

public class UserDto
{
    public int UserID { get; set; }
    public string Login { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Role { get; set; } = "";
    public bool IsActive { get; set; }
}

public class UserSaveDto
{
    public string Login { get; set; } = "";
    public string? Password { get; set; }
    public string FullName { get; set; } = "";
    public string Role { get; set; } = "Сотрудник";
    public bool IsActive { get; set; } = true;
}
