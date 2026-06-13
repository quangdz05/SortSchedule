using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;
using SortSchedule.Domain.Extensions;

namespace SortSchedule.Application.Services;

public sealed class ConflictReporter : IConflictReporter
{
    private int _idCounter = 1;
    private List<ScheduleConflict> _conflicts = new();

    public List<ScheduleConflict> Analyze(Schedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        _conflicts = new List<ScheduleConflict>();
        _idCounter = 1;

        var slotById = schedule.TimeSlots.ToDictionary(static ts => ts.Id);
        var sortedSlots = schedule.TimeSlots
            .Where(static ts => !ScheduleExtensions.IsLunchBreak(ts))
            .OrderBy(static ts => ts.DayOfWeek).ThenBy(static ts => ts.StartTime)
            .ToList();
            
        var lessonsWithSlot = schedule.Lessons.Where(static l => l.TimeSlotId.HasValue).ToArray();

        var occupiedByLesson = lessonsWithSlot.ToDictionary(
            static l => l.Id,
            l => ScheduleExtensions.GetOccupiedSlotIds(l, slotById, sortedSlots));

        var windowsByTeacher = schedule.AvailableWindows
            .Where(static w => w.EntityType == AvailableWindowEntityType.Teacher)
            .GroupBy(static w => w.EntityId)
            .ToDictionary(static g => g.Key, static g => g.ToList());

        CheckGuestNoSlot(schedule, lessonsWithSlot);
        CheckRequiredNotPlaced(schedule);
        CheckRoomNotAssigned(schedule, lessonsWithSlot, slotById);
        CheckLunchBreakAndBoundary(schedule, lessonsWithSlot, slotById, sortedSlots);
        CheckElectiveConflict(schedule, slotById, occupiedByLesson);
        CheckRequiredSingleSectionOverlap(schedule, slotById, occupiedByLesson);
        CheckTimezoneViolation(schedule, lessonsWithSlot, slotById);
        CheckAutoPlaceFailed(schedule, slotById, windowsByTeacher);

        CheckTeacherDoubleBooking(schedule, lessonsWithSlot, slotById, occupiedByLesson);
        CheckStudentDoubleBooking(schedule, lessonsWithSlot, slotById, occupiedByLesson);
        CheckRoomDoubleBooking(schedule, lessonsWithSlot, slotById, occupiedByLesson);
        CheckTeacherAvailability(schedule, lessonsWithSlot, slotById, windowsByTeacher);
        CheckTeacherMaxSlots(schedule, lessonsWithSlot);
        CheckRoomCapacityAndType(schedule, lessonsWithSlot, slotById);

        CheckStudentGroupOverload(schedule, lessonsWithSlot, slotById);
        CheckLateSlotPenalty(schedule, lessonsWithSlot, slotById);
        CheckSaturdayPenalty(schedule, lessonsWithSlot, slotById);
        CheckTeacherConstraintPreference(schedule, lessonsWithSlot, slotById);
        CheckTeacherIdleGap(schedule, lessonsWithSlot, slotById);
        CheckStudentIdleGap(schedule, lessonsWithSlot, slotById);
        CheckMultiSessionGap(schedule, lessonsWithSlot, slotById);

        return _conflicts;
    }

    private void AddConflict(int scheduleId, ConflictType type, ConflictLevel level, string description, List<int> entityIds)
    {
        _conflicts.Add(new ScheduleConflict
        {
            Id = _idCounter++,
            ScheduleId = scheduleId,
            ConflictType = type,
            Level = level,
            Description = description,
            AffectedEntityIds = entityIds
        });
    }

    private string GetCourseName(Schedule schedule, Lesson lesson)
    {
        var sec = schedule.GetCourseSection(lesson);
        var crs = sec is null ? null : schedule.Courses.FirstOrDefault(c => c.Id == sec.CourseId);
        return crs?.Name ?? $"Section#{lesson.CourseSectionId}";
    }

    private string GetLessonDetailName(Schedule schedule, Lesson lesson)
    {
        var courseName = GetCourseName(schedule, lesson);
        var groups = schedule.GetStudentGroups(lesson).Select(g => g.Name).ToList();
        var groupStr = groups.Count > 0 ? string.Join(", ", groups) : "Không có nhóm";
        return $"{courseName} (Nhóm: {groupStr})";
    }

    private string GetMajorName(Schedule schedule, int majorId)
    {
        var group = schedule.StudentGroups.FirstOrDefault(g => g.MajorId == majorId);
        if (group != null)
        {
            var idx = group.Name.IndexOf(" (Năm");
            return idx > 0 ? group.Name.Substring(0, idx) : group.Name;
        }
        return $"Major#{majorId}";
    }

    // --- EXISTING CONSTRAINTS ---
    private void CheckGuestNoSlot(Schedule schedule, Lesson[] lessonsWithSlot)
    {
        var referencedGuestIds = schedule.Lessons
            .SelectMany(l => schedule.GetAllTeachers(l))
            .Where(static t => t.TeacherType == TeacherType.Guest)
            .Select(static t => t.Id)
            .ToHashSet();

        var assignedTeacherIds = lessonsWithSlot
            .SelectMany(l => schedule.GetAllTeachers(l).Select(static t => t.Id))
            .ToHashSet();

        foreach (var teacher in schedule.Teachers.Where(t => referencedGuestIds.Contains(t.Id) && !assignedTeacherIds.Contains(t.Id)))
        {
            var teacherLessons = schedule.Lessons.Where(l => schedule.GetAllTeachers(l).Any(tt => tt.Id == teacher.Id)).Select(l => l.Id).ToList();
            AddConflict(schedule.Id, ConflictType.GuestNoSlot, ConflictLevel.Hard,
                $"Thiếu giờ giảng dạy: Giảng viên thỉnh giảng '{teacher.Name}' chưa được xếp lịch buổi nào.",
                teacherLessons);
        }
    }

    private void CheckRequiredNotPlaced(Schedule schedule)
    {
        foreach (var section in schedule.CourseSections)
        {
            var course = schedule.Courses.FirstOrDefault(c => c.Id == section.CourseId);
            if (course is null || course.CourseType != CourseType.Required) continue;

            var placed = schedule.Lessons.Count(l => l.CourseSectionId == section.Id && l.TimeSlotId.HasValue);
            if (placed < course.SessionsPerWeek)
            {
                var secLessons = schedule.Lessons.Where(l => l.CourseSectionId == section.Id).Select(l => l.Id).ToList();
                AddConflict(schedule.Id, ConflictType.RequiredNotPlaced, ConflictLevel.Hard,
                    $"Môn bắt buộc '{course.Name}' chỉ xếp được {placed}/{course.SessionsPerWeek} buổi.",
                    secLessons);
            }
        }
    }

    private void CheckRoomNotAssigned(Schedule schedule, Lesson[] lessonsWithSlot, Dictionary<int, TimeSlot> slotById)
    {
        foreach (var lesson in lessonsWithSlot.Where(static l => !l.RoomId.HasValue))
        {
            var crs = schedule.GetCourse(lesson);
            if (crs?.DeliveryMode == DeliveryMode.Online) continue;

            var cName = GetCourseName(schedule, lesson);
            var slotLabel = slotById.TryGetValue(lesson.TimeSlotId!.Value, out var slot) 
                ? $"{slot.DayOfWeek} {slot.StartTime:hh\\:mm}" : $"slot#{lesson.TimeSlotId}";
            AddConflict(schedule.Id, ConflictType.RoomNotAssigned, ConflictLevel.Hard,
                $"Chưa gán phòng: Môn '{cName}' tại {slotLabel} chưa có phòng học.",
                [lesson.Id]);
        }
    }

    private void CheckLunchBreakAndBoundary(Schedule schedule, Lesson[] lessonsWithSlot, Dictionary<int, TimeSlot> slotById, List<TimeSlot> sortedSlots)
    {
        foreach (var lesson in lessonsWithSlot)
        {
            if (!slotById.TryGetValue(lesson.TimeSlotId!.Value, out var slot)) continue;
            
            bool isViolation = false;
            string reason = "";

            if (ScheduleExtensions.IsLunchBreak(slot))
            {
                isViolation = true;
                reason = "khung giờ nghỉ trưa";
            }
            else if (!ScheduleExtensions.CanFitDuration(slot, lesson.SessionDuration, sortedSlots))
            {
                isViolation = true;
                reason = "tràn ra ngoài giờ học";
            }

            if (isViolation)
            {
                var cName = GetCourseName(schedule, lesson);
                AddConflict(schedule.Id, ConflictType.LunchBreakViolation, ConflictLevel.Hard,
                    $"Vi phạm thời gian: Môn '{cName}' (dur={lesson.SessionDuration}) bị xếp vào {slot.DayOfWeek} {slot.StartTime:hh\\:mm} ({reason}).",
                    [lesson.Id]);
            }
        }
    }

    private void CheckElectiveConflict(Schedule schedule, Dictionary<int, TimeSlot> slotById, Dictionary<int, IReadOnlyList<int>> occupiedByLesson)
    {
        var electiveSections = schedule.CourseSections
            .Where(cs => schedule.Courses.FirstOrDefault(c => c.Id == cs.CourseId)?.CourseType == CourseType.Elective)
            .ToList();

        for (var i = 0; i < electiveSections.Count; i++)
        {
            for (var j = i + 1; j < electiveSections.Count; j++)
            {
                var secA = electiveSections[i];
                var secB = electiveSections[j];
                var groupsA = secA.StudentGroups.Select(static g => (g.MajorId, g.Year)).ToHashSet();
                var groupsB = secB.StudentGroups.Select(static g => (g.MajorId, g.Year)).ToHashSet();
                if (!groupsA.Overlaps(groupsB)) continue;

                var lessonsA = schedule.Lessons.Where(l => l.CourseSectionId == secA.Id && l.TimeSlotId.HasValue).ToList();
                var lessonsB = schedule.Lessons.Where(l => l.CourseSectionId == secB.Id && l.TimeSlotId.HasValue).ToList();

                foreach (var lA in lessonsA)
                {
                    var occA = occupiedByLesson.GetValueOrDefault(lA.Id, []);
                    foreach (var lB in lessonsB)
                    {
                        var occB = occupiedByLesson.GetValueOrDefault(lB.Id, []);
                        if (occA.Intersect(occB).Any())
                        {
                            var crsA = schedule.Courses.FirstOrDefault(c => c.Id == secA.CourseId);
                            var crsB = schedule.Courses.FirstOrDefault(c => c.Id == secB.CourseId);
                            var commonGroups = groupsA.Intersect(groupsB).Select(x => $"{GetMajorName(schedule, x.MajorId)} (Năm {x.Year})").ToList();
                            var slotLabel = slotById.TryGetValue(lA.TimeSlotId!.Value, out var s) ? $"{s.DayOfWeek} {s.StartTime:hh\\:mm}" : "";
                            
                            AddConflict(schedule.Id, ConflictType.ElectiveConflict, ConflictLevel.Warning,
                                $"Lưu ý môn Tự chọn: '{crsA?.Name}' và '{crsB?.Name}' đang xếp đè lên nhau tại {slotLabel} cho chuyên ngành {string.Join(", ", commonGroups)}.",
                                [lA.Id, lB.Id]);
                        }
                    }
                }
            }
        }
    }

    private void CheckRequiredSingleSectionOverlap(Schedule schedule, Dictionary<int, TimeSlot> slotById, Dictionary<int, IReadOnlyList<int>> occupiedByLesson)
    {
        var requiredSingleSections = schedule.Courses
            .Where(static c => c.CourseType == CourseType.Required)
            .Select(c => (Course: c, Sections: schedule.CourseSections.Where(cs => cs.CourseId == c.Id).ToList()))
            .Where(static x => x.Sections.Count == 1)
            .ToList();

        var singleSectionLessons = requiredSingleSections
            .SelectMany(x => schedule.Lessons.Where(l => l.CourseSectionId == x.Sections[0].Id && l.TimeSlotId.HasValue))
            .ToList();

        var overlapping = new HashSet<int>();
        for (int i = 0; i < singleSectionLessons.Count; i++)
        {
            var occA = occupiedByLesson[singleSectionLessons[i].Id];
            for (int j = i + 1; j < singleSectionLessons.Count; j++)
            {
                var occB = occupiedByLesson[singleSectionLessons[j].Id];
                if (occA.Intersect(occB).Any())
                {
                    overlapping.Add(singleSectionLessons[i].Id);
                    overlapping.Add(singleSectionLessons[j].Id);
                }
            }
        }

        foreach (var lId in overlapping)
        {
            var l = schedule.Lessons.First(x => x.Id == lId);
            var slotLabel = slotById.TryGetValue(l.TimeSlotId!.Value, out var s) ? $"{s.DayOfWeek} {s.StartTime:hh\\:mm}" : "";
            AddConflict(schedule.Id, ConflictType.RequiredSingleSectionOverlap, ConflictLevel.Warning,
                $"Trùng lịch môn bắt buộc duy nhất: '{GetCourseName(schedule, l)}' tại {slotLabel}.",
                [lId]);
        }
    }

    private void CheckTimezoneViolation(Schedule schedule, Lesson[] lessonsWithSlot, Dictionary<int, TimeSlot> slotById)
    {
        var jstTeachers = schedule.Teachers.Where(static t => t.Timezone is "Asia/Tokyo" or "JST").Select(static t => t.Id).ToHashSet();
        if (jstTeachers.Count == 0) return;

        var jstStart = new TimeOnly(7, 0);  // 8:00 JST = 7:00 VN
        var jstEnd = new TimeOnly(17, 0);   // 18:00 JST = 17:00 VN

        foreach (var lesson in lessonsWithSlot)
        {
            if (!slotById.TryGetValue(lesson.TimeSlotId!.Value, out var slot)) continue;
            var jstTeachersInLesson = schedule.GetAllTeachers(lesson).Where(t => jstTeachers.Contains(t.Id)).ToList();
            foreach (var teacher in jstTeachersInLesson)
            {
                if (slot.StartTime < jstStart || slot.EndTime > jstEnd)
                {
                    AddConflict(schedule.Id, ConflictType.TimezoneViolation, ConflictLevel.Hard,
                        $"Vi phạm múi giờ: Giảng viên JST '{teacher.Name}' bị xếp vào VN {slot.StartTime}–{slot.EndTime} (ngoài giờ hành chính 07:00–17:00 VN).",
                        [lesson.Id]);
                }
            }
        }
    }

    private void CheckAutoPlaceFailed(Schedule schedule, Dictionary<int, TimeSlot> slotById, Dictionary<int, List<AvailableWindow>> windowsByTeacher)
    {
        foreach (var lesson in schedule.Lessons.Where(static l => l.IsAutoPlaceFailed))
        {
            var cName = GetCourseName(schedule, lesson);
            var reasonDetail = GetDiagnosticReason(schedule, lesson, slotById, windowsByTeacher);
            AddConflict(schedule.Id, ConflictType.AutoPlaceFailed, ConflictLevel.Hard,
                $"Không thể tự động xếp lịch: Môn '{cName}' (Kéo dài {lesson.SessionDuration} tiết). Lý do: {reasonDetail}.",
                [lesson.Id]);
        }
    }

    // --- NEW HARD CONSTRAINTS ---
    private void CheckTeacherDoubleBooking(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById, Dictionary<int, IReadOnlyList<int>> occupiedByLesson)
    {
        var teacherSlotMap = new Dictionary<int, Dictionary<int, List<Lesson>>>();
        foreach (var l in lessons)
        {
            var occupied = occupiedByLesson[l.Id];
            var teachers = schedule.GetAllTeachers(l);
            foreach (var t in teachers)
            {
                if (!teacherSlotMap.ContainsKey(t.Id)) teacherSlotMap[t.Id] = new();
                foreach (var slotId in occupied)
                {
                    if (!teacherSlotMap[t.Id].ContainsKey(slotId)) teacherSlotMap[t.Id][slotId] = new();
                    teacherSlotMap[t.Id][slotId].Add(l);
                }
            }
        }

        var reported = new HashSet<string>();
        foreach (var tKv in teacherSlotMap)
        {
            var teacher = schedule.Teachers.FirstOrDefault(t => t.Id == tKv.Key);
            foreach (var sKv in tKv.Value)
            {
                if (sKv.Value.Count > 1)
                {
                    var ids = string.Join("-", sKv.Value.Select(l => l.Id).OrderBy(id => id));
                    var key = $"{tKv.Key}-{ids}";
                    if (reported.Add(key))
                    {
                        var slot = slotById[sKv.Key];
                        var lessonNames = sKv.Value.Select(l => $"'{GetLessonDetailName(schedule, l)}'").Distinct();
                        AddConflict(schedule.Id, ConflictType.TeacherDoubleBooking, ConflictLevel.Hard,
                            $"Giảng viên '{teacher?.Name}' bị trùng lịch: dạy cùng lúc {string.Join(" và ", lessonNames)} vào {slot.DayOfWeek} {slot.StartTime:hh\\:mm}.",
                            sKv.Value.Select(l => l.Id).ToList());
                    }
                }
            }
        }
    }

    private void CheckStudentDoubleBooking(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById, Dictionary<int, IReadOnlyList<int>> occupiedByLesson)
    {
        var groupSlotMap = new Dictionary<int, Dictionary<int, List<Lesson>>>();
        foreach (var l in lessons)
        {
            var occupied = occupiedByLesson[l.Id];
            var groups = schedule.GetStudentGroups(l);
            foreach (var g in groups)
            {
                if (!groupSlotMap.ContainsKey(g.Id)) groupSlotMap[g.Id] = new();
                foreach (var slotId in occupied)
                {
                    if (!groupSlotMap[g.Id].ContainsKey(slotId)) groupSlotMap[g.Id][slotId] = new();
                    groupSlotMap[g.Id][slotId].Add(l);
                }
            }
        }

        var reported = new HashSet<string>();
        foreach (var gKv in groupSlotMap)
        {
            var group = schedule.StudentGroups.FirstOrDefault(g => g.Id == gKv.Key);
            foreach (var sKv in gKv.Value)
            {
                if (sKv.Value.Count > 1)
                {
                    var ids = string.Join("-", sKv.Value.Select(l => l.Id).OrderBy(id => id));
                    var key = $"{gKv.Key}-{ids}";
                    if (reported.Add(key))
                    {
                        var slot = slotById[sKv.Key];
                        var lessonNames = sKv.Value.Select(l => $"'{GetLessonDetailName(schedule, l)}'").Distinct();
                        AddConflict(schedule.Id, ConflictType.StudentDoubleBooking, ConflictLevel.Hard,
                            $"Sinh viên bị trùng lịch: Nhóm '{group?.Name}' phải học cùng lúc {string.Join(" và ", lessonNames)} vào {slot.DayOfWeek} {slot.StartTime:hh\\:mm}.",
                            sKv.Value.Select(l => l.Id).ToList());
                    }
                }
            }
        }
    }

    private void CheckRoomDoubleBooking(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById, Dictionary<int, IReadOnlyList<int>> occupiedByLesson)
    {
        var roomSlotMap = new Dictionary<int, Dictionary<int, List<Lesson>>>();
        foreach (var l in lessons.Where(l => l.RoomId.HasValue && l.DeliveryMode != DeliveryMode.Online))
        {
            var occupied = occupiedByLesson[l.Id];
            var roomId = l.RoomId!.Value;
            if (!roomSlotMap.ContainsKey(roomId)) roomSlotMap[roomId] = new();
            foreach (var slotId in occupied)
            {
                if (!roomSlotMap[roomId].ContainsKey(slotId)) roomSlotMap[roomId][slotId] = new();
                roomSlotMap[roomId][slotId].Add(l);
            }
        }

        var reported = new HashSet<string>();
        foreach (var rKv in roomSlotMap)
        {
            var room = schedule.Rooms.FirstOrDefault(r => r.Id == rKv.Key);
            foreach (var sKv in rKv.Value)
            {
                if (sKv.Value.Count > 1)
                {
                    var ids = string.Join("-", sKv.Value.Select(l => l.Id).OrderBy(id => id));
                    var key = $"{rKv.Key}-{ids}";
                    if (reported.Add(key))
                    {
                        var slot = slotById[sKv.Key];
                        var lessonNames = sKv.Value.Select(l => $"'{GetLessonDetailName(schedule, l)}'").Distinct();
                        AddConflict(schedule.Id, ConflictType.RoomDoubleBooking, ConflictLevel.Hard,
                            $"Trùng phòng học: Phòng '{room?.Name}' có {sKv.Value.Count} lớp ({string.Join(", ", lessonNames)}) vào {slot.DayOfWeek} {slot.StartTime:hh\\:mm}.",
                            sKv.Value.Select(l => l.Id).ToList());
                    }
                }
            }
        }
    }

    private void CheckTeacherAvailability(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById, Dictionary<int, List<AvailableWindow>> windowsByTeacher)
    {
        foreach (var lesson in lessons)
        {
            if (!slotById.TryGetValue(lesson.TimeSlotId!.Value, out var slot)) continue;
            foreach (var teacher in schedule.GetAllTeachers(lesson))
            {
                if (!windowsByTeacher.TryGetValue(teacher.Id, out var windows)) windows = new();
                var inWindow = windows.Any(w => w.DayOfWeek == slot.DayOfWeek && w.StartTime <= slot.StartTime.ToTimeSpan() && w.EndTime >= slot.EndTime.ToTimeSpan());
                if (!inWindow)
                {
                    AddConflict(schedule.Id, ConflictType.TeacherAvailabilityViolation, ConflictLevel.Hard,
                        $"Vi phạm lịch rảnh: Giảng viên '{teacher.Name}' dạy môn '{GetCourseName(schedule, lesson)}' vào {slot.DayOfWeek} {slot.StartTime:hh\\:mm} (Ngoài khung giờ rảnh).",
                        [lesson.Id]);
                }
            }
        }
    }

    private void CheckTeacherMaxSlots(Schedule schedule, Lesson[] lessons)
    {
        var slotsByTeacher = new Dictionary<int, int>();
        foreach (var l in lessons)
        {
            foreach (var t in schedule.GetAllTeachers(l))
            {
                if (!slotsByTeacher.ContainsKey(t.Id)) slotsByTeacher[t.Id] = 0;
                slotsByTeacher[t.Id] += l.SessionDuration;
            }
        }
        foreach (var t in schedule.Teachers)
        {
            if (slotsByTeacher.TryGetValue(t.Id, out var used) && used > t.MaxSlotsPerWeek)
            {
                var diff = used - t.MaxSlotsPerWeek;
                var teacherLessons = lessons.Where(l => schedule.GetAllTeachers(l).Any(tt => tt.Id == t.Id)).Select(l => l.Id).ToList();
                AddConflict(schedule.Id, ConflictType.TeacherMaxSlotsViolation, ConflictLevel.Hard,
                    $"Quá tải giảng viên: '{t.Name}' phải dạy {used} tiết/tuần (Vượt mức tối đa {t.MaxSlotsPerWeek} tiết).",
                    teacherLessons);
            }
        }
    }

    private void CheckRoomCapacityAndType(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById)
    {
        var roomById = schedule.Rooms.ToDictionary(static r => r.Id);
        foreach (var l in lessons.Where(l => l.RoomId.HasValue))
        {
            var crs = schedule.GetCourse(l);
            if (crs?.DeliveryMode == DeliveryMode.Online) continue;

            if (!roomById.TryGetValue(l.RoomId!.Value, out var room)) continue;
            var cs = schedule.GetCourseSection(l);
            var reqType = crs?.RequiredRoomType ?? RoomType.Theory;
            var cName = GetCourseName(schedule, l);
            
            var totalStudents = cs?.StudentGroups?.Sum(g => g.Size) ?? 0;
            if (room.Capacity < totalStudents)
            {
                AddConflict(schedule.Id, ConflictType.RoomCapacityViolation, ConflictLevel.Hard,
                    $"Quá tải phòng học: Môn '{cName}' có {totalStudents} SV nhưng phòng '{room.Name}' chỉ chứa được {room.Capacity} chỗ.",
                    [l.Id]);
            }
            
            if (room.RoomType != reqType)
            {
                var reqStr = reqType == RoomType.Theory ? "Lý thuyết" : "Thực hành";
                var rStr = room.RoomType == RoomType.Theory ? "Lý thuyết" : "Thực hành";
                AddConflict(schedule.Id, ConflictType.RoomTypeViolation, ConflictLevel.Hard,
                    $"Sai loại phòng: Môn '{cName}' yêu cầu phòng {reqStr} nhưng được xếp vào phòng {rStr} '{room.Name}'.",
                    [l.Id]);
            }
        }
    }

    // --- NEW SOFT CONSTRAINTS ---
    private void CheckStudentGroupOverload(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById)
    {
        var groupDayCounts = lessons
            .SelectMany(l => schedule.GetStudentGroups(l)
                .Select(g => (GroupId: g.Id, Day: slotById.GetValueOrDefault(l.TimeSlotId!.Value)?.DayOfWeek, LessonId: l.Id)))
            .Where(static x => x.Day.HasValue)
            .GroupBy(x => new { x.GroupId, Day = x.Day!.Value });

        foreach (var g in groupDayCounts)
        {
            var count = g.Count();
            if (count > 4)
            {
                var groupName = schedule.StudentGroups.FirstOrDefault(sg => sg.Id == g.Key.GroupId)?.Name ?? $"Group#{g.Key.GroupId}";
                AddConflict(schedule.Id, ConflictType.StudentGroupOverload, ConflictLevel.Warning,
                    $"Sinh viên quá tải: Nhóm '{groupName}' học {count} buổi trong ngày {g.Key.Day} (khuyến nghị tối đa 4 buổi/ngày).",
                    g.Select(x => x.LessonId).ToList());
            }
        }
    }

    private void CheckLateSlotPenalty(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById)
    {
        var lateCutoff = new TimeOnly(16, 0);
        foreach (var l in lessons)
        {
            if (slotById.TryGetValue(l.TimeSlotId!.Value, out var slot) && slot.StartTime >= lateCutoff)
            {
                AddConflict(schedule.Id, ConflictType.LateSlotPenalty, ConflictLevel.Soft,
                    $"Học ca chiều muộn: Môn '{GetCourseName(schedule, l)}' xếp khung giờ trễ ({slot.StartTime:hh\\:mm}). Khuyến nghị xếp sớm hơn.",
                    [l.Id]);
            }
        }
    }

    private void CheckSaturdayPenalty(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById)
    {
        foreach (var l in lessons)
        {
            if (slotById.TryGetValue(l.TimeSlotId!.Value, out var slot) && slot.DayOfWeek == DayOfWeek.Saturday)
            {
                AddConflict(schedule.Id, ConflictType.SaturdayPenalty, ConflictLevel.Soft,
                    $"Học cuối tuần: Môn '{GetCourseName(schedule, l)}' xếp vào Thứ 7. Ưu tiên xếp trong tuần nếu có thể.",
                    [l.Id]);
            }
        }
    }

    private void CheckTeacherConstraintPreference(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById)
    {
        var constraintsByTeacher = schedule.LecturerConstraints
            .GroupBy(static c => c.TeacherId)
            .ToDictionary(static g => g.Key, static g => g.ToDictionary(static c => c.TimeSlotId));

        foreach (var lesson in lessons)
        {
            foreach (var teacher in schedule.GetAllTeachers(lesson))
            {
                if (!constraintsByTeacher.TryGetValue(teacher.Id, out var constraints)) continue;
                if (!constraints.TryGetValue(lesson.TimeSlotId!.Value, out var c)) continue;
                if (!c.IsPreferred)
                {
                    AddConflict(schedule.Id, ConflictType.TeacherConstraintViolation, ConflictLevel.Soft,
                        $"Giờ không ưu tiên: Giảng viên '{teacher.Name}' không muốn dạy môn '{GetCourseName(schedule, lesson)}' vào giờ này.",
                        [lesson.Id]);
                }
            }
        }
    }

    private void CheckTeacherIdleGap(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById)
    {
        var byTeacherDay = lessons
            .SelectMany(l => schedule.GetAllTeachers(l)
                .Select(t =>
                {
                    if (!slotById.TryGetValue(l.TimeSlotId!.Value, out var slot)) return default;
                    return (TeacherId: t.Id, Day: slot.DayOfWeek, Lesson: l, Slot: slot);
                }))
            .Where(static x => x.Lesson != null)
            .GroupBy(static x => (x.TeacherId, x.Day));

        foreach (var group in byTeacherDay)
        {
            var items = group.OrderBy(static x => x.Slot.StartTime).ToList();
            var gapLessons = new List<int>();
            
            for (var i = 0; i < items.Count - 1; i++)
            {
                var currentStartSlotId = items[i].Slot.Id;
                var currentDuration = items[i].Lesson.SessionDuration;
                var currentEndSlot = schedule.TimeSlots.FirstOrDefault(ts => ts.Id == currentStartSlotId + currentDuration - 1) ?? items[i].Slot;

                if (currentEndSlot.EndTime < items[i + 1].Slot.StartTime)
                {
                    gapLessons.Add(items[i].Lesson.Id);
                    gapLessons.Add(items[i + 1].Lesson.Id);
                }
            }

            if (gapLessons.Count > 0)
            {
                var teacher = schedule.Teachers.FirstOrDefault(t => t.Id == group.Key.TeacherId);
                AddConflict(schedule.Id, ConflictType.TeacherSessionCompactness, ConflictLevel.Soft,
                    $"Lịch dạy phân mảnh: Giảng viên '{teacher?.Name}' có thời gian trống giữa các ca dạy vào {group.Key.Day}.",
                    gapLessons.Distinct().ToList());
            }
        }
    }

    private void CheckStudentIdleGap(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById)
    {
        var byGroupDay = lessons
            .SelectMany(l => schedule.GetStudentGroups(l)
                .Select(g => (GroupId: g.Id, Lesson: l, Slot: slotById.GetValueOrDefault(l.TimeSlotId!.Value))))
            .Where(static x => x.Slot is not null)
            .GroupBy(static x => (x.GroupId, x.Slot!.DayOfWeek));

        foreach (var group in byGroupDay)
        {
            var items = group.OrderBy(static x => x.Slot!.StartTime).ToList();
            for (var i = 0; i < items.Count - 1; i++)
            {
                if (items[i].Slot!.EndTime < items[i + 1].Slot!.StartTime)
                {
                    var sGroup = schedule.StudentGroups.FirstOrDefault(g => g.Id == group.Key.GroupId);
                    var name1 = GetCourseName(schedule, items[i].Lesson);
                    var name2 = GetCourseName(schedule, items[i + 1].Lesson);
                    var time1 = $"{items[i].Slot!.StartTime:hh\\:mm}-{items[i].Slot!.EndTime:hh\\:mm}";
                    var time2 = $"{items[i + 1].Slot!.StartTime:hh\\:mm}-{items[i + 1].Slot!.EndTime:hh\\:mm}";
                    AddConflict(schedule.Id, ConflictType.StudentIdleGap, ConflictLevel.Soft,
                        $"Trống tiết quá lâu: Nhóm '{sGroup?.Name}' học môn '{name1}' ({time1}) và môn '{name2}' ({time2}) vào {group.Key.DayOfWeek}, cách nhau quá xa.",
                        [items[i].Lesson.Id, items[i + 1].Lesson.Id]);
                }
            }
        }
    }

    private void CheckMultiSessionGap(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById)
    {
        var bySection = lessons
            .Where(static l => l.CourseSectionId != 0)
            .GroupBy(static l => l.CourseSectionId);

        foreach (var group in bySection)
        {
            var items = group
                .Select(l => (Lesson: l, Day: (int?)(slotById.GetValueOrDefault(l.TimeSlotId!.Value)?.DayOfWeek)))
                .Where(static x => x.Day.HasValue)
                .OrderBy(static x => x.Day!.Value)
                .ToList();

            for (var i = 0; i < items.Count - 1; i++)
            {
                var gap = items[i + 1].Day!.Value - items[i].Day!.Value;
                if (gap < 2 && gap > 0)
                {
                    var day1 = (DayOfWeek)items[i].Day!.Value;
                    var day2 = (DayOfWeek)items[i + 1].Day!.Value;
                    AddConflict(schedule.Id, ConflictType.MultiSessionGap, ConflictLevel.Soft,
                        $"Khoảng cách quá sát: Môn '{GetCourseName(schedule, items[i].Lesson)}' có 2 buổi dạy vào {day1} và {day2} (Nên cách nhau ít nhất 1 ngày trống).",
                        [items[i].Lesson.Id, items[i + 1].Lesson.Id]);
                }
            }
        }
    }

    private string GetDiagnosticReason(Schedule schedule, Lesson lesson, Dictionary<int, TimeSlot> slotById, Dictionary<int, List<AvailableWindow>> windowsByTeacher)
    {
        var reqDuration = lesson.SessionDuration;
        var teachers = schedule.GetAllTeachers(lesson).ToList();
        var groups = schedule.GetStudentGroups(lesson).ToList();
        
        if (teachers.Count == 0) return "Lớp không có giảng viên.";

        var teachersWithWindows = teachers
            .Select(t => (Teacher: t, Windows: windowsByTeacher.TryGetValue(t.Id, out var windows) ? windows : new()))
            .ToList();

        if (teachersWithWindows.Any(tw => tw.Windows.Count == 0))
        {
            var noWinTeachers = teachersWithWindows.Where(tw => tw.Windows.Count == 0).Select(tw => tw.Teacher.Name).ToList();
            return $"Giảng viên {string.Join(", ", noWinTeachers)} chưa đăng ký lịch rảnh.";
        }

        var validTeacherSlots = schedule.TimeSlots.Where(slot =>
            !ScheduleExtensions.IsLunchBreak(slot) &&
            teachersWithWindows.All(tw =>
                tw.Windows.Any(w =>
                    w.DayOfWeek == slot.DayOfWeek &&
                    w.StartTime <= slot.StartTime.ToTimeSpan() &&
                    w.EndTime >= slot.EndTime.ToTimeSpan()))
        ).OrderBy(ts => ts.DayOfWeek).ThenBy(ts => ts.StartTime).ToList();

        if (validTeacherSlots.Count == 0) return "Giảng viên chưa đăng ký lịch rảnh phù hợp với khung giờ của trường.";

        var validStartSlots = new List<TimeSlot>();
        foreach (var startSlot in validTeacherSlots)
        {
            var blockSlots = schedule.TimeSlots
                .Where(ts => ts.DayOfWeek == startSlot.DayOfWeek && ts.Id >= startSlot.Id)
                .OrderBy(ts => ts.Id)
                .Take(reqDuration)
                .ToList();
                
            if (blockSlots.Count == reqDuration && !blockSlots.Any(ScheduleExtensions.IsLunchBreak))
            {
                if (blockSlots.All(bs => validTeacherSlots.Contains(bs))) 
                {
                    validStartSlots.Add(startSlot);
                }
            }
        }

        if (validStartSlots.Count == 0) return $"Lịch rảnh của GV bị phân mảnh, không có khoảng nào đủ dài cho {reqDuration} tiết liên tiếp.";
        
        var placedLessons = schedule.Lessons.Where(l => l.Id != lesson.Id && l.TimeSlotId.HasValue).ToList();
        var availableStartSlotsForTeacher = new List<TimeSlot>();
        foreach (var startSlot in validStartSlots)
        {
            var blockSlotIds = schedule.TimeSlots.Where(ts => ts.DayOfWeek == startSlot.DayOfWeek && ts.Id >= startSlot.Id).OrderBy(ts => ts.Id).Take(reqDuration).Select(ts => ts.Id).ToHashSet();
            bool teacherBusy = false;
            foreach (var t in teachers)
            {
                var busySlotIds = placedLessons.Where(l => schedule.GetAllTeachers(l).Any(tt => tt.Id == t.Id))
                    .SelectMany(l => schedule.TimeSlots.Where(ts => ts.DayOfWeek == slotById[l.TimeSlotId!.Value].DayOfWeek && ts.Id >= l.TimeSlotId.Value).OrderBy(ts => ts.Id).Take(l.SessionDuration).Select(ts => ts.Id))
                    .ToHashSet();
                if (blockSlotIds.Overlaps(busySlotIds)) { teacherBusy = true; break; }
            }
            if (!teacherBusy) availableStartSlotsForTeacher.Add(startSlot);
        }

        if (availableStartSlotsForTeacher.Count == 0) return "Trong các khung giờ rảnh, Giảng viên đã kín lịch dạy môn khác.";

        var availableStartSlotsForGroup = new List<TimeSlot>();
        foreach (var startSlot in availableStartSlotsForTeacher)
        {
            var blockSlotIds = schedule.TimeSlots.Where(ts => ts.DayOfWeek == startSlot.DayOfWeek && ts.Id >= startSlot.Id).OrderBy(ts => ts.Id).Take(reqDuration).Select(ts => ts.Id).ToHashSet();
            bool groupBusy = false;
            foreach (var g in groups)
            {
                var busySlotIds = placedLessons.Where(l => schedule.GetStudentGroups(l).Any(gg => gg.Id == g.Id))
                    .SelectMany(l => schedule.TimeSlots.Where(ts => ts.DayOfWeek == slotById[l.TimeSlotId!.Value].DayOfWeek && ts.Id >= l.TimeSlotId.Value).OrderBy(ts => ts.Id).Take(l.SessionDuration).Select(ts => ts.Id))
                    .ToHashSet();
                if (blockSlotIds.Overlaps(busySlotIds)) { groupBusy = true; break; }
            }
            if (!groupBusy) availableStartSlotsForGroup.Add(startSlot);
        }

        if (availableStartSlotsForGroup.Count == 0) return "Sinh viên bị trùng lịch môn khác trong tất cả các khung giờ Giảng viên rảnh.";
        
        var crs = schedule.GetCourse(lesson);
        if (crs?.DeliveryMode == DeliveryMode.Online || lesson.DeliveryMode == DeliveryMode.Online)
        {
            return "Sinh viên và giảng viên không có khung giờ rảnh chung để học online (hoặc do xung đột với các ràng buộc khác).";
        }
        
        return "Không tìm được phòng trống (đạt sức chứa và loại phòng) trong các khung giờ GV và SV đều rảnh.";
    }
}
