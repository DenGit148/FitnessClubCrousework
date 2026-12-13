using Microsoft.EntityFrameworkCore;

namespace FitnessClub.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<MembershipType> MembershipTypes => Set<MembershipType>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<Trainer> Trainers => Set<Trainer>();
    public DbSet<GymClass> Classes => Set<GymClass>();
    public DbSet<Visit> Visits => Set<Visit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("fitness");
        modelBuilder.Entity<Membership>().Property(m => m.Amount).HasPrecision(10, 2);
        modelBuilder.Entity<MembershipType>().Property(t => t.Price).HasPrecision(10, 2);
        modelBuilder.Entity<Membership>()
            .HasOne(m => m.Client).WithMany(c => c.Memberships)
            .HasForeignKey(m => m.ClientID).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Membership>()
            .HasOne(m => m.Type).WithMany(t => t.Memberships)
            .HasForeignKey(m => m.TypeID).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GymClass>()
            .HasOne(c => c.Trainer).WithMany(t => t.Classes)
            .HasForeignKey(c => c.TrainerID).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Visit>()
            .HasOne(v => v.Client).WithMany(c => c.Visits)
            .HasForeignKey(v => v.ClientID).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Visit>()
            .HasOne(v => v.Class).WithMany(c => c.Visits)
            .HasForeignKey(v => v.ClassID).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Visit>().HasIndex(v => new { v.ClientID, v.ClassID, v.VisitDate }).IsUnique();
    }
}
