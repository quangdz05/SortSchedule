# Kế Hoạch Cập Nhật Engine Xếp Lịch — SortSchedule v2.0 (Merged)

> [!NOTE]
> Kế hoạch này kết hợp từ 2 nguồn:
> - `implementation_plan (1).md` — Quyết định chi tiết cho Sprint 1 (rename Subject→Course, Lesson bỏ TeacherId/StudentGroupId, AvailableWindow polymorphic, EF Core migration)
> - Kế hoạch v2.0 trước đó — Roadmap 4 Sprint + phân tích 13 thiếu sót về constraints

---

## Quyết Định Đã Thống Nhất

Từ `implementation_plan (1).md`, các quyết định sau được **chốt**:

| # | Quyết định | Chi tiết |
|---|---|---|
| 1 | **Subject → Course** | Rename `Subject.cs` → `Course.cs`, thêm `DeliveryMode`, `SessionsPerWeek`, `CourseType` |
| 2 | **Lesson bỏ TeacherId/StudentGroupId** | Truy xuất gián tiếp qua `CourseSectionId` → `CourseSection.SectionTeachers` / `.StudentGroups` |
| 3 | **AvailableWindow polymorphic** | Dùng `EntityType` (Teacher/Room/StudentGroup) + `EntityId` thay vì chỉ `TeacherId` |
| 4 | **EF Core ngay Sprint 1** | Xóa `InMemoryScheduleScenarioRepository`, tạo EF Core repositories, thêm DbSets |
| 5 | **CurriculumEntry** | Entity mới liên kết Major ↔ Course ↔ Semester |
| 6 | **TeacherRole enum** | `Main`, `Assistant` (thay vì `Primary`, `Assistant` ở plan cũ) |

> [!IMPORTANT]
> **Lesson bỏ TeacherId/StudentGroupId** là thay đổi lớn nhất. Tất cả solver code (`FirstFitSolver`, `TabuSearchSolver`, `ScheduleScorer`) hiện đang dùng `lesson.TeacherId` và `lesson.StudentGroupId` trực tiếp. Sau Sprint 1, solver phải lookup qua `CourseSection` → cần refactor solver cùng lúc hoặc tạo helper method.

---

## Phân Tích Thiếu Sót Bổ Sung

### A. Constraints Thiếu Trong Tài Liệu Gốc

| # | Constraint | Mức độ | Đề xuất |
|---|---|---|---|
| A1 | **Lunch Break** — solver xếp liên tục qua trưa | 🔴 | **Hard -10000** (TZ Vietnam UTC+7), cấm lesson xuyên 11:50→13:00 |
| A2 | **Room Transition** — GV dạy 2 tiết liên tiếp ở khác tòa nhà | 🟡 | Thêm `Room.BuildingCode`, soft -40 |
| A3 | **SV idle gap** — giờ trống giữa chừng (tiết 1, trống 2-3, tiết 4) | 🟡 | Soft -20/gap |
| A4 | **Multi-session ≥3** — 3 buổi/tuần xếp T2,T3,T4 liên tiếp | 🟢 | Soft -30, phân bổ đều |
| A5 | **Pinned Lessons** — Admin ghim lesson cố định | 🟡 | `Lesson.IsPinned`, solver skip |
| A6 | **Preferred Room** — môn ưu tiên phòng cụ thể | 🟢 | `Course.PreferredRoomId`, soft -15 |
| A7 | **Co-teaching** — 2 GV cùng dạy 1 buổi | 🟡 | Clarify `SectionTeacher.SessionIndex = null` |
| A8 | **StudentGroup hierarchy** — nhóm thực hành con | 🟢 | `StudentGroup.ParentGroupId`, Phase 2 |
| A9 | **Required single-section no-overlap** — Môn BB chỉ có 1 lớp HP không trùng giờ | 🔴 | Hard -10000 |
| A10 | **Required partial overlap warning** — Môn BB 1 lớp HP trùng với 1/N lớp HP môn khác | 🟡 | Soft warning + ConflictReport |
| A11 | **Same teacher same day** — GV dạy nhiều lớp HP cùng môn → gom ngày | 🟡 | Soft -40 |
| A12 | **Saturday avoidance** — chỉ xếp T7 khi hết slot ngày thường | 🟡 | Soft -80/lesson on Saturday |

### B. Domain Model Gaps

| # | Thiếu | Mức độ |
|---|---|---|
| B1 | **`StudentGroup.MajorId`** — Elective constraint #9 cần biết "cùng ngành+năm" | 🔴 Critical |
| B2 | `Lesson.IsPinned` — pre-assignment workflow | 🟡 |
| B3 | `Room.BuildingCode` — room transition | 🟢 |

### C. Solver Edge Cases

| # | Vấn đề | Đề xuất |
|---|---|---|
| C1 | DSatur skip lesson → TabuSearch nhận lesson chưa có slot | Thêm `PlaceMove` type |
| C2 | `BuildConflictGraph` O(n²) | Index theo TeacherId/RoomId |
| C3 | Adaptive stopping quá sớm | Thêm `MinIterations = 300` |

### D. Feature Thiếu — Incremental Scoring API (Kéo-thả)

> [!IMPORTANT]
> User đã yêu cầu: *"Sau khi xếp lịch xong, người dùng edit tay bằng kéo-thả. Tính lại điểm + tìm điểm không hợp lý ngay."* → Cần `IIncrementalScorer` + endpoint `POST /api/schedule/evaluate-move`

---

## Sprint 1: Domain Model + EF Core ✅ HOÀN THÀNH

> **Build:** ✅ 0 errors | **Tests:** ✅ 17/17 passed | **Migration:** ✅ `Sprint1_DomainModel` applied

### 1.1 Domain/Enums — New ✅

| File | Nội dung | Trạng thái |
|---|---|---|
| `TeacherType.cs` | `Resident = 0, Guest = 1` | ✅ Done |
| `CourseType.cs` | `Required = 0, Elective = 1` | ✅ Done |
| `TeacherRole.cs` | `Main = 0, Assistant = 1` | ✅ Done |
| `ConflictLevel.cs` | `Hard = 0, Soft = 1, Warning = 2` | ✅ Done |
| `ConflictType.cs` | `GuestNoSlot, RequiredNotPlaced, ElectiveConflict, StudentGroupOverload, TimezoneViolation, RequiredSingleSectionOverlap, LunchBreakViolation` | ✅ Done |
| `AvailableWindowEntityType.cs` | `Teacher = 0, Room = 1, StudentGroup = 2` | ✅ Done |

### 1.2 Domain/Entities — New & Modified ✅

#### [RENAME] `Subject.cs` → `Course.cs` ✅ Done (parallel — Subject giữ lại cho solver cũ)
```csharp
public sealed class Course {
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public RoomType? RequiredRoomType { get; init; }
    public CourseType CourseType { get; init; } = CourseType.Required;    // NEW
    public int SessionsPerWeek { get; init; } = 1;                       // NEW
    public DeliveryMode DeliveryMode { get; init; } = DeliveryMode.Offline; // NEW (moved from Lesson)
}
```

#### [MODIFY] `Teacher.cs` ✅ Done
```diff
  public int Id { get; init; }
  public string Name { get; init; } = string.Empty;
  public string? SpecificRequirements { get; init; }
+ public TeacherType TeacherType { get; init; } = TeacherType.Resident;
+ public string? Timezone { get; init; }
+ public int MaxSlotsPerWeek { get; init; } = 20;
```

#### [MODIFY] `StudentGroup.cs` ✅ Done
```diff
  public int Id { get; init; }
  public string Name { get; init; } = string.Empty;
  public int Size { get; init; }
+ public int MajorId { get; init; }  // 🔴 Critical — cho Elective constraint
```

#### [MODIFY] `Lesson.cs` ✅ Done (⚠️ Legacy fields giữ lại để không break solver)
```diff
  public int Id { get; init; }
  // Legacy: TeacherId, StudentGroupId, SubjectId, RequiredRoomType, DeliveryMode giữ nguyên
+ public int CourseSectionId { get; init; }
+ public int SessionIndex { get; init; }
+ public bool IsPinned { get; init; }  // 🟡 Bổ sung — pre-assignment
  public int? RoomId { get; set; }
  public int? TimeSlotId { get; set; }
```

#### [NEW] `Faculty.cs` ✅ Done
#### [NEW] `Major.cs` ✅ Done
#### [NEW] `CurriculumEntry.cs` ✅ Done
#### [NEW] `CourseSection.cs` ✅ Done
#### [NEW] `SectionTeacher.cs` ✅ Done
#### [NEW] `AvailableWindow.cs` ✅ Done (polymorphic — EntityType + EntityId)
#### [NEW] `LecturerConstraint.cs` ✅ Done
#### [NEW] `ScheduleConflict.cs` ✅ Done

#### [MODIFY] `Schedule.cs` ✅ Done
```diff
+ public int Id { get; init; }  // Persisted entity now
+ public string Name { get; init; } = string.Empty;
  public List<Teacher> Teachers { get; init; } = [];
  public List<Room> Rooms { get; init; } = [];
  public List<StudentGroup> StudentGroups { get; init; } = [];
  public List<Subject> Subjects { get; init; } = [];  // Legacy giữ lại
+ public List<Course> Courses { get; init; } = [];
  public List<TimeSlot> TimeSlots { get; init; } = [];
  public List<Lesson> Lessons { get; init; } = [];
+ public List<CourseSection> CourseSections { get; init; } = [];
+ public List<AvailableWindow> AvailableWindows { get; init; } = [];
+ public List<LecturerConstraint> LecturerConstraints { get; init; } = [];
+ public List<ScheduleConflict> Conflicts { get; init; } = [];
  public HardSoftScore Score { get; set; } = HardSoftScore.Zero;
```

### 1.3 Infrastructure/Persistence ✅

#### [MODIFY] `AppDbContext.cs` ✅ Done
Đã thêm DbSets cho tất cả scheduling entities (Faculty, Major, Teacher, Room, Course, Subject, TimeSlot, StudentGroup, CurriculumEntry, CourseSection, SectionTeacher, AvailableWindow, LecturerConstraint, Schedule, Lesson, ScheduleConflict).

#### [NEW] `SchedulingConfigurations.cs` ✅ Done
- `ScheduleConfiguration`: ComplexProperty cho `HardSoftScore`, Ignore master data collections, FK Lessons+Conflicts
- `CourseSectionConfiguration`: M2M `CourseSection ↔ StudentGroup`, 1-N `SectionTeachers`
- `ScheduleConflictConfiguration`: JSON convert cho `List<int> AffectedEntityIds`

#### [NEW] Migration `Sprint1_DomainModel` ✅ Done
```bash
dotnet ef migrations add Sprint1_DomainModel  ✅
dotnet ef database update                      ✅
```

#### [DELETE] `Repositories/InMemoryScheduleScenarioRepository.cs` ✅ Done

#### [NEW] `Repositories/ScheduleRepository.cs` ✅ Done
EF Core repository thay thế InMemory, eager load CourseSection → Teachers, StudentGroups.

#### [MODIFY] `DI/DependencyInjection.cs` ✅ Done
```diff
- services.AddSingleton<IScheduleScenarioRepository, InMemoryScheduleScenarioRepository>();
+ services.AddScoped<IScheduleScenarioRepository, ScheduleRepository>();
```

### 1.4 Application Layer — DTOs & Mappings Update ✅ Done

#### [MODIFY] `ScheduleContracts.cs` + `ScheduleMappings.cs`
- Rename `SubjectDto` → `CourseDto`, thêm fields mới
- Thêm DTOs: `CourseSectionDto`, `SectionTeacherDto`, `AvailableWindowDto`, `LecturerConstraintDto`, `ScheduleConflictDto`, `FacultyDto`, `MajorDto`
- Update `LessonDto`: thêm `CourseSectionId`/`SessionIndex`/`IsPinned`
- Update tất cả mappings tương ứng

---

## Sprint 2: Solver Mới ✅ HOÀN THÀNH

### 2.1 [NEW] `GraphColoringSolver.cs` ✅ Done
- `BuildConflictGraph()` — adjacency list (indexed), 5 edge conditions
- `DSaturSolve()` — saturation ordering, priority: Guest > Required×Multi > Cross-dept > Resident > Elective
- `GetValidSlots()` — WHITELIST (Guest AvailableWindow) vs BLACKLIST (Resident LecturerConstraint)
- `ScoreSlot()` — heuristic scoring cho slot selection
- **Skip `IsPinned` lessons**, chỉ tính vào conflict graph
- **Optimize:** Index theo TeacherId/StudentGroupId, O(n×k) thay vì O(n²)

### 2.2 [DELETE] `FirstFitSolver.cs` ✅ Done

### 2.3 [MODIFY] `TabuSearchSolver.cs` ✅ Done
- Parameters: 2000 iter, 200 neighbors, 60:40 Change:Swap, tenure 15
- **Adaptive stopping:** stagnationCount ≥ 500, MinIterations = 300
- **PlaceMove (NEW):** move type thứ 3 cho unassigned lessons
- Exclude `IsPinned` lessons khỏi move generation
- Change move dùng `GetValidSlots()` thay vì random

### 2.4 [MODIFY] `ScheduleScorer.cs` — Rewrite ✅ Done

**Hard Constraints (14):**

| # | Constraint | Penalty | Ghi chú |
|---|---|---|---|
| 1 | No-split Teacher | -10000 | 1 GV không dạy 2 lớp cùng slot |
| 2 | No-split Room (trừ Online) | -10000 | 1 phòng không chứa 2 lớp cùng slot |
| 3 | No-split StudentGroup | -10000 | 1 nhóm SV không học 2 lớp cùng slot |
| 4 | AvailableWindow (Guest whitelist) | -10000 | GV mời chỉ dạy trong window đã đăng ký |
| 5 | Timezone (GV Nhật → JST 8h-18h) | -10000 | Convert VN (UTC+7) → JST |
| 6 | Room Capacity | -5000 | room.Capacity ≥ sum(group.Size) |
| 7 | RoomType match | -5000 | room.Type == course.RequiredRoomType |
| 8 | Multi-session no-same-day | -8000 | Lessons cùng section ≠ cùng ngày |
| 9 | Elective no-conflict (cùng Major+Year) | -5000 | 2 môn TC cùng ngành+năm ≠ cùng slot |
| 10 | Required fully placed | -10000 | Đủ sessions/tuần |
| 11 | MaxSlotsPerWeek GV | -5000 | Theo hợp đồng |
| 12 | **🆕 Lunch Break (UTC+7)** | -10000 | Cấm lesson xuyên 11:50→13:00 (TZ Việt Nam) |
| 13 | **🆕 Required single-section no-overlap** | -10000 | Môn BB chỉ có 1 lớp HP → KHÔNG trùng giờ với nhau |
| 14 | **🆕 Co-teaching availability** | -10000 | SessionIndex = null: tất cả GV phải available cùng slot |

**Soft Constraints (13):**

| # | Constraint | Weight | Ghi chú |
|---|---|---|---|
| 1 | Dàn trải đều SV (Gini) | -30 | Gini(lessons/ngày) × 100 |
| 2 | Max lesson/ngày SV (>4) | -40 | max(0, count-4) × 40 |
| 3 | Gom ngày GV mời | -50 | (distinctDays-1) × 50 |
| 4 | Slot ưa thích GV resident | -weight | LecturerConstraint.Weight |
| 5 | Multi-session gap ≥ 2 ngày | -50 | Mỗi buổi cách < 2 ngày |
| 6 | Timezone GV Online Nhật | -30 | Slot ngoài 8h-18h JST |
| 7 | GV mời ngoài AvailableWindow | -1000 | Near-hard |
| 8 | SV idle gap (giờ trống giữa chừng) | -20/gap | gap × 20 |
| 9 | Multi-session ≥3 distribution | -30 | Phân bổ đều 3+ buổi/tuần |
| 10 | **🆕 Required partial overlap warning** | -500 | Môn BB có 1 lớp HP trùng slot với 1 trong N lớp HP của môn BB khác |
| 11 | **🆕 Same teacher same day** | -40 | GV dạy nhiều lớp HP cùng 1 môn → gom cùng ngày |
| 12 | **🆕 Saturday avoidance** | -80/lesson | Chỉ xếp T7 khi hết slot T2-T6 |
| 13 | **🆕 Multi-session ≥3 distribution** | -30 | Phân bổ đều trong tuần |

> [!NOTE]
> Scorer phải lookup teacher/studentGroup qua `CourseSection` thay vì `Lesson.TeacherId` trực tiếp. Tạo helper: `GetTeacherForLesson(lesson, schedule)`, `GetStudentGroupsForLesson(lesson, schedule)`.

### 2.5 [NEW] `ConflictReporter.cs` ✅ Done
7 conflict types: GuestNoSlot, RequiredNotPlaced, ElectiveConflict, StudentGroupOverload, TimezoneViolation, **RequiredSingleSectionOverlap**, **LunchBreakViolation**

### 2.6 [NEW] `InputValidator.cs` ✅ Done
Validate trước solver: section có GV? Guest có AvailableWindow? StudentGroup? Đủ TimeSlots?

### 2.7 [NEW] `IIncrementalScorer` + `IncrementalScorer.cs` ✅ Done
```csharp
ScoreResult EvaluateMove(Schedule schedule, int lessonId, int? newTimeSlotId, int? newRoomId);
```
- Delta scoring: chỉ tính lesson bị di chuyển + lessons liên quan
- Return `NewConflicts` + `ResolvedConflicts` cho FE hiển thị realtime

### 2.8 [MODIFY] `ScheduleOrchestrator.cs` ✅ Done
```
InputValidator.Validate() → GraphColoringSolver.Solve() → TabuSearchSolver.Solve() → ConflictReporter.Analyze()
```

---

## Sprint 3: API & Async Job ✅ Hoàn thành

> **Build:** ✅ 0 errors | **Tests:** ✅ 24/24 passed

### 3.1 [NEW] `ScheduleSolverJob.cs` — BackgroundService ✅ Done
- `Channel<SolveJobRequest>` bounded queue (capacity 100)
- Progress tracking: phase, iteration, percentage
- Persist result khi hoàn thành qua `IScheduleOrchestrator`

### 3.2 [NEW] `ISolverJobService.cs` ✅ Done

### 3.3 [MODIFY] `ScheduleController.cs` — Async pattern ✅ Done
```
POST /api/schedule/solve         → jobId (async, 1 dòng logic)
GET  /api/schedule/solve/{id}    → polling status
POST /api/schedule/scenarios/{id}→ save scenario
GET  /api/schedule/result/{id}   → kết quả
POST /api/schedule/evaluate-move → incremental scoring
POST /api/schedule/hover-lesson  → lesson detail
```

### 3.4 [NEW] `ConstraintController.cs` ✅ Done
```
POST   /api/constraints/available-windows  → đăng ký window
DELETE /api/constraints/available-windows/{id}
POST   /api/constraints/lecturer           → đăng ký preference
DELETE /api/constraints/lecturer/{id}
```

### 3.5 DTOs mới ✅ Done
`EvaluateMoveRequest/Response`, `LessonDetailRequest/Response`, `SolverProgressDto`, `SolveJobStatusResponse`, `RegisterAvailableWindowRequest`, `RegisterConstraintRequest`

---

## Sprint 4: Testing & Benchmark 🟡 Đang tiến hành

| Test file | Scope | Trạng thái |
|---|---|---|
| `GraphColoringSolverTests.cs` | ConflictGraph edges, DSatur priority, GetValidSlots, ScoreSlot | ✅ Có sẵn (mở rộng thêm) |
| `ScheduleScorerV2Tests.cs` | 14 hard + 9 soft constraints riêng lẻ | ✅ Done (14 tests passed) |
| `ConflictReporterTests.cs` | Phân loại conflict, message generation | ⬜ |
| `InputValidatorTests.cs` | Validation rules | ⬜ |
| `IncrementalScorerTests.cs` | Delta scoring accuracy | ⬜ |
| Integration test | Full pipeline với seed data 104 sections | 🟡 Đang viết |
| Benchmark | Dataset 104 sections, target < 30s | ⬜ |

---

## Tổng Hợp Tiến Độ

| # | Item | Sprint | Status |
|---|---|---|---|
| B1 | `StudentGroup.MajorId` | 1 | ✅ Done |
| A5 | `Lesson.IsPinned` | 1 | ✅ Done |
| A1 | Lunch break → HARD (UTC+7) — enum & entity | 1 | ✅ Done (ConflictType.LunchBreakViolation) |
| A9 | Required single-section no-overlap — enum & entity | 1 | ✅ Done (ConflictType.RequiredSingleSectionOverlap) |
| — | EF Core migration `Sprint1_DomainModel` | 1 | ✅ Done |
| — | AppDbContext DbSets | 1 | ✅ Done |
| — | EF Configurations (M2M, JSON, ComplexProperty) | 1 | ✅ Done |
| — | InMemoryRepository xóa + ScheduleRepository mới | 1 | ✅ Done |
| — | DI update | 1 | ✅ Done |
| — | DTOs & Mappings update | 1 | ✅ Done |
| D | Incremental Scoring API | 2-3 | ✅ Done (`IncrementalScorer.cs`) |
| A10 | Required partial overlap warning | 2 | ✅ Done (S10 trong Scorer) |
| A11 | Same teacher same day | 2 | ✅ Done (`ScoreS9_SameTeacherSameDay`) |
| A12 | Saturday avoidance | 2 | ✅ Done (`ScoreS8_SaturdayAvoidance`) |
| C1 | TabuSearch `PlaceMove` | 2 | ✅ Done (`TabuSearchSolver.cs`) |
| A3 | SV idle gap constraint | 2 | ✅ Done (`ScoreS7_StudentIdleGap`) |
| C2 | Conflict graph optimization | 2 | ✅ Done (indexed lookup) |
| C3 | MinIterations adaptive stopping | 2 | ✅ Done (`TabuSearchOptions.MinIterations`) |
| A4 | Multi-session ≥3 distribution | 2 | ✅ Done (`ScoreS5_MultiSessionGap`) |
| A7 | Co-teaching clarification | 1 | ✅ Done (`SessionIndex=null` → dạy tất cả buổi) |
| — | Seed Data 2022/2023/2024 | — | ✅ Done (57 GV, 104 sections, 74 windows) |
| A2 | Room transition (BuildingId) | 3+ | ⬜ Phase 2 |
| A6 | Preferred Room | 3+ | ⬜ Phase 2 |
| A8 | StudentGroup hierarchy | 3+ | ⬜ Phase 2 |

---

## Open Questions Còn Lại

> [!IMPORTANT]
> 1. **Co-teaching:** `SectionTeacher.SessionIndex = null` nghĩa là "dạy tất cả buổi" hay "co-teaching cùng buổi với GV khác"? Cần quy ước rõ.
> 2. **AvailableWindow polymorphic:** Plan mới dùng `EntityType` + `EntityId` cho cả Teacher/Room/StudentGroup. Có thực sự cần window cho Room và StudentGroup không, hay chỉ Teacher là đủ?
> 3. **Schedule persistence:** `Schedule` hiện tại là POCO in-memory. Sau khi thêm `Id` để persist vào DB, cần quyết định: solver vẫn dùng in-memory `Schedule` object, hay load/save qua repository?
> 4. **Solver ↔ Lesson refactor:** Khi Lesson bỏ `TeacherId`/`StudentGroupId`, solver phải lookup qua `CourseSection`. Tạo **helper/extension methods** trên `Schedule` hay **denormalize** data vào solver-specific DTO?

```mermaid
gantt
    title SortSchedule v2.0 Timeline
    dateFormat YYYY-MM-DD
    section Sprint 1
    Domain Model + EF Core         :done, s1, 2026-05-07, 14d
    section Sprint 2
    GraphColoring + Scorer v2      :s2a, after s1, 10d
    TabuSearch + ConflictReporter  :s2b, after s2a, 11d
    Incremental Scoring            :s2c, after s2a, 7d
    section Sprint 3
    Async Job + API endpoints      :s3, after s2b, 14d
    section Sprint 4
    Testing + Benchmark            :s4, after s3, 7d
```
