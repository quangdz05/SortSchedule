using Microsoft.EntityFrameworkCore;
using SortSchedule.Domain.Entities;

namespace SortSchedule.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();

    public DbSet<AppRole> Roles => Set<AppRole>();

    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    // Master Data
    public DbSet<Faculty> Faculties => Set<Faculty>();
    public DbSet<Major> Majors => Set<Major>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Subject> Subjects => Set<Subject>(); // Legacy
    public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();
    public DbSet<StudentGroup> StudentGroups => Set<StudentGroup>();

    // Curriculum & Availability
    public DbSet<CurriculumEntry> CurriculumEntries => Set<CurriculumEntry>();
    public DbSet<CourseSection> CourseSections => Set<CourseSection>();
    public DbSet<SectionTeacher> SectionTeachers => Set<SectionTeacher>();
    public DbSet<AvailableWindow> AvailableWindows => Set<AvailableWindow>();
    public DbSet<LecturerConstraint> LecturerConstraints => Set<LecturerConstraint>();

    // Scenario & Results
    public DbSet<Schedule> Schedules => Set<Schedule>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<ScheduleConflict> ScheduleConflicts => Set<ScheduleConflict>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
