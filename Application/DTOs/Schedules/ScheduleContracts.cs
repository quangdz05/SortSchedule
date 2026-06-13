using SortSchedule.Domain.Enums;
using System.Text.Json.Serialization;

namespace SortSchedule.Application.DTOs.Schedules;

public sealed class TeacherDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? SpecificRequirements { get; init; }
    public TeacherType TeacherType { get; init; }
    public string? Timezone { get; init; }
    public int MaxSlotsPerWeek { get; init; }
}

public sealed class RoomDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int Capacity { get; init; }
    public RoomType RoomType { get; init; }
}

public sealed class StudentGroupDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int Size { get; init; }
    public int MajorId { get; init; }
    public int? Year { get; init; }
}

public sealed class FacultyDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}

public sealed class MajorDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int FacultyId { get; init; }
}

public sealed class CourseDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public RoomType? RequiredRoomType { get; init; }
    public CourseType CourseType { get; init; }
    public int SessionsPerWeek { get; init; }
    public int SessionsPerSession { get; init; } = 2;
    public DeliveryMode DeliveryMode { get; init; }
}

// Legacy SubjectDto
public sealed class SubjectDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public RoomType? RequiredRoomType { get; init; }
}

public sealed class CourseSectionDto
{
    public int Id { get; init; }
    public int CourseId { get; init; }
    public List<int> StudentGroupIds { get; init; } = [];
    public List<SectionTeacherDto> SectionTeachers { get; init; } = [];
}

public sealed class SectionTeacherDto
{
    public int Id { get; init; }
    public int CourseSectionId { get; init; }
    public int TeacherId { get; init; }
    public int? SessionIndex { get; init; }
    public TeacherRole Role { get; init; }
}

/// <summary>Response-only: bỏ CourseSectionId (trùng parent).</summary>
public sealed class SectionTeacherResultDto
{
    public int Id { get; init; }
    public int TeacherId { get; init; }
    public int? SessionIndex { get; init; }
    public TeacherRole Role { get; init; }
}

public sealed class AvailableWindowDto
{
    public int Id { get; init; }
    public AvailableWindowEntityType EntityType { get; init; }
    public int EntityId { get; init; }
    public DayOfWeek DayOfWeek { get; init; }
    public TimeSpan StartTime { get; init; }
    public TimeSpan EndTime { get; init; }
    public bool IsLocked { get; init; }
}

public sealed class LecturerConstraintDto
{
    public int Id { get; init; }
    public int TeacherId { get; init; }
    public int TimeSlotId { get; init; }
    public bool IsPreferred { get; init; }
    public int Weight { get; init; }
}

public sealed class ScheduleConflictDto
{
    public int Id { get; init; }
    public int ScheduleId { get; init; }
    public ConflictType ConflictType { get; init; }
    public ConflictLevel Level { get; init; }
    public string Description { get; init; } = string.Empty;
    public List<int> AffectedEntityIds { get; init; } = [];
}

public sealed class TimeSlotDto
{
    public int Id { get; init; }
    public DayOfWeek DayOfWeek { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
}

public sealed class LessonDto
{
    public int Id { get; init; }
    
    // Legacy fields
    public int TeacherId { get; init; }
    public int StudentGroupId { get; init; }
    public int SubjectId { get; init; }
    public RoomType? RequiredRoomType { get; init; }
    public DeliveryMode DeliveryMode { get; init; }

    // V2.0 fields
    public int CourseSectionId { get; init; }
    public int SessionIndex { get; init; }
    public bool IsPinned { get; init; }

    /// <summary>Số tiết liên tiếp mà lesson này chiếm (từ Course.SessionsPerSession).</summary>
    public int SessionDuration { get; init; }

    public int? RoomId { get; init; }
    public int? TimeSlotId { get; init; }

    /// <summary>Solver không thể tự động xếp lịch — cần người dùng xếp tay.</summary>
    public bool IsAutoPlaceFailed { get; init; }
}

/// <summary>Response-only: bỏ 5 legacy fields, chỉ giữ V2.0 fields.</summary>
public sealed class LessonResultDto
{
    public int Id { get; init; }
    public int CourseSectionId { get; init; }
    public int SessionIndex { get; init; }
    public bool IsPinned { get; init; }
    public int SessionDuration { get; init; }
    public int? RoomId { get; init; }
    public int? TimeSlotId { get; init; }
    public bool IsAutoPlaceFailed { get; init; }
}

public sealed class ScheduleDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    
    public List<TeacherDto> Teachers { get; init; } = [];
    public List<RoomDto> Rooms { get; init; } = [];
    public List<StudentGroupDto> StudentGroups { get; init; } = [];
    public List<SubjectDto> Subjects { get; init; } = [];
    public List<CourseDto> Courses { get; init; } = [];
    public List<TimeSlotDto> TimeSlots { get; init; } = [];
    public List<LessonDto> Lessons { get; init; } = [];
    public List<CourseSectionDto> CourseSections { get; init; } = [];
    public List<AvailableWindowDto> AvailableWindows { get; init; } = [];
    public List<LecturerConstraintDto> LecturerConstraints { get; init; } = [];
    public List<ScheduleConflictDto> Conflicts { get; init; } = [];

    public int HardScore { get; init; }
    public int SoftScore { get; init; }
}

/// <summary>Response-only CourseSection: dùng SectionTeacherResultDto (bỏ trường trùng).</summary>
public sealed class CourseSectionResultDto
{
    public int Id { get; init; }
    public int CourseId { get; init; }
    public List<int> StudentGroupIds { get; init; } = [];
    public List<SectionTeacherResultDto> SectionTeachers { get; init; } = [];
}

/// <summary>
/// DTO gọn cho API response — bỏ: Subjects (legacy), AvailableWindows (input),
/// LecturerConstraints (input), và dùng LessonResultDto (bỏ legacy fields).
/// </summary>
public sealed class ScheduleResultDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;

    public List<TeacherDto> Teachers { get; init; } = [];
    public List<RoomDto> Rooms { get; init; } = [];
    public List<StudentGroupDto> StudentGroups { get; init; } = [];
    public List<CourseDto> Courses { get; init; } = [];
    public List<TimeSlotDto> TimeSlots { get; init; } = [];
    public List<LessonResultDto> Lessons { get; init; } = [];
    public List<CourseSectionResultDto> CourseSections { get; init; } = [];
    public List<ScheduleConflictDto> Conflicts { get; init; } = [];

    public int HardScore { get; init; }
    public int SoftScore { get; init; }
}

public sealed class SolveScheduleRequest
{
    public string Name { get; init; } = "New Schedule";
    public List<int> CourseSectionIds { get; init; } = [];
}

public sealed class SolveScheduleResponse
{
    public string? ScenarioId { get; init; }
    public string Source { get; init; } = string.Empty;
    public int HardScore { get; init; }
    public int SoftScore { get; init; }
    public ScheduleResultDto Schedule { get; init; } = new();
}

public sealed class SolveScheduleStatusResponse
{
    public string ScenarioId { get; init; } = string.Empty;

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public SolveStatus Status { get; init; }

    public SolveScheduleResponse? Result { get; init; }

    public string? ErrorMessage { get; init; }
}

// ─── Sprint 3 DTOs ───────────────────────────────────────────────────────────

/// <summary>
/// Thông tin một lần di chuyển (hoặc gán) của Lesson.
/// </summary>
public sealed class LessonMove
{
    public int LessonId { get; init; }
    public int? NewTimeSlotId { get; init; }
    public int? NewRoomId { get; init; }
}

/// <summary>
/// Session-based: FE gửi sessionId (= jobId nhận từ khi solve xong) + danh sách di chuyển.
/// BE load Schedule từ in-memory session store — không query DB.
/// </summary>
public sealed class EvaluateMoveRequest
{
    public string SessionId { get; init; } = string.Empty;
    public List<LessonMove> Moves { get; init; } = [];
}

public sealed class EvaluateMoveResponse
{
    public int OldHardScore { get; init; }
    public int NewHardScore { get; init; }
    public int HardScoreDelta { get; init; }
    public List<ScheduleConflictDto> AddedConflicts { get; init; } = [];
    public List<ScheduleConflictDto> ResolvedConflicts { get; init; } = [];
}

public sealed class ApplyMoveRequest
{
    public string SessionId { get; init; } = string.Empty;
    public List<LessonMove> Moves { get; init; } = [];
}

public sealed class ApplyMoveResponse
{
    public bool Success { get; init; }
    public List<ScheduleConflictDto> Conflicts { get; init; } = [];
    public int NewHardScore { get; init; }
    public int NewSoftScore { get; init; }
}

/// <summary>
/// Session-based: FE gửi sessionId (= jobId) + lessonId.
/// BE load Schedule từ in-memory session store.
/// </summary>
public sealed class LessonDetailRequest
{
    public string SessionId { get; init; } = string.Empty;
    public int LessonId { get; init; }
}

/// <summary>
/// Response sau khi save session vào DB thành công.
/// </summary>
public sealed class SaveSessionResponse
{
    public int ScheduleId { get; init; }
    public string Message { get; init; } = string.Empty;
}

public sealed class LessonDetailResponse
{
    public int LessonId { get; init; }
    public string CourseName { get; init; } = string.Empty;
    public List<string> TeacherNames { get; init; } = [];
    public List<string> StudentGroupNames { get; init; } = [];
    public string? TimeSlotLabel { get; init; }
    public string? RoomName { get; init; }
    public bool IsPinned { get; init; }
    public bool IsAutoPlaceFailed { get; init; }
    public List<ScheduleConflictDto> ActiveConflicts { get; init; } = [];
    public List<string> TeacherConditions { get; init; } = [];
}

public sealed class SolverProgressDto
{
    public string Phase { get; init; } = string.Empty;
    public int Iteration { get; init; }
    public int MaxIterations { get; init; }
    public int Percentage { get; init; }
}

public sealed class SolveJobStatusResponse
{
    public string JobId { get; init; } = string.Empty;

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public SolveStatus Status { get; init; }

    public SolverProgressDto? Progress { get; init; }
    public SolveScheduleResponse? Result { get; init; }
    public string? Error { get; init; }
}

public sealed class RegisterAvailableWindowRequest
{
    public int EntityId { get; init; }
    public AvailableWindowEntityType EntityType { get; init; }
    public DayOfWeek DayOfWeek { get; init; }
    public TimeSpan StartTime { get; init; }
    public TimeSpan EndTime { get; init; }
}

public sealed class RegisterConstraintRequest
{
    public int TeacherId { get; init; }
    public int TimeSlotId { get; init; }
    public bool IsPreferred { get; init; }
    public int Weight { get; init; }
}

// ─── Pending CourseSections ───────────────────────────────────────────────────

/// <summary>
/// Thông tin một lớp học phần đang chờ được xếp lịch (chưa có đủ Lesson được gán slot).
/// </summary>
public sealed class PendingCourseSectionDto
{
    public int Id { get; init; }
    public string SectionCode { get; init; } = string.Empty;
    public string CourseName { get; init; } = string.Empty;
    public List<string> TeacherNames { get; init; } = [];
    public List<string> StudentGroupNames { get; init; } = [];
    public DeliveryMode DeliveryMode { get; init; }
    public RoomType? RequiredRoomType { get; init; }
}

public sealed class GetPendingCourseSectionsResponse
{
    public int ScheduleId { get; init; }
    public int TotalPending { get; init; }
    public List<PendingCourseSectionDto> Items { get; init; } = [];
}
