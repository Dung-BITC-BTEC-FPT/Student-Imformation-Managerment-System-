using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Sims.Identity;

public static class Roles
{
    public const string Administrator = "Administrator";
    public const string Student = "Student";
    public const string Faculty = "Faculty";

    public static IReadOnlyList<string> All { get; } = [Administrator, Student, Faculty];
}

public sealed class SimsUser : IdentityUser
{
    public string? StudentId { get; set; }
    public string? FacultyId { get; set; }
    public string? FullName { get; set; }
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; }
}

public sealed class IdentityDatabase(DbContextOptions<IdentityDatabase> options)
    : IdentityDbContext<SimsUser>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<SimsUser>().Property(user => user.StudentId).HasMaxLength(24);
        builder.Entity<SimsUser>().Property(user => user.FacultyId).HasMaxLength(24);
        builder.Entity<SimsUser>().Property(user => user.FullName).HasMaxLength(120);
        builder.Entity<SimsUser>().Property(user => user.IsActive).HasDefaultValue(true);
        builder.Entity<SimsUser>().HasIndex(user => user.StudentId).IsUnique();
        builder.Entity<SimsUser>().HasIndex(user => user.FacultyId).IsUnique();
    }
}
