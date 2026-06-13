using SortSchedule.Domain.Common;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;

namespace SortSchedule.Application.DTOs.Schedules;

public static class ScheduleMappings
{
    public static Schedule ToDomain(this ScheduleDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        return new Schedule
        {
            Id = dto.Id,
            Name = dto.Name,
            Teachers = dto.Teachers.Select(static item => new Teacher
            {
                Id = item.Id,
                Name = item.Name,
                SpecificRequirements = item.SpecificRequirements,
                TeacherType = item.TeacherType,
                Timezone = item.Timezone,
                MaxSlotsPerWeek = item.MaxSlotsPerWeek
            }).ToList(),
            Rooms = dto.Rooms.Select(static item => new Room
            {
                Id = item.Id,
                Name = item.Name,
                Capacity = item.Capacity,
                RoomType = item.RoomType
            }).ToList(),
            StudentGroups = dto.StudentGroups.Select(static item => new StudentGroup
            {
                Id = item.Id,
                Name = item.Name,
                Size = item.Size,
                MajorId = item.MajorId
            }).ToList(),
            Subjects = dto.Subjects.Select(static item => new Subject
            {
                Id = item.Id,
                Name = item.Name,
                RequiredRoomType = item.RequiredRoomType
            }).ToList(),
            Courses = dto.Courses.Select(static item => new Course
            {
                Id = item.Id,
                Name = item.Name,
                RequiredRoomType = item.RequiredRoomType,
                CourseType = item.CourseType,
                SessionsPerWeek = item.SessionsPerWeek,
                SessionsPerSession = item.SessionsPerSession > 0 ? item.SessionsPerSession : 2,
                DeliveryMode = item.DeliveryMode
            }).ToList(),
            TimeSlots = dto.TimeSlots.Select(static item => new TimeSlot
            {
                Id = item.Id,
                DayOfWeek = item.DayOfWeek,
                StartTime = item.StartTime,
                EndTime = item.EndTime
            }).ToList(),
            CourseSections = dto.CourseSections.Select(static item => new CourseSection
            {
                Id = item.Id,
                CourseId = item.CourseId,
                // We're omitting StudentGroups mapping from DTO list of IDs here for simplicity, 
                // in reality we might need to resolve them from the Context.
                SectionTeachers = item.SectionTeachers.Select(st => new SectionTeacher
                {
                    Id = st.Id,
                    CourseSectionId = st.CourseSectionId,
                    TeacherId = st.TeacherId,
                    SessionIndex = st.SessionIndex,
                    Role = st.Role
                }).ToList()
            }).ToList(),
            AvailableWindows = dto.AvailableWindows.Select(static item => new AvailableWindow
            {
                Id = item.Id,
                EntityType = item.EntityType,
                EntityId = item.EntityId,
                DayOfWeek = item.DayOfWeek,
                StartTime = item.StartTime,
                EndTime = item.EndTime,
                IsLocked = item.IsLocked
            }).ToList(),
            LecturerConstraints = dto.LecturerConstraints.Select(static item => new LecturerConstraint
            {
                Id = item.Id,
                TeacherId = item.TeacherId,
                TimeSlotId = item.TimeSlotId,
                IsPreferred = item.IsPreferred,
                Weight = item.Weight
            }).ToList(),
            Conflicts = dto.Conflicts.Select(static item => new ScheduleConflict
            {
                Id = item.Id,
                ScheduleId = item.ScheduleId,
                ConflictType = item.ConflictType,
                Level = item.Level,
                Description = item.Description,
                AffectedEntityIds = item.AffectedEntityIds.ToList()
            }).ToList(),
            Lessons = dto.Lessons.Select(static item => new Lesson
            {
                Id = item.Id,
                TeacherId = item.TeacherId,
                StudentGroupId = item.StudentGroupId,
                SubjectId = item.SubjectId,
                RequiredRoomType = item.RequiredRoomType,
                DeliveryMode = item.DeliveryMode,
                CourseSectionId = item.CourseSectionId,
                SessionIndex = item.SessionIndex,
                IsPinned = item.IsPinned,
                SessionDuration = item.SessionDuration,
                RoomId = item.RoomId,
                TimeSlotId = item.TimeSlotId,
                IsAutoPlaceFailed = item.IsAutoPlaceFailed
            }).ToList(),
            Score = new HardSoftScore(dto.HardScore, dto.SoftScore)
        };
    }

    public static ScheduleDto ToDto(this Schedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        return new ScheduleDto
        {
            Id = schedule.Id,
            Name = schedule.Name,
            Teachers = schedule.Teachers.Select(static item => new TeacherDto
            {
                Id = item.Id,
                Name = item.Name,
                SpecificRequirements = item.SpecificRequirements,
                TeacherType = item.TeacherType,
                Timezone = item.Timezone,
                MaxSlotsPerWeek = item.MaxSlotsPerWeek
            }).ToList(),
            Rooms = schedule.Rooms.Select(static item => new RoomDto
            {
                Id = item.Id,
                Name = item.Name,
                Capacity = item.Capacity,
                RoomType = item.RoomType
            }).ToList(),
            StudentGroups = schedule.StudentGroups.Select(static item => new StudentGroupDto
            {
                Id = item.Id,
                Name = item.Year.HasValue ? $"{item.Name} (Năm {item.Year})" : item.Name,
                Size = item.Size,
                MajorId = item.MajorId,
                Year = item.Year
            }).ToList(),
            Subjects = schedule.Subjects.Select(static item => new SubjectDto
            {
                Id = item.Id,
                Name = item.Name,
                RequiredRoomType = item.RequiredRoomType
            }).ToList(),
            Courses = schedule.Courses.Select(static item => new CourseDto
            {
                Id = item.Id,
                Name = item.Name,
                RequiredRoomType = item.RequiredRoomType,
                CourseType = item.CourseType,
                SessionsPerWeek = item.SessionsPerWeek,
                SessionsPerSession = item.SessionsPerSession,
                DeliveryMode = item.DeliveryMode
            }).ToList(),
            TimeSlots = schedule.TimeSlots.Select(static item => new TimeSlotDto
            {
                Id = item.Id,
                DayOfWeek = item.DayOfWeek,
                StartTime = item.StartTime,
                EndTime = item.EndTime
            }).ToList(),
            CourseSections = schedule.CourseSections.Select(static item => new CourseSectionDto
            {
                Id = item.Id,
                CourseId = item.CourseId,
                StudentGroupIds = item.StudentGroups?.Select(sg => sg.Id).ToList() ?? [],
                SectionTeachers = item.SectionTeachers?.Select(st => new SectionTeacherDto
                {
                    Id = st.Id,
                    CourseSectionId = st.CourseSectionId,
                    TeacherId = st.TeacherId,
                    SessionIndex = st.SessionIndex,
                    Role = st.Role
                }).ToList() ?? []
            }).ToList(),
            AvailableWindows = schedule.AvailableWindows.Select(static item => new AvailableWindowDto
            {
                Id = item.Id,
                EntityType = item.EntityType,
                EntityId = item.EntityId,
                DayOfWeek = item.DayOfWeek,
                StartTime = item.StartTime,
                EndTime = item.EndTime,
                IsLocked = item.IsLocked
            }).ToList(),
            LecturerConstraints = schedule.LecturerConstraints.Select(static item => new LecturerConstraintDto
            {
                Id = item.Id,
                TeacherId = item.TeacherId,
                TimeSlotId = item.TimeSlotId,
                IsPreferred = item.IsPreferred,
                Weight = item.Weight
            }).ToList(),
            Conflicts = schedule.Conflicts.Select(static item => new ScheduleConflictDto
            {
                Id = item.Id,
                ScheduleId = item.ScheduleId,
                ConflictType = item.ConflictType,
                Level = item.Level,
                Description = item.Description,
                AffectedEntityIds = item.AffectedEntityIds.ToList()
            }).ToList(),
            Lessons = schedule.Lessons.Select(static item => new LessonDto
            {
                Id = item.Id,
                TeacherId = item.TeacherId,
                StudentGroupId = item.StudentGroupId,
                SubjectId = item.SubjectId,
                RequiredRoomType = item.RequiredRoomType,
                DeliveryMode = item.DeliveryMode,
                CourseSectionId = item.CourseSectionId,
                SessionIndex = item.SessionIndex,
                IsPinned = item.IsPinned,
                SessionDuration = item.SessionDuration,
                RoomId = item.RoomId,
                TimeSlotId = item.TimeSlotId,
                IsAutoPlaceFailed = item.IsAutoPlaceFailed
            }).ToList(),
            HardScore = schedule.Score.HardScore,
            SoftScore = schedule.Score.SoftScore
        };
    }

    /// <summary>
    /// Lean mapping cho API response — bỏ Subjects, AvailableWindows, LecturerConstraints,
    /// và dùng LessonResultDto (không có legacy fields).
    /// </summary>
    public static ScheduleResultDto ToResultDto(this Schedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        return new ScheduleResultDto
        {
            Id = schedule.Id,
            Name = schedule.Name,
            Teachers = schedule.Teachers.Select(static item => new TeacherDto
            {
                Id = item.Id,
                Name = item.Name,
                SpecificRequirements = item.SpecificRequirements,
                TeacherType = item.TeacherType,
                Timezone = item.Timezone,
                MaxSlotsPerWeek = item.MaxSlotsPerWeek
            }).ToList(),
            Rooms = schedule.Rooms.Select(static item => new RoomDto
            {
                Id = item.Id,
                Name = item.Name,
                Capacity = item.Capacity,
                RoomType = item.RoomType
            }).ToList(),
            StudentGroups = schedule.StudentGroups.Select(static item => new StudentGroupDto
            {
                Id = item.Id,
                Name = item.Year.HasValue ? $"{item.Name} (Năm {item.Year})" : item.Name,
                Size = item.Size,
                MajorId = item.MajorId,
                Year = item.Year
            }).ToList(),
            Courses = schedule.Courses.Select(static item => new CourseDto
            {
                Id = item.Id,
                Name = item.Name,
                RequiredRoomType = item.RequiredRoomType,
                CourseType = item.CourseType,
                SessionsPerWeek = item.SessionsPerWeek,
                SessionsPerSession = item.SessionsPerSession,
                DeliveryMode = item.DeliveryMode
            }).ToList(),
            TimeSlots = schedule.TimeSlots.Select(static item => new TimeSlotDto
            {
                Id = item.Id,
                DayOfWeek = item.DayOfWeek,
                StartTime = item.StartTime,
                EndTime = item.EndTime
            }).ToList(),
            CourseSections = schedule.CourseSections.Select(static item => new CourseSectionResultDto
            {
                Id = item.Id,
                CourseId = item.CourseId,
                StudentGroupIds = item.StudentGroups?.Select(sg => sg.Id).ToList() ?? [],
                SectionTeachers = item.SectionTeachers?.Select(st => new SectionTeacherResultDto
                {
                    Id = st.Id,
                    TeacherId = st.TeacherId,
                    SessionIndex = st.SessionIndex,
                    Role = st.Role
                }).ToList() ?? []
            }).ToList(),
            Conflicts = schedule.Conflicts.Select(static item => new ScheduleConflictDto
            {
                Id = item.Id,
                ScheduleId = item.ScheduleId,
                ConflictType = item.ConflictType,
                Level = item.Level,
                Description = item.Description,
                AffectedEntityIds = item.AffectedEntityIds.ToList()
            }).ToList(),
            Lessons = schedule.Lessons.Select(static item => new LessonResultDto
            {
                Id = item.Id,
                CourseSectionId = item.CourseSectionId,
                SessionIndex = item.SessionIndex,
                IsPinned = item.IsPinned,
                SessionDuration = item.SessionDuration,
                RoomId = item.RoomId,
                TimeSlotId = item.TimeSlotId,
                IsAutoPlaceFailed = item.IsAutoPlaceFailed
            }).ToList(),
            HardScore = schedule.Score.HardScore,
            SoftScore = schedule.Score.SoftScore
        };
    }
}
