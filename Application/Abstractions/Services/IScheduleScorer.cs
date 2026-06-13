using SortSchedule.Domain.Common;
using SortSchedule.Domain.Entities;

namespace SortSchedule.Application.Abstractions.Services;

public interface IScheduleScorer
{
    HardSoftScore CalculateScore(Schedule schedule);

    /// <summary>
    /// Trả về điểm chi tiết từng hard constraint — dùng để debug.
    /// Key = tên constraint, Value = điểm âm (0 = không vi phạm).
    /// </summary>
    Dictionary<string, int> CalculateScoreDetailed(Schedule schedule);
}
