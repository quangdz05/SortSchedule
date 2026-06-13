# Implementation Plan: Sprint 1 — Domain Model mới

Kế hoạch này vạch ra các bước thực hiện cho Sprint 1 trong tài liệu SortSchedule_XepLich_Engine.docx, tập trung vào việc mở rộng Domain Model để hỗ trợ các tính năng xếp thời khóa biểu phức tạp hơn và chuyển đổi hoàn toàn sang EF Core.

## IMPORTANT RULES

1. **Subject vs Course:** Trong project hiện tại đang dùng entity `Subject` (`Subject.cs`). Yêu cầu đề cập đến việc thêm `Course.DeliveryMode`, `Course.SessionsPerWeek`. Chúng ta nên đổi tên `Subject.cs` thành `Course.cs`.
2. **CourseSection & StudentGroupIds:** Để hỗ trợ nhiều StudentGroups cho một CourseSection, tôi sẽ cấu hình quan hệ Many-to-Many trong EF Core thông qua các bảng join ẩn (hoặc explicit join entities nếu cần tracking thêm data).
3. **SectionTeacher Role:** Tạo một enum `TeacherRole` (ví dụ: Assistant, Main) cho thuộc tính `Role` trong `SectionTeacher`. Ưu tiên dùng enum.
4. **TeacherId & StudentGroupId trong Lesson:** Hiện tại `Lesson` có chứa `TeacherId` và `StudentGroupId`. Khi thêm `CourseSectionId` vào `Lesson`, chúng ta sẽ lấy gián tiếp qua `CourseSection` và `SectionTeacher`.
5. Việc loại bỏ `InMemoryRepository` và chuyển hẳn sang `EF Core` sẽ ảnh hưởng trực tiếp đến logic xếp thời khóa biểu hiện tại nếu các dịch vụ Application (như `ScheduleScorer`, `FirstFitSolver`) đang phụ thuộc vào việc load toàn bộ dữ liệu lên memory một cách đồng bộ. Cần đảm bảo rằng các repository mới (EF Core) cung cấp đủ các phương thức truy vấn cần thiết (eager loading các relation như `CourseSection`, `Teacher`, `Room`).

---

## Proposed Changes

### Domain/Enums
Tạo các Enum mới để phục vụ các thuộc tính mở rộng.

#### [NEW] `TeacherType.cs`
Enum định nghĩa loại giáo viên (ví dụ: Resident, Guest).

#### [NEW] `TeacherRole.cs`
Enum định nghĩa vai trò của giáo viên trong một section (ví dụ: Main, Assistant).

---

### Domain/Entities
Mở rộng và thêm mới các Entity vào Domain model.

#### [NEW] `Faculty.cs`
- `Id` (int)
- `Name` (string)
- `Description` (string?)

#### [NEW] `Major.cs`
- `Id` (int)
- `Name` (string)
- `FacultyId` (int)
- Navigation: `Faculty`

#### [UPDATE] `Course.cs` 
- Đổi tên `Subject.cs` thành `Course.cs`.
- Thêm: `DeliveryMode` (DeliveryMode enum)
- Thêm: `SessionsPerWeek` (int)

#### [NEW] `CurriculumEntry.cs`
- `Id` (int)
- `MajorId` (int)
- `CourseId` (int)
- `Semester` (int)

#### [NEW] `CourseSection.cs`
- `Id` (int)
- `CourseId` (int)
- Navigation: `StudentGroups` (ICollection<StudentGroup>) - Đại diện cho `StudentGroupIds`
- Navigation: `SectionTeachers` (ICollection<SectionTeacher>)

#### [NEW] `SectionTeacher.cs`
- `Id` (int)
- `CourseSectionId` (int)
- `TeacherId` (int)
- `SessionIndex` (int?)
- `Role` (TeacherRole enum)

#### [NEW] `AvailableWindow.cs`
- `Id` (int)
- `EntityType` (enum: Teacher, Room, StudentGroup) - Để linh hoạt gán window cho ai/cái gì.
- `EntityId` (int)
- `DayOfWeek` (DayOfWeek)
- `StartTime` (TimeSpan)
- `EndTime` (TimeSpan)
- `IsLocked` (bool)

#### [NEW] `ScheduleConflict.cs`
- `Id` (int)
- `ScheduleId` (int)
- `ConflictType` (string / enum)
- `Description` (string)

#### [MODIFY] `Teacher.cs`
- Thêm thuộc tính `TeacherType` (TeacherType enum)
- Thêm thuộc tính `Timezone` (string)
- Thêm thuộc tính `MaxSlotsPerWeek` (int)

#### [MODIFY] `Lesson.cs`
- Thêm thuộc tính `CourseSectionId` (int)
- Thêm thuộc tính `SessionIndex` (int)
- Loại bỏ thuộc tính `TeacherId` + `StudentGroupId` do đã có `CourseSectionId`, việc tìm giáo viên hay học sinh giờ sẽ qua `CourseSection`

---

### Infrastructure/Persistence
Cập nhật EF Core Context và gỡ bỏ code cũ.

#### [MODIFY] `AppDbContext.cs`
- Thêm `DbSet` cho các entity mới: `Faculties`, `Majors`, `Courses`, `CurriculumEntries`, `CourseSections`, `SectionTeachers`, `AvailableWindows`, `ScheduleConflicts`.
- Override `OnModelCreating` để cấu hình quan hệ:
  - Many-to-Many giữa `CourseSection` và `StudentGroup`.
  - Many-to-Many giữa `CourseSection` và `Teacher` (Teacher pool).
  - One-to-Many cho các liên kết khác.

#### [DELETE] `Repositories/InMemoryScheduleScenarioRepository.cs`
- Xóa bỏ hoàn toàn class này khỏi dự án theo yêu cầu "bỏ InMemoryRepository".

#### [NEW] `Repositories/ScheduleRepository.cs` (hoặc các repositories tương ứng)
- Tạo các repository mới sử dụng `AppDbContext` (EF Core) để thay thế cho InMemoryRepository.
- Triển khai các interface cần thiết để lấy dữ liệu (phục vụ cho solver).

#### [MODIFY] `Extensions/ServiceCollectionExtensions.cs` (hoặc lớp DI tương tự)
- Xóa đăng ký Dependency Injection của `InMemoryScheduleScenarioRepository`.
- Thêm đăng ký DI cho các repository EF Core mới.

---

## Verification Plan

### Automated Tests
- Run `dotnet ef migrations add Sprint1_DomainModel` để xác minh EF Core model build thành công.
- Run `dotnet test` để đảm bảo các Unit Test hiện tại (như `ScheduleScorerTests`) không bị hỏng, và nếu bị hỏng do thay đổi entity, tiến hành update test.

### Manual Verification
- Sử dụng Swagger UI (nếu có API) hoặc logic khởi tạo ứng dụng để đảm bảo DB schema mới được generate chính xác trong PostgreSQL/SQL Server.
- Có thể viết một script seed data nhỏ cho `Faculty`, `Major`, `Course`, `CourseSection` để verify các relationship (đặc biệt là Many-to-Many) hoạt động trơn tru với EF Core.
