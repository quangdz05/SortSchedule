namespace SortSchedule.Domain.Entities;

public sealed class LecturerConstraint
{
    public int Id { get; init; }

    public int TeacherId { get; init; }

    public int TimeSlotId { get; init; }

    /// <summary>
    /// true = GV ưa thích slot này, false = GV bận/không muốn dạy slot này.
    /// </summary>
    public bool IsPreferred { get; init; }

    /// <summary>
    /// Trọng số penalty nếu vi phạm (10-50). Càng cao = GV càng muốn/không muốn.
    /// </summary>
    public int Weight { get; init; } = 10;
}
