using SortSchedule.Application.DTOs.Schedules;
using SortSchedule.Domain.Entities;

namespace SortSchedule.Application.Abstractions.Repositories;

public interface IScheduleScenarioRepository
{
    Task<Schedule?> GetScenarioAsync(int scheduleId, CancellationToken cancellationToken = default);

    Task SaveScenarioAsync(Schedule schedule, CancellationToken cancellationToken = default);

    Task<Schedule?> GetResultAsync(int scheduleId, CancellationToken cancellationToken = default);

    Task SaveResultAsync(Schedule schedule, CancellationToken cancellationToken = default);

    // Sprint 3
    Task AddAvailableWindowAsync(AvailableWindow window, CancellationToken cancellationToken = default);

    Task DeleteAvailableWindowAsync(int id, CancellationToken cancellationToken = default);

    Task AddLecturerConstraintAsync(LecturerConstraint constraint, CancellationToken cancellationToken = default);

    Task DeleteLecturerConstraintAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Load Schedule kèm đầy đủ master data (Teachers, Rooms, Courses, StudentGroups,
    /// TimeSlots, CourseSections, AvailableWindows, LecturerConstraints, Lessons, Conflicts).
    /// Dùng cho evaluate-move và hover-lesson — thay thế việc FE truyền ScheduleDto.
    /// </summary>
    Task<Schedule?> LoadFullScheduleAsync(int scheduleId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy danh sách tất cả các lớp học phần cần được xếp lịch (Master Backlog).
    /// </summary>
    Task<GetPendingCourseSectionsResponse> GetAllPendingSectionsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tạo một đối tượng Schedule mới từ danh sách CourseSectionIds.
    /// Tự động tạo các Lessons tương ứng dựa trên SessionsPerWeek.
    /// </summary>
    Task<Schedule> CreateScheduleFromSectionsAsync(
        List<int> courseSectionIds, 
        string name, 
        CancellationToken cancellationToken = default);
}


