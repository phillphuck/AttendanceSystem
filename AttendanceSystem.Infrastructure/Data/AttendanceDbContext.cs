using AttendanceSystem.Domain.Model;
using Microsoft.EntityFrameworkCore;

namespace AttendanceSystem.Infrastructure.Data;

public class AttendanceDbContext : DbContext
{
    public AttendanceDbContext(
        DbContextOptions<AttendanceDbContext> options)
        : base(options)
    {
    }

    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudyGroup> StudyGroups => Set<StudyGroup>();
    public DbSet<GroupMembership> GroupMemberships => Set<GroupMembership>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<TeacherReplacement> TeacherReplacements => Set<TeacherReplacement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Student>()
            .HasIndex(x => x.StudentNumber)
            .IsUnique();

        modelBuilder.Entity<StudyGroup>()
            .HasIndex(x => x.Name)
            .IsUnique();

        modelBuilder.Entity<Attendance>()
            .HasIndex(x => new { x.StudentId, x.LessonId })
            .IsUnique();

        modelBuilder.Entity<TeacherReplacement>()
            .HasIndex(x => x.LessonId)
            .HasFilter("IsActive = 1")
            .IsUnique();

        modelBuilder.Entity<GroupMembership>()
            .ToTable("GroupMemberships", table =>
                table.HasCheckConstraint(
                    "CK_Membership_Dates",
                    "EndDate IS NULL OR EndDate > StartDate"));

        modelBuilder.Entity<Lesson>()
            .ToTable("Lessons", table =>
            {
                table.HasCheckConstraint(
                    "CK_Lesson_Time",
                    "EndTime > StartTime");

                table.HasCheckConstraint(
                    "CK_Lesson_Status",
                    "Status IN (0, 1, 2)");
            });

        modelBuilder.Entity<Attendance>()
            .ToTable("Attendances", table =>
                table.HasCheckConstraint(
                    "CK_Attendance_Status",
                    "Status IN (0, 1, 2, 3)"));

        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var foreignKey in entity.GetForeignKeys())
            {
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }
}