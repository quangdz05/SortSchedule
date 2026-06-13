using SortSchedule.Domain.Entities;

namespace SortSchedule.Application.Abstractions.Services;

public interface IConflictReporter
{
    /// <summary>
    /// Phân tích schedule đã được solve và tạo danh sách các ScheduleConflict.
    /// Gọi sau khi TabuSearchSolver hoàn tất.
    /// </summary>
    List<ScheduleConflict> Analyze(Schedule schedule);
}
