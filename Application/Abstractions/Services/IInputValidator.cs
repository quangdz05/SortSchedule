using SortSchedule.Domain.Entities;
using Shared.Common;

namespace SortSchedule.Application.Abstractions.Services;

public interface IInputValidator
{
    /// <summary>
    /// Validate dữ liệu đầu vào trước khi chạy solver.
    /// Trả về lỗi chi tiết nếu dữ liệu thiếu/không hợp lệ.
    /// </summary>
    Result<bool> Validate(Schedule schedule);
}
