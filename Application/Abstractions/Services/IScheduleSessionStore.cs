using SortSchedule.Domain.Entities;

namespace SortSchedule.Application.Abstractions.Services;

/// <summary>
/// Lưu trữ Schedule đã được giải (solved) trên bộ nhớ RAM sau khi thuật toán chạy xong.
/// User có thể thực hiện các thao tác (evaluate-move, hover-lesson) trên session này
/// trước khi gọi Save để ghi vào DB.
/// </summary>
public interface IScheduleSessionStore
{
    /// <summary>Lưu schedule đã solve vào store với key = sessionId (= jobId).</summary>
    void Store(string sessionId, Schedule schedule);

    /// <summary>Lấy schedule từ store. Trả về null nếu session không tồn tại.</summary>
    Schedule? Get(string sessionId);

    /// <summary>Xóa session khỏi store (gọi sau khi đã save vào DB thành công).</summary>
    void Remove(string sessionId);
}
