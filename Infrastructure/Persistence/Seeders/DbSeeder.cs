using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SortSchedule.Application.Abstractions;
using SortSchedule.Application.Abstractions.Services.Auth;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;
using SortSchedule.Infrastructure.Persistence.Configurations;

namespace SortSchedule.Infrastructure.Persistence.Seeders;

public sealed class DbSeeder(AppDbContext db, ILogger<DbSeeder> logger, IPasswordHasher passwordHasher) : IDbSeeder
{
    private readonly AppDbContext _db = db;
    private readonly ILogger<DbSeeder> _logger = logger;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var data = await LoadSeedDataAsync(cancellationToken);

        await SeedFacultiesAsync(data, cancellationToken);
        var facultyMap = await _db.Faculties.ToDictionaryAsync(f => f.Name, f => f.Id, cancellationToken);

        await SeedMajorsAsync(data, facultyMap, cancellationToken);
        var majorMap = await _db.Majors.ToDictionaryAsync(m => m.Name, m => m.Id, cancellationToken);

        await SeedTeachersAsync(data, cancellationToken);
        await SeedRoomsAsync(data, cancellationToken);
        await SeedSubjectsAsync(data, cancellationToken);
        await SeedCoursesAsync(data, cancellationToken);
        var courseMap = await _db.Courses.ToDictionaryAsync(c => c.Name, c => c.Id, cancellationToken);

        await SeedStudentGroupsAsync(data, majorMap, cancellationToken);
        await SeedTimeSlotsAsync(data, cancellationToken);
        await SeedCurriculumEntriesAsync(data, majorMap, courseMap, cancellationToken);
        await SeedCourseSectionsAsync(data, cancellationToken);
        await SeedAvailableWindowsAsync(data, cancellationToken);
        await SeedAdminUserAsync(cancellationToken);
    }

    private async Task SeedAdminUserAsync(CancellationToken cancellationToken)
    {
        const string adminEmail = "admin@sortschedule.local";
        const string adminPassword = "Admin@123";
        const string adminUserName = "Administrator";

        if (await _db.Users.AnyAsync(u => u.Email == adminEmail, cancellationToken))
        {
            _logger.LogInformation("Admin user already exists — skipping");
            return;
        }

        var adminUser = new AppUser
        {
            UserName = adminUserName,
            Email = adminEmail,
            PasswordHash = _passwordHasher.Hash(adminPassword)
        };

        _db.Users.Add(adminUser);
        await _db.SaveChangesAsync(cancellationToken);

        _db.UserRoles.Add(new UserRole
        {
            UserId = adminUser.Id,
            RoleId = DefaultRoleIds.Admin
        });
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Admin user seeded: {Email}", adminEmail);
    }

    private static string ResolveSeedDataPath()
    {
        var primary = Path.Combine(AppContext.BaseDirectory, "seed_data.json");
        if (File.Exists(primary))
        {
            return primary;
        }

        var fallback = Path.Combine(Directory.GetCurrentDirectory(), "seed_data.json");
        if (File.Exists(fallback))
        {
            return fallback;
        }

        throw new FileNotFoundException("seed_data.json was not found. Ensure it is copied to the output directory.", primary);
    }

    private static async Task<SeedData> LoadSeedDataAsync(CancellationToken cancellationToken)
    {
        var path = ResolveSeedDataPath();
        var json = await File.ReadAllTextAsync(path, cancellationToken);

        var data = JsonSerializer.Deserialize<SeedData>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        return data ?? new SeedData();
    }

    private async Task SeedFacultiesAsync(SeedData data, CancellationToken cancellationToken)
    {
        if (await _db.Faculties.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Faculties already seeded — skipping");
            return;
        }

        var entities = data.Faculties
            .Select(f => new Faculty { Name = f.Name })
            .ToList();

        if (entities.Count == 0)
        {
            _logger.LogInformation("No faculties found in seed data — skipping");
            return;
        }

        _db.Faculties.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} faculties", entities.Count);
    }

    private async Task SeedMajorsAsync(SeedData data, IReadOnlyDictionary<string, int> facultyMap, CancellationToken cancellationToken)
    {
        if (await _db.Majors.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Majors already seeded — skipping");
            return;
        }

        var entities = new List<Major>();
        foreach (var major in data.Majors)
        {
            if (!facultyMap.TryGetValue(major.FacultyName, out var facultyId))
            {
                _logger.LogWarning("Faculty '{FacultyName}' not found for major '{MajorName}'", major.FacultyName, major.Name);
                continue;
            }

            entities.Add(new Major
            {
                Name = major.Name,
                FacultyId = facultyId
            });
        }

        if (entities.Count == 0)
        {
            _logger.LogInformation("No majors found in seed data — skipping");
            return;
        }

        _db.Majors.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} majors", entities.Count);
    }

    private async Task SeedTeachersAsync(SeedData data, CancellationToken cancellationToken)
    {
        if (await _db.Teachers.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Teachers already seeded — skipping");
            return;
        }

        var entities = data.Teachers
            .Select(t => new Teacher
            {
                Name = t.Name,
                TeacherType = (TeacherType)t.TeacherType,
                Timezone = t.Timezone,
                MaxSlotsPerWeek = t.MaxSlotsPerWeek
            })
            .ToList();

        if (entities.Count == 0)
        {
            _logger.LogInformation("No teachers found in seed data — skipping");
            return;
        }

        _db.Teachers.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} teachers", entities.Count);
    }

    private async Task SeedRoomsAsync(SeedData data, CancellationToken cancellationToken)
    {
        if (await _db.Rooms.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Rooms already seeded — skipping");
            return;
        }

        var entities = data.Rooms
            .Select(r => new Room
            {
                Name = r.Name,
                Capacity = r.Capacity,
                RoomType = (RoomType)r.RoomType
            })
            .ToList();

        if (entities.Count == 0)
        {
            _logger.LogInformation("No rooms found in seed data — skipping");
            return;
        }

        _db.Rooms.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} rooms", entities.Count);
    }

    private async Task SeedSubjectsAsync(SeedData data, CancellationToken cancellationToken)
    {
        if (await _db.Subjects.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Subjects already seeded — skipping");
            return;
        }

        var entities = data.Subjects
            .Select(s => new Subject
            {
                Name = s.Name,
                RequiredRoomType = s.RequiredRoomType is null ? null : (RoomType)s.RequiredRoomType.Value
            })
            .ToList();

        if (entities.Count == 0)
        {
            _logger.LogInformation("No subjects found in seed data — skipping");
            return;
        }

        _db.Subjects.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} subjects", entities.Count);
    }

    private async Task SeedCoursesAsync(SeedData data, CancellationToken cancellationToken)
    {
        if (await _db.Courses.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Courses already seeded — skipping");
            return;
        }

        var entities = data.Courses
            .Select(c => new Course
            {
                Name = c.Name,
                RequiredRoomType = c.RequiredRoomType is null ? null : (RoomType)c.RequiredRoomType.Value,
                CourseType = (CourseType)c.CourseType,
                SessionsPerWeek = c.SessionsPerWeek,
                SessionsPerSession = c.SessionsPerSession > 0 ? c.SessionsPerSession : 2, // default 2 nếu không có
                DeliveryMode = (DeliveryMode)c.DeliveryMode
            })
            .ToList();

        if (entities.Count == 0)
        {
            _logger.LogInformation("No courses found in seed data — skipping");
            return;
        }

        _db.Courses.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} courses", entities.Count);
    }

    private async Task SeedStudentGroupsAsync(
        SeedData data,
        IReadOnlyDictionary<string, int> majorMap,
        CancellationToken cancellationToken)
    {
        if (await _db.StudentGroups.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Student groups already seeded — skipping");
            return;
        }

        // Build id→name reverse map for format mới (majorId trực tiếp)
        var idToMajorId = majorMap.ToDictionary(kv => kv.Value, kv => kv.Value);

        var entities = new List<StudentGroup>();
        foreach (var group in data.StudentGroups)
        {
            int majorId;

            if (group.MajorId.HasValue)
            {
                // Format mới: majorId là position-based (1-indexed) từ seed data
                // Map theo thứ tự insert vào DB (seeder insert theo thứ tự trong file)
                var majorsOrdered = await _db.Majors.OrderBy(m => m.Id).ToListAsync(cancellationToken);
                var idx = group.MajorId.Value - 1; // 1-indexed → 0-indexed
                if (idx < 0 || idx >= majorsOrdered.Count)
                {
                    _logger.LogWarning("MajorId {MajorId} out of range for student group '{GroupName}'", group.MajorId, group.Name);
                    continue;
                }
                majorId = majorsOrdered[idx].Id;
            }
            else if (!string.IsNullOrEmpty(group.MajorName) && majorMap.TryGetValue(group.MajorName, out var mapped))
            {
                // Format cũ: tra cứu theo tên
                majorId = mapped;
            }
            else
            {
                _logger.LogWarning("Cannot resolve major for student group '{GroupName}'", group.Name);
                continue;
            }

            // Year: ưu tiên field Year trong JSON, fallback parse từ tên
            int? year = group.Year;
            if (!year.HasValue)
            {
                var yearMatch = System.Text.RegularExpressions.Regex.Match(group.Name, @"-Y(\d)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                year = yearMatch.Success ? int.Parse(yearMatch.Groups[1].Value) : null;
            }

            entities.Add(new StudentGroup
            {
                Name = group.Name,
                Size = group.Size,
                MajorId = majorId,
                Year = year
            });
        }

        if (entities.Count == 0)
        {
            _logger.LogInformation("No student groups found in seed data — skipping");
            return;
        }

        _db.StudentGroups.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} student groups", entities.Count);
    }

    private async Task SeedTimeSlotsAsync(SeedData data, CancellationToken cancellationToken)
    {
        if (await _db.TimeSlots.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Time slots already seeded — skipping");
            return;
        }

        var entities = new List<TimeSlot>();
        foreach (var slot in data.TimeSlots)
        {
            entities.Add(new TimeSlot
            {
                DayOfWeek = (DayOfWeek)slot.DayOfWeek,
                StartTime = ParseTime(slot.StartTime),
                EndTime = ParseTime(slot.EndTime)
            });
        }

        if (entities.Count == 0)
        {
            _logger.LogInformation("No time slots found in seed data — skipping");
            return;
        }

        _db.TimeSlots.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} time slots", entities.Count);
    }

    private async Task SeedCurriculumEntriesAsync(
        SeedData data,
        IReadOnlyDictionary<string, int> majorMap,
        IReadOnlyDictionary<string, int> courseMap,
        CancellationToken cancellationToken)
    {
        if (await _db.CurriculumEntries.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Curriculum entries already seeded — skipping");
            return;
        }

        var entities = new List<CurriculumEntry>();
        foreach (var entry in data.CurriculumEntries)
        {
            if (!majorMap.TryGetValue(entry.MajorName, out var majorId))
            {
                _logger.LogWarning("Major '{MajorName}' not found for curriculum entry '{CourseName}'", entry.MajorName, entry.CourseName);
                continue;
            }

            if (!courseMap.TryGetValue(entry.CourseName, out var courseId))
            {
                _logger.LogWarning("Course '{CourseName}' not found for curriculum entry '{MajorName}'", entry.CourseName, entry.MajorName);
                continue;
            }

            entities.Add(new CurriculumEntry
            {
                MajorId = majorId,
                CourseId = courseId,
                Semester = entry.Semester
            });
        }

        if (entities.Count == 0)
        {
            _logger.LogInformation("No curriculum entries found in seed data — skipping");
            return;
        }

        _db.CurriculumEntries.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} curriculum entries", entities.Count);
    }

    private async Task SeedCourseSectionsAsync(
        SeedData data,
        CancellationToken cancellationToken)
    {
        if (await _db.CourseSections.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Course sections already seeded — skipping");
            return;
        }

        // Build lookup maps (ID position-based từ DB)
        var coursesOrdered = await _db.Courses.OrderBy(c => c.Id).ToListAsync(cancellationToken);
        var groupsOrdered = await _db.StudentGroups.OrderBy(g => g.Id).ToListAsync(cancellationToken);
        var teachersOrdered = await _db.Teachers.OrderBy(t => t.Id).ToListAsync(cancellationToken);

        // Map từ seed ID (position 1-indexed) → DB Id thực tế
        int ResolveCourseId(int seedId) => seedId > 0 && seedId <= coursesOrdered.Count ? coursesOrdered[seedId - 1].Id : -1;
        int ResolveGroupId(int seedId) => seedId > 0 && seedId <= groupsOrdered.Count ? groupsOrdered[seedId - 1].Id : -1;
        int ResolveTeacherId(int seedId) => seedId > 0 && seedId <= teachersOrdered.Count ? teachersOrdered[seedId - 1].Id : -1;

        var entities = new List<CourseSection>();
        foreach (var section in data.CourseSections)
        {
            int courseId;
            string sectionCode = section.SectionCode ?? $"SEC-{section.Id}";

            // Format mới: dùng CourseId trực tiếp
            if (section.CourseId > 0)
            {
                courseId = ResolveCourseId(section.CourseId);
                if (courseId < 0)
                {
                    _logger.LogWarning("CourseId {CourseId} not found for section {SectionId}", section.CourseId, section.Id);
                    continue;
                }
            }
            else if (!string.IsNullOrEmpty(section.CourseName))
            {
                // Format cũ: tra theo tên
                var course = await _db.Courses.FirstOrDefaultAsync(c => c.Name == section.CourseName, cancellationToken);
                if (course is null)
                {
                    _logger.LogWarning("Course '{CourseName}' not found for section '{SectionCode}'", section.CourseName, sectionCode);
                    continue;
                }
                courseId = course.Id;
            }
            else
            {
                _logger.LogWarning("Section {SectionId} has neither CourseId nor CourseName — skipping", section.Id);
                continue;
            }

            // Resolve student groups
            var studentGroups = new List<StudentGroup>();
            if (section.StudentGroupsId.Count > 0)
            {
                // Format mới: ID list
                foreach (var gid in section.StudentGroupsId.Distinct())
                {
                    var dbId = ResolveGroupId(gid);
                    var grp = groupsOrdered.FirstOrDefault(g => g.Id == dbId);
                    if (grp is not null) studentGroups.Add(grp);
                    else _logger.LogWarning("StudentGroupId {Gid} not found for section {SectionId}", gid, section.Id);
                }
            }
            else
            {
                // Format cũ: tên
                foreach (var name in section.StudentGroupNames.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    var grp = groupsOrdered.FirstOrDefault(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase));
                    if (grp is not null) studentGroups.Add(grp);
                    else _logger.LogWarning("Student group '{Name}' not found for section '{SectionCode}'", name, sectionCode);
                }
            }

            if (studentGroups.Count == 0)
            {
                _logger.LogWarning("Section {SectionId} has no valid student groups — skipping", section.Id);
                continue;
            }

            // Resolve section teachers
            var sectionTeachers = new List<SectionTeacher>();
            if (section.SectionTeachers.Count > 0)
            {
                // Format mới: nested objects với teacherId
                foreach (var st in section.SectionTeachers)
                {
                    var dbTeacherId = ResolveTeacherId(st.TeacherId);
                    if (dbTeacherId < 0)
                    {
                        _logger.LogWarning("TeacherId {Tid} not found for section {SectionId}", st.TeacherId, section.Id);
                        continue;
                    }
                    sectionTeachers.Add(new SectionTeacher
                    {
                        TeacherId = dbTeacherId,
                        Role = st.Role == 0 ? TeacherRole.Main : TeacherRole.Assistant
                    });
                }
            }
            else
            {
                // Format cũ: danh sách tên
                foreach (var name in section.TeacherNames.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    var teacher = teachersOrdered.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
                    if (teacher is not null)
                        sectionTeachers.Add(new SectionTeacher { TeacherId = teacher.Id, Role = TeacherRole.Main });
                    else
                        _logger.LogWarning("Teacher '{Name}' not found for section '{SectionCode}'", name, sectionCode);
                }
            }

            if (sectionTeachers.Count == 0)
            {
                _logger.LogWarning("Section {SectionId} has no valid teachers — skipping", section.Id);
                continue;
            }

            entities.Add(new CourseSection
            {
                CourseId = courseId,
                SectionCode = sectionCode,
                StudentGroups = studentGroups,
                SectionTeachers = sectionTeachers
            });
        }

        if (entities.Count == 0)
        {
            _logger.LogInformation("No course sections found in seed data — skipping");
            return;
        }

        _db.CourseSections.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} course sections", entities.Count);
    }

    private async Task SeedAvailableWindowsAsync(
        SeedData data,
        CancellationToken cancellationToken)
    {
        if (await _db.AvailableWindows.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Available windows already seeded — skipping");
            return;
        }

        // Build teacher lookup by seed position (1-indexed)
        var teachersOrdered = await _db.Teachers.OrderBy(t => t.Id).ToListAsync(cancellationToken);
        int ResolveTeacherId(int seedId) => seedId > 0 && seedId <= teachersOrdered.Count ? teachersOrdered[seedId - 1].Id : -1;

        var entities = new List<AvailableWindow>();
        foreach (var window in data.AvailableWindows)
        {
            int entityId;

            if (!string.IsNullOrEmpty(window.TeacherName))
            {
                // Format cũ: tra theo tên
                var teacher = teachersOrdered.FirstOrDefault(t => string.Equals(t.Name, window.TeacherName, StringComparison.OrdinalIgnoreCase));
                if (teacher is null)
                {
                    _logger.LogWarning("Teacher '{TeacherName}' not found for available window", window.TeacherName);
                    continue;
                }
                entityId = teacher.Id;
            }
            else
            {
                // Format mới: EntityId trực tiếp (seed position 1-indexed)
                entityId = ResolveTeacherId(window.EntityId);
                if (entityId < 0)
                {
                    _logger.LogWarning("EntityId {EId} not found for available window", window.EntityId);
                    continue;
                }
            }

            entities.Add(new AvailableWindow
            {
                EntityType = (AvailableWindowEntityType)window.EntityType,
                EntityId = entityId,
                DayOfWeek = (DayOfWeek)window.DayOfWeek,
                StartTime = TimeSpan.Parse(window.StartTime, CultureInfo.InvariantCulture),
                EndTime = TimeSpan.Parse(window.EndTime, CultureInfo.InvariantCulture),
                IsLocked = window.IsLocked
            });
        }

        if (entities.Count == 0)
        {
            _logger.LogInformation("No available windows found in seed data — skipping");
            return;
        }

        _db.AvailableWindows.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} available windows", entities.Count);
    }

    private static TimeOnly ParseTime(string value)
    {
        if (TimeOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            return time;
        }

        throw new FormatException($"Invalid time format: '{value}'. Expected HH:mm.");
    }
}
