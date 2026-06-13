using SortSchedule.Domain.Entities;

namespace SortSchedule.Application.Abstractions.Repositories;

// ─── Faculty ──────────────────────────────────────────────────────────────────
public interface IFacultyRepository
{
    Task<IReadOnlyList<Faculty>> GetAllAsync(CancellationToken ct = default);
    Task<Faculty?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Faculty> AddAsync(Faculty faculty, CancellationToken ct = default);
    Task UpdateAsync(Faculty faculty, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

// ─── Major ────────────────────────────────────────────────────────────────────
public interface IMajorRepository
{
    Task<IReadOnlyList<Major>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Major>> GetByFacultyAsync(int facultyId, CancellationToken ct = default);
    Task<Major?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Major> AddAsync(Major major, CancellationToken ct = default);
    Task UpdateAsync(Major major, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

// ─── Teacher ──────────────────────────────────────────────────────────────────
public interface ITeacherRepository
{
    Task<IReadOnlyList<Teacher>> GetAllAsync(CancellationToken ct = default);
    Task<Teacher?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Teacher> AddAsync(Teacher teacher, CancellationToken ct = default);
    Task UpdateAsync(Teacher teacher, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

// ─── Room ─────────────────────────────────────────────────────────────────────
public interface IRoomRepository
{
    Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken ct = default);
    Task<Room?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Room> AddAsync(Room room, CancellationToken ct = default);
    Task UpdateAsync(Room room, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

// ─── Course ───────────────────────────────────────────────────────────────────
public interface ICourseRepository
{
    Task<IReadOnlyList<Course>> GetAllAsync(CancellationToken ct = default);
    Task<Course?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Course> AddAsync(Course course, CancellationToken ct = default);
    Task UpdateAsync(Course course, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

// ─── TimeSlot ─────────────────────────────────────────────────────────────────
public interface ITimeSlotRepository
{
    Task<IReadOnlyList<TimeSlot>> GetAllAsync(CancellationToken ct = default);
    Task<TimeSlot?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<TimeSlot> AddAsync(TimeSlot timeSlot, CancellationToken ct = default);
    Task UpdateAsync(TimeSlot timeSlot, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

// ─── StudentGroup ─────────────────────────────────────────────────────────────
public interface IStudentGroupRepository
{
    Task<IReadOnlyList<StudentGroup>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<StudentGroup>> GetByMajorAsync(int majorId, CancellationToken ct = default);
    Task<StudentGroup?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<StudentGroup> AddAsync(StudentGroup group, CancellationToken ct = default);
    Task UpdateAsync(StudentGroup group, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

// ─── CourseSection ────────────────────────────────────────────────────────────
public interface ICourseSectionRepository
{
    Task<IReadOnlyList<CourseSection>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CourseSection>> GetByCourseAsync(int courseId, CancellationToken ct = default);
    Task<CourseSection?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<CourseSection> AddAsync(CourseSection section, CancellationToken ct = default);
    Task UpdateAsync(CourseSection section, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

// ─── AvailableWindow ──────────────────────────────────────────────────────────
public interface IAvailableWindowRepository
{
    Task<IReadOnlyList<AvailableWindow>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AvailableWindow>> GetByEntityAsync(int entityId, Domain.Enums.AvailableWindowEntityType entityType, CancellationToken ct = default);
    Task<AvailableWindow?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<AvailableWindow> AddAsync(AvailableWindow window, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

// ─── LecturerConstraint ───────────────────────────────────────────────────────
public interface ILecturerConstraintRepository
{
    Task<IReadOnlyList<LecturerConstraint>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<LecturerConstraint>> GetByTeacherAsync(int teacherId, CancellationToken ct = default);
    Task<LecturerConstraint?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<LecturerConstraint> AddAsync(LecturerConstraint constraint, CancellationToken ct = default);
    Task UpdateAsync(LecturerConstraint constraint, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

// ─── CurriculumEntry ──────────────────────────────────────────────────────────
public interface ICurriculumEntryRepository
{
    Task<IReadOnlyList<CurriculumEntry>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CurriculumEntry>> GetByMajorAsync(int majorId, CancellationToken ct = default);
    Task<CurriculumEntry?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<CurriculumEntry> AddAsync(CurriculumEntry entry, CancellationToken ct = default);
    Task UpdateAsync(CurriculumEntry entry, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
