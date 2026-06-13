using Microsoft.EntityFrameworkCore;
using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Application.Abstractions.Repositories;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;
using SortSchedule.Infrastructure.Persistence;

namespace SortSchedule.Infrastructure.Repositories;

// ─── Base helper ──────────────────────────────────────────────────────────────
// Shared save helper — keeps each repo class minimal
file static class ContextHelper
{
    internal static async Task<T> AddAndSaveAsync<T>(AppDbContext ctx, DbSet<T> set, T entity, CancellationToken ct) where T : class
    {
        set.Add(entity);
        await ctx.SaveChangesAsync(ct);
        return entity;
    }

    internal static async Task UpdateAndSaveAsync<T>(AppDbContext ctx, T entity, CancellationToken ct) where T : class
    {
        ctx.Update(entity);
        await ctx.SaveChangesAsync(ct);
    }

    internal static async Task DeleteByIdAsync<T>(AppDbContext ctx, DbSet<T> set, object[] keyValues, CancellationToken ct) where T : class
    {
        var entity = await set.FindAsync(keyValues, ct);
        if (entity is not null)
        {
            set.Remove(entity);
            await ctx.SaveChangesAsync(ct);
        }
    }
}

// ─── FacultyRepository ────────────────────────────────────────────────────────
public sealed class FacultyRepository(AppDbContext context) : IFacultyRepository
{
    public Task<IReadOnlyList<Faculty>> GetAllAsync(CancellationToken ct = default)
        => context.Faculties.AsNoTracking().OrderBy(f => f.Name)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<Faculty>)t.Result, ct);

    public Task<Faculty?> GetByIdAsync(int id, CancellationToken ct = default)
        => context.Faculties.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id, ct);

    public Task<Faculty> AddAsync(Faculty faculty, CancellationToken ct = default)
        => ContextHelper.AddAndSaveAsync(context, context.Faculties, faculty, ct);

    public Task UpdateAsync(Faculty faculty, CancellationToken ct = default)
        => ContextHelper.UpdateAndSaveAsync(context, faculty, ct);

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => ContextHelper.DeleteByIdAsync(context, context.Faculties, [id], ct);
}

// ─── MajorRepository ──────────────────────────────────────────────────────────
public sealed class MajorRepository(AppDbContext context) : IMajorRepository
{
    public Task<IReadOnlyList<Major>> GetAllAsync(CancellationToken ct = default)
        => context.Majors.AsNoTracking().OrderBy(m => m.Name)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<Major>)t.Result, ct);

    public Task<IReadOnlyList<Major>> GetByFacultyAsync(int facultyId, CancellationToken ct = default)
        => context.Majors.AsNoTracking().Where(m => m.FacultyId == facultyId).OrderBy(m => m.Name)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<Major>)t.Result, ct);

    public Task<Major?> GetByIdAsync(int id, CancellationToken ct = default)
        => context.Majors.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, ct);

    public Task<Major> AddAsync(Major major, CancellationToken ct = default)
        => ContextHelper.AddAndSaveAsync(context, context.Majors, major, ct);

    public Task UpdateAsync(Major major, CancellationToken ct = default)
        => ContextHelper.UpdateAndSaveAsync(context, major, ct);

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => ContextHelper.DeleteByIdAsync(context, context.Majors, [id], ct);
}

// ─── TeacherRepository ────────────────────────────────────────────────────────
public sealed class TeacherRepository(AppDbContext context) : ITeacherRepository
{
    public Task<IReadOnlyList<Teacher>> GetAllAsync(CancellationToken ct = default)
        => context.Teachers.AsNoTracking().OrderBy(t => t.Name)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<Teacher>)t.Result, ct);

    public Task<Teacher?> GetByIdAsync(int id, CancellationToken ct = default)
        => context.Teachers.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<Teacher> AddAsync(Teacher teacher, CancellationToken ct = default)
        => ContextHelper.AddAndSaveAsync(context, context.Teachers, teacher, ct);

    public Task UpdateAsync(Teacher teacher, CancellationToken ct = default)
        => ContextHelper.UpdateAndSaveAsync(context, teacher, ct);

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => ContextHelper.DeleteByIdAsync(context, context.Teachers, [id], ct);
}

// ─── RoomRepository ───────────────────────────────────────────────────────────
public sealed class RoomRepository(AppDbContext context) : IRoomRepository
{
    public Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken ct = default)
        => context.Rooms.AsNoTracking().OrderBy(r => r.Name)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<Room>)t.Result, ct);

    public Task<Room?> GetByIdAsync(int id, CancellationToken ct = default)
        => context.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<Room> AddAsync(Room room, CancellationToken ct = default)
        => ContextHelper.AddAndSaveAsync(context, context.Rooms, room, ct);

    public Task UpdateAsync(Room room, CancellationToken ct = default)
        => ContextHelper.UpdateAndSaveAsync(context, room, ct);

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => ContextHelper.DeleteByIdAsync(context, context.Rooms, [id], ct);
}

// ─── CourseRepository ─────────────────────────────────────────────────────────
public sealed class CourseRepository(AppDbContext context) : ICourseRepository
{
    public Task<IReadOnlyList<Course>> GetAllAsync(CancellationToken ct = default)
        => context.Courses.AsNoTracking().OrderBy(c => c.Name)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<Course>)t.Result, ct);

    public Task<Course?> GetByIdAsync(int id, CancellationToken ct = default)
        => context.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<Course> AddAsync(Course course, CancellationToken ct = default)
        => ContextHelper.AddAndSaveAsync(context, context.Courses, course, ct);

    public Task UpdateAsync(Course course, CancellationToken ct = default)
        => ContextHelper.UpdateAndSaveAsync(context, course, ct);

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => ContextHelper.DeleteByIdAsync(context, context.Courses, [id], ct);
}

// ─── TimeSlotRepository ───────────────────────────────────────────────────────
public sealed class TimeSlotRepository(AppDbContext context) : ITimeSlotRepository
{
    public Task<IReadOnlyList<TimeSlot>> GetAllAsync(CancellationToken ct = default)
        => context.TimeSlots.AsNoTracking().OrderBy(ts => ts.DayOfWeek).ThenBy(ts => ts.StartTime)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<TimeSlot>)t.Result, ct);

    public Task<TimeSlot?> GetByIdAsync(int id, CancellationToken ct = default)
        => context.TimeSlots.AsNoTracking().FirstOrDefaultAsync(ts => ts.Id == id, ct);

    public Task<TimeSlot> AddAsync(TimeSlot timeSlot, CancellationToken ct = default)
        => ContextHelper.AddAndSaveAsync(context, context.TimeSlots, timeSlot, ct);

    public Task UpdateAsync(TimeSlot timeSlot, CancellationToken ct = default)
        => ContextHelper.UpdateAndSaveAsync(context, timeSlot, ct);

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => ContextHelper.DeleteByIdAsync(context, context.TimeSlots, [id], ct);
}

// ─── StudentGroupRepository ───────────────────────────────────────────────────
public sealed class StudentGroupRepository(AppDbContext context) : IStudentGroupRepository
{
    public Task<IReadOnlyList<StudentGroup>> GetAllAsync(CancellationToken ct = default)
        => context.StudentGroups.AsNoTracking().OrderBy(g => g.Name)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<StudentGroup>)t.Result, ct);

    public Task<IReadOnlyList<StudentGroup>> GetByMajorAsync(int majorId, CancellationToken ct = default)
        => context.StudentGroups.AsNoTracking().Where(g => g.MajorId == majorId).OrderBy(g => g.Name)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<StudentGroup>)t.Result, ct);

    public Task<StudentGroup?> GetByIdAsync(int id, CancellationToken ct = default)
        => context.StudentGroups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, ct);

    public Task<StudentGroup> AddAsync(StudentGroup group, CancellationToken ct = default)
        => ContextHelper.AddAndSaveAsync(context, context.StudentGroups, group, ct);

    public Task UpdateAsync(StudentGroup group, CancellationToken ct = default)
        => ContextHelper.UpdateAndSaveAsync(context, group, ct);

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => ContextHelper.DeleteByIdAsync(context, context.StudentGroups, [id], ct);
}

// ─── CourseSectionRepository ──────────────────────────────────────────────────
public sealed class CourseSectionRepository(AppDbContext context) : ICourseSectionRepository
{
    public Task<IReadOnlyList<CourseSection>> GetAllAsync(CancellationToken ct = default)
        => context.CourseSections.AsNoTracking()
            .Include(cs => cs.SectionTeachers)
            .Include(cs => cs.StudentGroups)
            .OrderBy(cs => cs.Id)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<CourseSection>)t.Result, ct);

    public Task<IReadOnlyList<CourseSection>> GetByCourseAsync(int courseId, CancellationToken ct = default)
        => context.CourseSections.AsNoTracking()
            .Include(cs => cs.SectionTeachers)
            .Include(cs => cs.StudentGroups)
            .Where(cs => cs.CourseId == courseId)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<CourseSection>)t.Result, ct);

    public Task<CourseSection?> GetByIdAsync(int id, CancellationToken ct = default)
        => context.CourseSections.AsNoTracking()
            .Include(cs => cs.SectionTeachers)
            .Include(cs => cs.StudentGroups)
            .FirstOrDefaultAsync(cs => cs.Id == id, ct);

    public Task<CourseSection> AddAsync(CourseSection section, CancellationToken ct = default)
        => ContextHelper.AddAndSaveAsync(context, context.CourseSections, section, ct);

    public Task UpdateAsync(CourseSection section, CancellationToken ct = default)
        => ContextHelper.UpdateAndSaveAsync(context, section, ct);

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => ContextHelper.DeleteByIdAsync(context, context.CourseSections, [id], ct);
}

// ─── AvailableWindowRepository ────────────────────────────────────────────────
public sealed class AvailableWindowRepository(AppDbContext context) : IAvailableWindowRepository
{
    public Task<IReadOnlyList<AvailableWindow>> GetAllAsync(CancellationToken ct = default)
        => context.AvailableWindows.AsNoTracking().OrderBy(w => w.EntityId).ThenBy(w => w.DayOfWeek)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<AvailableWindow>)t.Result, ct);

    public Task<IReadOnlyList<AvailableWindow>> GetByEntityAsync(int entityId, AvailableWindowEntityType entityType, CancellationToken ct = default)
        => context.AvailableWindows.AsNoTracking()
            .Where(w => w.EntityId == entityId && w.EntityType == entityType)
            .OrderBy(w => w.DayOfWeek).ThenBy(w => w.StartTime)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<AvailableWindow>)t.Result, ct);

    public Task<AvailableWindow?> GetByIdAsync(int id, CancellationToken ct = default)
        => context.AvailableWindows.AsNoTracking().FirstOrDefaultAsync(w => w.Id == id, ct);

    public Task<AvailableWindow> AddAsync(AvailableWindow window, CancellationToken ct = default)
        => ContextHelper.AddAndSaveAsync(context, context.AvailableWindows, window, ct);

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => ContextHelper.DeleteByIdAsync(context, context.AvailableWindows, [id], ct);
}

// ─── LecturerConstraintRepository ────────────────────────────────────────────
public sealed class LecturerConstraintRepository(AppDbContext context) : ILecturerConstraintRepository
{
    public Task<IReadOnlyList<LecturerConstraint>> GetAllAsync(CancellationToken ct = default)
        => context.LecturerConstraints.AsNoTracking().OrderBy(lc => lc.TeacherId)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<LecturerConstraint>)t.Result, ct);

    public Task<IReadOnlyList<LecturerConstraint>> GetByTeacherAsync(int teacherId, CancellationToken ct = default)
        => context.LecturerConstraints.AsNoTracking()
            .Where(lc => lc.TeacherId == teacherId)
            .OrderBy(lc => lc.TimeSlotId)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<LecturerConstraint>)t.Result, ct);

    public Task<LecturerConstraint?> GetByIdAsync(int id, CancellationToken ct = default)
        => context.LecturerConstraints.AsNoTracking().FirstOrDefaultAsync(lc => lc.Id == id, ct);

    public Task<LecturerConstraint> AddAsync(LecturerConstraint constraint, CancellationToken ct = default)
        => ContextHelper.AddAndSaveAsync(context, context.LecturerConstraints, constraint, ct);

    public Task UpdateAsync(LecturerConstraint constraint, CancellationToken ct = default)
        => ContextHelper.UpdateAndSaveAsync(context, constraint, ct);

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => ContextHelper.DeleteByIdAsync(context, context.LecturerConstraints, [id], ct);
}

// ─── CurriculumEntryRepository ────────────────────────────────────────────────
public sealed class CurriculumEntryRepository(AppDbContext context) : ICurriculumEntryRepository
{
    public Task<IReadOnlyList<CurriculumEntry>> GetAllAsync(CancellationToken ct = default)
        => context.CurriculumEntries.AsNoTracking().OrderBy(e => e.MajorId).ThenBy(e => e.CourseId)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<CurriculumEntry>)t.Result, ct);

    public Task<IReadOnlyList<CurriculumEntry>> GetByMajorAsync(int majorId, CancellationToken ct = default)
        => context.CurriculumEntries.AsNoTracking()
            .Where(e => e.MajorId == majorId)
            .OrderBy(e => e.CourseId)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<CurriculumEntry>)t.Result, ct);

    public Task<CurriculumEntry?> GetByIdAsync(int id, CancellationToken ct = default)
        => context.CurriculumEntries.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);

    public Task<CurriculumEntry> AddAsync(CurriculumEntry entry, CancellationToken ct = default)
        => ContextHelper.AddAndSaveAsync(context, context.CurriculumEntries, entry, ct);

    public Task UpdateAsync(CurriculumEntry entry, CancellationToken ct = default)
        => ContextHelper.UpdateAndSaveAsync(context, entry, ct);

    public Task DeleteAsync(int id, CancellationToken ct = default)
        => ContextHelper.DeleteByIdAsync(context, context.CurriculumEntries, [id], ct);
}
