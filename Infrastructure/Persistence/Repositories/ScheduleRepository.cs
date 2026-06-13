using Microsoft.EntityFrameworkCore;
using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Application.Abstractions.Repositories;
using SortSchedule.Application.DTOs.Schedules;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;
using SortSchedule.Infrastructure.Persistence;

namespace SortSchedule.Infrastructure.Repositories;

public sealed class ScheduleRepository(AppDbContext context) : IScheduleScenarioRepository
{
    public async Task<Schedule?> GetScenarioAsync(int scheduleId, CancellationToken cancellationToken = default)
    {
        return await context.Schedules
            .Include(s => s.Subjects)
            .Include(s => s.Lessons)
            .Include(s => s.Conflicts)
            .FirstOrDefaultAsync(s => s.Id == scheduleId, cancellationToken);
    }

    public async Task SaveScenarioAsync(Schedule schedule, CancellationToken cancellationToken = default)
    {
        if (schedule.Id == 0)
            context.Schedules.Add(schedule);
        else
            context.Schedules.Update(schedule);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task<Schedule?> GetResultAsync(int scheduleId, CancellationToken cancellationToken = default)
        => GetScenarioAsync(scheduleId, cancellationToken);

    public async Task SaveResultAsync(Schedule schedule, CancellationToken cancellationToken = default)
    {
        // Lessons từ CreateScheduleFromSectionsAsync có Id tự đặt (không tồn tại trong DB).
        // Tạo bản mới với Id = 0 để EF Core dùng INSERT thay vì UPDATE.
        var fresh = new Schedule
        {
            Id = 0,
            Name = schedule.Name,
            Teachers = schedule.Teachers,
            Rooms = schedule.Rooms,
            Courses = schedule.Courses,
            Subjects = schedule.Subjects,
            TimeSlots = schedule.TimeSlots,
            StudentGroups = schedule.StudentGroups,
            AvailableWindows = schedule.AvailableWindows,
            LecturerConstraints = schedule.LecturerConstraints,
            CourseSections = schedule.CourseSections,
            Score = schedule.Score,
            Lessons = schedule.Lessons.Select(l => new Lesson
            {
                Id = 0,
                CourseSectionId = l.CourseSectionId,
                SubjectId = l.SubjectId,
                TeacherId = l.TeacherId,
                StudentGroupId = l.StudentGroupId,
                RequiredRoomType = l.RequiredRoomType,
                DeliveryMode = l.DeliveryMode,
                SessionIndex = l.SessionIndex,
                SessionDuration = l.SessionDuration,
                IsPinned = l.IsPinned,
                TimeSlotId = l.TimeSlotId,
                RoomId = l.RoomId
            }).ToList(),
            Conflicts = schedule.Conflicts.Select(c => new ScheduleConflict
            {
                Id = 0,
                ScheduleId = 0,
                ConflictType = c.ConflictType,
                Level = c.Level,
                Description = c.Description,
                AffectedEntityIds = c.AffectedEntityIds.ToList()
            }).ToList()
        };

        context.Schedules.Add(fresh);
        await context.SaveChangesAsync(cancellationToken);

        // Copy DB-assigned Id back so callers can reference it
        schedule.Id = fresh.Id;
    }

    // Sprint 3 — Constraint management

    public async Task AddAvailableWindowAsync(AvailableWindow window, CancellationToken cancellationToken = default)
    {
        context.AvailableWindows.Add(window);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAvailableWindowAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await context.AvailableWindows.FindAsync([id], cancellationToken);
        if (entity is not null)
        {
            context.AvailableWindows.Remove(entity);
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task AddLecturerConstraintAsync(LecturerConstraint constraint, CancellationToken cancellationToken = default)
    {
        context.LecturerConstraints.Add(constraint);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteLecturerConstraintAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await context.LecturerConstraints.FindAsync([id], cancellationToken);
        if (entity is not null)
        {
            context.LecturerConstraints.Remove(entity);
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    // Sprint 4 — Load full schedule for ID-based operations

    public async Task<Schedule?> LoadFullScheduleAsync(int scheduleId, CancellationToken cancellationToken = default)
    {
        // Load the persisted schedule (Lessons + Conflicts owned by Schedule)
        var stored = await context.Schedules
            .Include(s => s.Lessons)
            .Include(s => s.Conflicts)
            .FirstOrDefaultAsync(s => s.Id == scheduleId, cancellationToken);

        if (stored is null) return null;

        // Load all master data from DB and assemble full Schedule
        var teachers = await context.Teachers.ToListAsync(cancellationToken);
        var rooms = await context.Rooms.ToListAsync(cancellationToken);
        var courses = await context.Courses.ToListAsync(cancellationToken);
        var subjects = await context.Subjects.ToListAsync(cancellationToken);
        var timeSlots = await context.TimeSlots.ToListAsync(cancellationToken);
        var studentGroups = await context.StudentGroups.ToListAsync(cancellationToken);
        var availableWindows = await context.AvailableWindows.ToListAsync(cancellationToken);
        var lecturerConstraints = await context.LecturerConstraints.ToListAsync(cancellationToken);
        var courseSections = await context.CourseSections
            .Include(cs => cs.StudentGroups)
            .Include(cs => cs.SectionTeachers)
            .ToListAsync(cancellationToken);

        return new Schedule
        {
            Id = stored.Id,
            Name = stored.Name,
            Teachers = teachers,
            Rooms = rooms,
            Courses = courses,
            Subjects = subjects,
            TimeSlots = timeSlots,
            StudentGroups = studentGroups,
            AvailableWindows = availableWindows,
            LecturerConstraints = lecturerConstraints,
            CourseSections = courseSections,
            Lessons = stored.Lessons,
            Conflicts = stored.Conflicts,
            Score = stored.Score
        };
    }

    // Sprint 4 — Master Backlog (All pending course sections)

    public async Task<GetPendingCourseSectionsResponse> GetAllPendingSectionsAsync(
        CancellationToken cancellationToken = default)
    {
        // Load all CourseSections with SectionTeachers and StudentGroups
        var sections = await context.CourseSections
            .Include(cs => cs.StudentGroups)
            .Include(cs => cs.SectionTeachers)
            .ToListAsync(cancellationToken);

        // Load all Courses and Teachers into lookup dictionaries for mapping
        var courseById = await context.Courses
            .ToDictionaryAsync(c => c.Id, cancellationToken);

        var teacherById = await context.Teachers
            .ToDictionaryAsync(t => t.Id, cancellationToken);

        var items = new List<PendingCourseSectionDto>();
        foreach (var cs in sections)
        {
            if (!courseById.TryGetValue(cs.CourseId, out var course)) continue;

            items.Add(new PendingCourseSectionDto
            {
                Id = cs.Id,
                SectionCode = cs.SectionCode,
                CourseName = course.Name,
                DeliveryMode = course.DeliveryMode,
                RequiredRoomType = course.RequiredRoomType,
                TeacherNames = cs.SectionTeachers
                    .Where(st => teacherById.ContainsKey(st.TeacherId))
                    .Select(st => teacherById[st.TeacherId].Name)
                    .ToList(),
                StudentGroupNames = cs.StudentGroups
                    .Select(g => g.Year.HasValue ? $"{g.Name} (Năm {g.Year})" : g.Name)
                    .ToList()
            });
        }

        return new GetPendingCourseSectionsResponse
        {
            ScheduleId = 0, // Master list, not tied to a specific scenario result
            TotalPending = items.Count,
            Items = items
        };
    }

    public async Task<Schedule> CreateScheduleFromSectionsAsync(
        List<int> courseSectionIds, 
        string name, 
        CancellationToken cancellationToken = default)
    {
        // 1. Load all Master Data
        var teachers = await context.Teachers.ToListAsync(cancellationToken);
        var rooms = await context.Rooms.ToListAsync(cancellationToken);
        var courses = await context.Courses.ToListAsync(cancellationToken);
        var subjects = await context.Subjects.ToListAsync(cancellationToken);
        var timeSlots = await context.TimeSlots.ToListAsync(cancellationToken);
        var studentGroups = await context.StudentGroups.ToListAsync(cancellationToken);
        var availableWindows = await context.AvailableWindows.ToListAsync(cancellationToken);
        var lecturerConstraints = await context.LecturerConstraints.ToListAsync(cancellationToken);
        
        // 2. Load requested CourseSections
        var courseSections = await context.CourseSections
            .Include(cs => cs.StudentGroups)
            .Include(cs => cs.SectionTeachers)
            .Where(cs => courseSectionIds.Contains(cs.Id))
            .ToListAsync(cancellationToken);

        var courseById = courses.ToDictionary(c => c.Id);

        // 3. Create Lessons (sessions) for each section
        var lessons = new List<Lesson>();
        var lessonIdCounter = 1;

        foreach (var cs in courseSections)
        {
            if (!courseById.TryGetValue(cs.CourseId, out var course)) continue;

            // Create 'SessionsPerWeek' lessons for this section
            for (int i = 0; i < course.SessionsPerWeek; i++)
            {
                lessons.Add(new Lesson
                {
                    Id = lessonIdCounter++,
                    CourseSectionId = cs.Id,
                    SubjectId = cs.CourseId,
                    RequiredRoomType = course.RequiredRoomType,
                    DeliveryMode = course.DeliveryMode,
                    SessionIndex = i + 1,            // 1-based session index
                    SessionDuration = course.SessionsPerSession, // ← số tiết/buổi
                    IsPinned = false
                });
            }
        }

        return new Schedule
        {
            Name = name,
            Teachers = teachers,
            Rooms = rooms,
            Courses = courses,
            Subjects = subjects,
            TimeSlots = timeSlots,
            StudentGroups = studentGroups,
            AvailableWindows = availableWindows,
            LecturerConstraints = lecturerConstraints,
            CourseSections = courseSections,
            Lessons = lessons,
            Conflicts = [],
            Score = new Domain.Common.HardSoftScore(0, 0)
        };
    }
}


