# Kiến trúc hệ thống SortSchedule (Clean Architecture)

Tài liệu này phản ánh trạng thái hiện tại của hệ thống sau khi hoàn thành Sprint 2:
- Domain Model V2.0 (Course, CourseSection, SectionTeacher, Faculty, Major, CurriculumEntry, AvailableWindow, LecturerConstraint, ScheduleConflict).
- Thuật toán Phase 1 nâng cấp: **Graph Coloring (DSatur)** thay thế FirstFitSolver.
- **IncrementalScorer** — partial re-scorer cho drag-and-drop frontend.
- **ConflictReporter** + **InputValidator** — phân tích xung đột và kiểm tra đầu vào.
- Permission-Based Authorization (PBAC) với `HasPermissionAttribute`.
- **Share layer** (`SortSchedule.Share`) cung cấp `Result<T>` pattern chung.
- Persistence Layer (EF Core + SQL Server) với đầy đủ migrations.
- JWT Authentication (Register, Login, Refresh Token) + UserService.
- Solve bất đồng bộ (fire-and-fire) với trạng thái Queued/Running/Completed/Failed.
- CORS middleware cho phép tất cả origin (dev).

---

## Cấu trúc thư mục hiện tại

```text
SortSchedule/
|- Application/
|  |- Abstractions/
|  |  |- Auth/
|  |  |  |- IAuthService.cs
|  |  |  |- IPasswordHasher.cs
|  |  |  `- ITokenService.cs
|  |  |- User/
|  |  |  |- IUserRepository.cs
|  |  |  `- IUserService.cs
|  |  |- IConflictReporter.cs
|  |  |- IIncrementalScorer.cs
|  |  |- IInputValidator.cs
|  |  |- IScheduleOrchestrator.cs
|  |  |- IScheduleScenarioRepository.cs
|  |  |- IScheduleScorer.cs
|  |  |- IScheduleSolver.cs
|  |  `- ScoreEvaluationResult.cs
|  |- DTOs/
|  |  |- Auth/
|  |  |  |- AuthResponse.cs
|  |  |  |- LoginRequest.cs
|  |  |  |- RefreshTokenRequest.cs
|  |  |  `- TokenValidationResult.cs
|  |  |- Schedules/
|  |  |  |- ScheduleContracts.cs    (tất cả DTO xếp lịch + SolveScheduleRequest/Response)
|  |  |  `- ScheduleMappings.cs     (DTO ↔ Domain extension methods)
|  |  `- User/
|  |     |- ChangePasswordRequest.cs
|  |     |- CreateUserRequest.cs
|  |     `- CreateUserResponse.cs
|  |- Entities/
|  |  `- ScheduleMove.cs
|  |- Options/
|  |  `- TabuSearchOptions.cs
|  |- Services/
|  |  |- AuthService.cs
|  |  |- ConflictReporter.cs
|  |  |- GraphColoringSolver.cs
|  |  |- IncrementalScorer.cs
|  |  |- InputValidator.cs
|  |  |- ScheduleOrchestrator.cs
|  |  |- ScheduleScorer.cs
|  |  |- TabuSearchSolver.cs
|  |  `- UserService.cs
|  |- Validators/
|  |  |- ChangePasswordRequestValidator.cs
|  |  |- CreateUserRequestValidator.cs
|  |  |- LoginRequestValidator.cs
|  |  `- RefreshTokenRequestValidator.cs
|  `- SortSchedule.Application.csproj
|- Domain/
|  |- Common/
|  |  `- HardSoftScore.cs
|  |- Entities/
|  |  |- AppRole.cs
|  |  |- AppUser.cs
|  |  |- AvailableWindow.cs
|  |  |- Course.cs
|  |  |- CourseSection.cs
|  |  |- CurriculumEntry.cs
|  |  |- Faculty.cs
|  |  |- LecturerConstraint.cs
|  |  |- Lesson.cs
|  |  |- Major.cs
|  |  |- Permission.cs
|  |  |- RefreshToken.cs
|  |  |- RolePermission.cs
|  |  |- Room.cs
|  |  |- Schedule.cs
|  |  |- ScheduleConflict.cs
|  |  |- SectionTeacher.cs
|  |  |- StudentGroup.cs
|  |  |- Subject.cs
|  |  |- Teacher.cs
|  |  |- TimeSlot.cs
|  |  `- UserRole.cs
|  |- Enums/
|  |  |- DeliveryMode.cs
|  |  `- RoomType.cs           (+ CourseType, TeacherType, TeacherRole, ConflictType,
|  |                              ConflictLevel, PermissionAction, AvailableWindowEntityType,
|  |                              SolveStatus)
|  |- Extensions/
|  |  `- ScheduleExtensions.cs (DeepClone, GetAllTeachers, GetStudentGroups, GetCourse,
|  |                              GetCourseSection, IsLunchBreak, ToDto)
|  `- SortSchedule.Domain.csproj
|- Infrastructure/
|  |- Auth/
|  |  |- JwtSettings.cs
|  |  |- PasswordHasher.cs
|  |  `- TokenService.cs
|  |- Authorization/
|  |  |- HasPermissionAttribute.cs
|  |  |- PermissionAuthorizationHandler.cs
|  |  |- PermissionPolicyProvider.cs
|  |  `- PermissionRequirement.cs
|  |- DI/
|  |  `- DependencyInjection.cs
|  |- Extensions/
|  |  `- EnumParser.cs
|  |- Middleware/
|  |  `- ExceptionHandlingMiddleware.cs
|  |- Persistence/
|  |  |- AppDbContext.cs
|  |  |- Configurations/
|  |  |  |- AppRoleConfiguration.cs
|  |  |  |- AppUserConfiguration.cs
|  |  |  |- PermissionConfiguration.cs   (seed 8 permissions mặc định)
|  |  |  |- RefreshTokenConfiguration.cs
|  |  |  |- RolePermissionConfiguration.cs
|  |  |  |- SchedulingConfigurations.cs  (Schedule, CourseSection, ScheduleConflict)
|  |  |  `- UserRoleConfiguration.cs
|  |  |- Migrations/
|  |  |  |- 20260423155702_InitialAuth.*
|  |  |  |- 20260430162937_AddPermissions.*
|  |  |  |- 20260502143156_AddUserCreatePermission.*
|  |  |  |- 20260507031810_Sprint1_DomainModel.*
|  |  |  `- AppDbContextModelSnapshot.cs
|  |  `- Repositories/
|  |     |- ScheduleRepository.cs     (EF Core — lưu/lấy Schedule + Lesson + Conflict)
|  |     `- UserRepository.cs
|  `- SortSchedule.Infrastructure.csproj
|- SortSchedule/                              (Presentation / API Layer)
|  |- Controllers/
|  |  |- Common/
|  |  |  `- BaseController.cs
|  |  |- AuthController.cs
|  |  |- ScheduleController.cs
|  |  `- UserController.cs
|  |- Program.cs
|  |- appsettings.json
|  |- appsettings.Development.json
|  |- SortSchedule.csproj
|  |- payload.json / payload2.json / payload3.json
|- SortSchedule.Tests/
|  |- Application/
|  |  |- Scoring/
|  |  |  `- ConstraintTests.cs
|  |  |- GraphColoringSolverTests.cs
|  |  |- ScheduleScorerTests.cs
|  |  |- TabuSearchSolverTests.cs
|  |  `- TestScheduleFactory.cs
|  |- Auth/
|  |  `- TokenServiceTests.cs
|  |- Contracts/
|  |  `- EnumParserTests.cs
|  |- GlobalUsings.cs
|  `- SortSchedule.Tests.csproj
|- Share/
|  `- SortSchedule.Share/
|     |- Common/
|     |  `- Result.cs                 (Result<T> pattern — Success/Failure + Message + StatusCode)
|     `- SortSchedule.Share.csproj
`- SortSchedule.slnx
```

---

## Phân tách layer và trách nhiệm

### Share (SortSchedule.Share)

- **Common/Result.cs:** Generic `Result<T>` pattern dùng xuyên suốt mọi layer.
  - `SuccessResult(data, message)`, `FailureResult(message, statusCode)`.
  - Không phụ thuộc vào bất kỳ layer nào — tất cả các layer đều có thể reference.

### Domain (SortSchedule.Domain)

- **Entities lịch học (V2.0):**
  - `Course` — môn học (CourseType: Required/Elective, SessionsPerWeek, RequiredRoomType).
  - `CourseSection` — lớp học phần, chứa `List<StudentGroup>` và `List<SectionTeacher>`.
  - `SectionTeacher` — liên kết giáo viên với section (TeacherRole: Main/Assistant, SessionIndex).
  - `Lesson` — buổi học (liên kết với CourseSection qua CourseSectionId, hỗ trợ IsPinned).
  - `Faculty`, `Major`, `CurriculumEntry` — cấu trúc học thuật.
  - `AvailableWindow` — khung thời gian khả dụng (Teacher hoặc Room, theo DayOfWeek + TimeSpan).
  - `LecturerConstraint` — ưu tiên/cấm slot của giảng viên (IsPreferred, Weight).
  - `ScheduleConflict` — xung đột được phát hiện sau khi solve (ConflictType, ConflictLevel, AffectedEntityIds).
- **Entities xác thực:** `AppUser`, `AppRole`, `UserRole`, `RefreshToken`, `Permission`, `RolePermission`.
- **Common:** `HardSoftScore` (readonly record struct, IComparable, arithmetic operators).
- **Enums:** `RoomType`, `DeliveryMode`, `CourseType`, `TeacherType`, `TeacherRole`, `ConflictType`, `ConflictLevel`, `PermissionAction`, `AvailableWindowEntityType`, `SolveStatus`.
- **Extensions/ScheduleExtensions.cs:** Helper methods — `DeepClone()`, `GetAllTeachers()`, `GetStudentGroups()`, `GetCourse()`, `GetCourseSection()`, `IsLunchBreak()`, `ToDto()`.
- Không phụ thuộc vào Application, Infrastructure hay API.

### Application (SortSchedule.Application)

**Abstractions:**
- `IScheduleOrchestrator` — `Solve()`, `SolveAsync()`, `SaveScenarioAsync()`, `GetResultAsync()`.
- `IScheduleSolver` — `Solve(schedule, cancellationToken)`.
- `IScheduleScorer` — `CalculateScore(schedule)` → `HardSoftScore`.
- `IIncrementalScorer` — `EvaluateMove(schedule, lessonId, newTimeSlotId, newRoomId)` → `ScoreEvaluationResult`.
- `IConflictReporter` — `Analyze(schedule)` → `List<ScheduleConflict>`.
- `IInputValidator` — `Validate(schedule)` → `Result<bool>`.
- `IScheduleScenarioRepository` — `GetScenarioAsync`, `SaveScenarioAsync`, `GetResultAsync`, `SaveResultAsync`.
- `ScoreEvaluationResult` — DTO chứa `OriginalScore`, `NewScore`, `ScoreDelta`, `AddedConflicts`, `ResolvedConflicts`.
- Auth: `IAuthService`, `ITokenService`, `IPasswordHasher`.
- User: `IUserRepository`, `IUserService`.

**DTOs:**
- `Schedules/ScheduleContracts.cs` — toàn bộ DTO xếp lịch V2.0 + legacy:
  - `ScheduleDto`, `LessonDto`, `CourseSectionDto`, `SectionTeacherDto`, `CourseDto`, `AvailableWindowDto`, `LecturerConstraintDto`, `ScheduleConflictDto`.
  - `SolveScheduleRequest`, `SolveScheduleResponse`, `SolveScheduleStatusResponse`.
- `Schedules/ScheduleMappings.cs` — extension methods `ToDomain()` / `ToDto()`.
- `Auth/` — `AuthResponse`, `LoginRequest`, `RefreshTokenRequest`, `TokenValidationResult`.
- `User/` — `CreateUserRequest`, `CreateUserResponse`, `ChangePasswordRequest`.

**Services:**
- `GraphColoringSolver` — Phase 1 solver dùng thuật toán DSatur (Graph Coloring):
  - Build conflict graph giữa các Lessons (shared teacher / shared group / required single-section).
  - Phân bổ TimeSlot + Room theo saturation giảm dần.
  - Guest Teachers: whitelist AvailableWindow; Resident Teachers: blacklist LecturerConstraints.
  - Pinned lessons được bỏ qua (giữ nguyên assignment).
  - Heuristic `ScoreSlot`: ưu tiên preferred slots, phạt Saturday.
- `TabuSearchSolver` — Phase 2 optimization (Tabu Search với `TabuSearchOptions`).
- `ScheduleScorer` — tính hard/soft score (14 hard + 9 soft constraints, xem chi tiết trong algorithms.md).
- `IncrementalScorer` — partial re-scorer cho drag-and-drop:
  - Chỉ tái tính 7 constraint ảnh hưởng trực tiếp (H1, H2, H3, H6, H7, H12, H14).
  - Áp dụng move tạm thời → tính delta → rollback.
  - Diff conflict list bằng signature `{ConflictType}_{sortedEntityIds}`.
- `ScheduleOrchestrator` — điều phối pipeline: InputValidator → GraphColoring → TabuSearch → ConflictReporter.
- `ConflictReporter` — phân tích schedule đã solve, tạo `List<ScheduleConflict>`.
- `InputValidator` — kiểm tra tính hợp lệ dữ liệu đầu vào trước khi solve.
- `AuthService`, `UserService` — nghiệp vụ xác thực và quản lý người dùng.

**Options:** `TabuSearchOptions` (TabuTenure, MaxIterations, NeighborhoodSize).

**Validators:** `CreateUserRequestValidator`, `ChangePasswordRequestValidator`, `LoginRequestValidator`, `RefreshTokenRequestValidator`.

- Phụ thuộc vào Domain và Share.

### Infrastructure (SortSchedule.Infrastructure)

- **Auth:** `JwtSettings`, `PasswordHasher` (BCrypt), `TokenService` (JWT + SHA256 refresh hash).
- **Authorization (PBAC):**
  - `HasPermissionAttribute` — `[HasPermission("Resource", PermissionAction.Action)]`.
  - `PermissionRequirement`, `PermissionPolicyProvider` — dynamic policy theo `{Resource}:{Action}`.
  - `PermissionAuthorizationHandler` — tra cứu permissions của user qua `IAuthService.GetUserPermissionsAsync()`.
- **DI/DependencyInjection.cs:**
  - `AddScheduleServices()` — đăng ký toàn bộ scheduling services.
  - `AddAuthServices()` — đăng ký DB, JWT, auth/user services, validators, PBAC handlers.
- **Extensions/EnumParser.cs** — parse fail-fast cho enum (Normalize FormC → Trim → Enum.Parse ignoreCase).
- **Middleware/ExceptionHandlingMiddleware.cs** — RFC 7807 ProblemDetails.
- **Persistence:**
  - `AppDbContext` — EF Core context.
  - Configurations: `ScheduleConfiguration` (ignore master-data collections; only Lessons + Conflicts owned by Schedule), `CourseSectionConfiguration` (M2M StudentGroups, 1-N SectionTeachers), `ScheduleConflictConfiguration` (AffectedEntityIds JSON), `PermissionConfiguration` (seed 8 permissions), `RolePermissionConfiguration`.
  - Migrations: 4 lần migrate (InitialAuth → AddPermissions → AddUserCreatePermission → Sprint1_DomainModel).
  - `ScheduleRepository` — EF Core, lưu/lấy `Schedule` kèm `Lessons` và `Conflicts` (master data được ignore trong EF, load riêng).
  - `UserRepository` — EF Core, quản lý AppUser, RefreshToken.
- **Packages:** EF Core SqlServer 10.x, EF Core Tools 10.x, BCrypt.Net-Next 4.x, JwtBearer 10.x.
- Phụ thuộc vào Application, Domain, Share.

### Presentation/API (SortSchedule)

- **Controllers/Common/BaseController.cs** — `HandleActionAsync()` chuyển `Result<T>` thành `IActionResult`.
- **Controllers:**
  - `AuthController` — `POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/refresh-token`.
  - `ScheduleController` — `POST /api/schedule/solve` (async fire-and-fire), `GET /api/schedule/solve/{scenarioId}` (poll status), `GET /api/schedule/result/{scenarioId}`, `POST /api/schedule/scenarios/{scenarioId}`.
  - `UserController` — `POST /api/users` (bulk create, requires `User:Create` permission).
- **Program.cs:** CORS (`AllowAnyOrigin` in dev), Swagger JWT, `AddScheduleServices`, `AddAuthServices`, CORS → Authentication → Authorization middleware pipeline.
- **Packages:** JwtBearer 10.x, EF Core Design 10.x, Swashbuckle 9.x.
- Phụ thuộc vào Application, Domain, Infrastructure.

### Tests (SortSchedule.Tests)

- **Application/:** `GraphColoringSolverTests`, `ScheduleScorerTests`, `TabuSearchSolverTests`, `TestScheduleFactory`.
- **Application/Scoring/:** `ConstraintTests` (hard constraint H7 RoomType, H2 room conflict, etc.).
- **Auth/:** `TokenServiceTests`.
- **Contracts/:** `EnumParserTests`.
- **Packages:** xUnit 2.9, NSubstitute 5.3, coverlet 6.x, NET.Test.Sdk 17.14.1.
- Tham chiếu Application, Domain, SortSchedule.

---

## Luồng xử lý dữ liệu

### Luồng Solve bất đồng bộ

1. Client gửi `POST /api/schedule/solve` với `SolveScheduleRequest` (scenarioId + ScheduleDto hoặc chỉ scenarioId).
2. Controller kiểm tra scenarioId hợp lệ; nếu đang Queued/Running → trả status ngay.
3. Đặt trạng thái `Queued` → `_solveStates[scenarioId]`.
4. `Task.Run()` (fire-and-fire) → đặt `Running` → gọi `orchestrator.SolveAsync()`.
5. **Pipeline trong SolveAsync:**
   - Map `ScheduleDto → Schedule` (hoặc load từ `ScheduleRepository`).
   - `InputValidator.Validate()` — kiểm tra dữ liệu.
   - `GraphColoringSolver.Solve()` — DSatur phase 1.
   - `TabuSearchSolver.Solve()` — Tabu Search phase 2.
   - `ConflictReporter.Analyze()` — gán conflicts vào schedule.
   - `SaveResultAsync()` nếu `SaveResult=true`.
6. Cập nhật `_solveStates[scenarioId]` → `Completed/Failed`.
7. Client poll `GET /api/schedule/solve/{scenarioId}` → nhận `SolveScheduleStatusResponse`.

### Luồng Evaluate Move (Drag-and-drop)

> Được phục vụ bởi `IIncrementalScorer` — gọi trực tiếp từ frontend qua API (endpoint riêng sẽ được thêm ở Sprint 3).

1. `IIncrementalScorer.EvaluateMove(schedule, lessonId, newTimeSlotId, newRoomId)`.
2. Snapshot conflict list hiện tại (`ConflictReporter.Analyze()`).
3. Tính `ComputeLocalHard()` tại vị trí cũ (7 constraints).
4. Apply move tạm thời lên `lesson` (mutate, không clone).
5. Tính `ComputeLocalHard()` tại vị trí mới + snapshot conflict mới.
6. Rollback mutation.
7. Trả `ScoreEvaluationResult` (OriginalScore, NewScore, ScoreDelta, AddedConflicts, ResolvedConflicts).

### Luồng Auth

1. **Register:** `POST /api/auth/register` → validate → hash password → gán role Student → tạo token pair → `AuthResponse`.
2. **Login:** `POST /api/auth/login` → verify email/password → revoke old tokens → tạo token pair mới → `AuthResponse`.
3. **Refresh:** `POST /api/auth/refresh-token` → validate expired access token → verify refresh token hash → rotate token pair → `AuthResponse`.

### Luồng Permission Check

1. Controller action được đánh dấu `[HasPermission("Resource", PermissionAction.Action)]`.
2. `PermissionPolicyProvider` tạo dynamic `AuthorizationPolicy` cho `{Resource}:{Action}`.
3. `PermissionAuthorizationHandler` lấy userId từ claims → gọi `IAuthService.GetUserPermissionsAsync()` → kiểm tra.

---

## Quy tắc phụ thuộc (Dependency Rule)

Hướng phụ thuộc hợp lệ:
```
SortSchedule (API) → Infrastructure → Application → Domain
SortSchedule (API) → Application
SortSchedule (API) → Domain
Infrastructure      → Share
Application         → Share
SortSchedule.Tests  → Application, Domain, SortSchedule
```

Hướng phụ thuộc không hợp lệ:
- Domain phụ thuộc Application, Infrastructure hoặc Share.
- Application phụ thuộc Infrastructure.

---

## Project references

| Project | References | Key Packages |
|---|---|---|
| `SortSchedule.Domain` | — | — |
| `SortSchedule.Share` | — | — |
| `SortSchedule.Application` | Domain, Share | FluentValidation 12.0.0 |
| `SortSchedule.Infrastructure` | Application, Domain, Share | BCrypt.Net-Next 4.0.3, JwtBearer 10.0.0, EF Core SqlServer 10.0.0, EF Core Tools 10.0.0 |
| `SortSchedule` (API) | Application, Domain, Infrastructure | JwtBearer 10.0.0, EF Core Design 10.0.7, Swashbuckle 9.0.6 |
| `SortSchedule.Tests` | Application, Domain, SortSchedule | xUnit 2.9.0, NSubstitute 5.3.0, coverlet 6.0.2 |

---

## DI và cấu hình

### AddScheduleServices
```
TabuSearchOptions           ← section "TabuSearch" trong appsettings.json
IScheduleScenarioRepository → ScheduleRepository      (Scoped — EF Core)
IScheduleScorer             → ScheduleScorer          (Singleton)
IConflictReporter           → ConflictReporter        (Singleton)
IInputValidator             → InputValidator          (Transient)
GraphColoringSolver                                   (Transient)
TabuSearchSolver                                      (Transient — inject IScheduleScorer + IOptions<TabuSearchOptions>)
IIncrementalScorer          → IncrementalScorer       (Transient)
IScheduleOrchestrator       → ScheduleOrchestrator    (Transient)
```

### AddAuthServices
```
AppDbContext                → SQL Server (DefaultConnection)
JwtSettings                 ← section "JwtSettings"
IUserRepository             → UserRepository          (Scoped)
IPasswordHasher             → PasswordHasher          (Scoped)
ITokenService               → TokenService            (Scoped)
IAuthService                → AuthService             (Scoped)
IUserService                → UserService             (Scoped)
IValidator<CreateUserRequest>        → CreateUserRequestValidator        (Scoped)
IValidator<ChangePasswordRequest>    → ChangePasswordRequestValidator    (Scoped)
IValidator<LoginRequest>             → LoginRequestValidator             (Scoped)
IValidator<RefreshTokenRequest>      → RefreshTokenRequestValidator      (Scoped)
JWT Bearer Authentication + Authorization
IAuthorizationPolicyProvider → PermissionPolicyProvider    (Singleton)
IAuthorizationHandler        → PermissionAuthorizationHandler (Scoped)
```

### Middleware pipeline (Program.cs)
1. `UseSwagger` + `UseSwaggerUI` (Development only).
2. `UseMiddleware<ExceptionHandlingMiddleware>()`.
3. `UseCors("AllowFrontend")` — AllowAnyOrigin (dev).
4. `UseAuthentication()`.
5. `UseAuthorization()`.
6. `MapControllers()`.
7. `MapGet("/")` → redirect `/swagger`.

---

## Chuẩn dữ liệu enum qua API

- **RoomType:** `Theory`, `Practice`.
- **DeliveryMode:** `Offline`, `Online`.
- **CourseType:** `Required`, `Elective`.
- **TeacherType:** `Resident`, `Guest`.
- **TeacherRole:** `Main`, `Assistant`.
- **PermissionAction:** `Read`, `Create`, `Update`, `Delete`, `Manage`.
- **SolveStatus:** `Queued`, `Running`, `Completed`, `Failed`.
- Parse qua `EnumParser`: `Normalize(FormC)` → `Trim()` → `Enum.Parse(ignoreCase: true)` — fail-fast với giá trị không hợp lệ.

---

## Permissions mặc định (seed data)

| Permission | Resource | Action |
|---|---|---|
| Read Schedule | Schedule | Read |
| Manage Schedule | Schedule | Manage |
| Update Schedule | Schedule | Update |
| Create Free Time | FreeTime | Create |
| Create Feedback | Feedback | Create |
| Read Feedback | Feedback | Read |
| Update Feedback | Feedback | Update |
| Create User | User | Create |

---

## Cấu hình appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=...;Initial Catalog=SortSchedule;..."
  },
  "TabuSearch": {
    "TabuTenure": 50,
    "MaxIterations": 5000,
    "NeighborhoodSize": 300
  },
  "JwtSettings": {
    "Key": "REPLACE-IN-ENVIRONMENT-WITH-AT-LEAST-64-BYTES-OF-RANDOM-DATA",
    "Issuer": "SortSchedule",
    "Audience": "SortSchedule",
    "AccessTokenExpiryMinutes": 15,
    "RefreshTokenExpiryDays": 7
  }
}
```

> **Lưu ý bảo mật:** `JwtSettings.Key` trong `appsettings.json` chỉ dùng cho development. Production phải dùng environment variable hoặc secret manager.

> **Lưu ý EF Core:** Master data (`Teachers`, `Rooms`, `StudentGroups`, `Subjects`, `Courses`, `TimeSlots`, `CourseSections`, `AvailableWindows`, `LecturerConstraints`) được `Ignore()` trong `ScheduleConfiguration` — không lưu vào bảng Schedule. Repository phải tự load dữ liệu master vào `Schedule` object trước khi truyền cho solver.
