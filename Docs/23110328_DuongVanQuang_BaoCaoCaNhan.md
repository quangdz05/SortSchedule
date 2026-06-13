# BÁO CÁO CÁ NHÂN — ĐỒ ÁN CHUYÊN NGÀNH

**TRƯỜNG ĐẠI HỌC VIỆT NHẬT — ĐẠI HỌC QUỐC GIA HÀ NỘI**

---

| | |
|---|---|
| **Họ và tên** | Dương Văn Quang |
| **Mã sinh viên** | 23110328 |
| **Nhóm / Lớp** | Nhóm 6 |
| **Tên đề tài nhóm** | Ứng dụng lập lịch (SortSchedule) |
| **Vai trò trong nhóm** | Thành viên – Lập trình Frontend, tích hợp API, tài liệu, kiểm thử thủ công |

---

## 1. Đánh giá nhóm (Evaluation of team)

### 1.1. Mô hình đánh giá có trọng số

Các thành viên nhóm 6:
- **TV A**: Mai Thế Toàn (Nhóm trưởng)
- **TV B**: Dương Văn Quang
- **TV C**: Nguyễn Thế Quang
- **TV D**: Bùi Quang Vinh

| Tiêu chí (Factor) | Trọng số | TV A – Mai Thế Toàn | TV B – Dương Văn Quang | TV C – Nguyễn Thế Quang | TV D – Bùi Quang Vinh |
|---|---|---|---|---|---|
| Đóng góp chuyên môn / kỹ thuật | 30 | 10 | 7 | 9 | 7 |
| Lập trình & xây dựng sản phẩm | 25 | 10 | 7 | 9 | 7 |
| Thiết kế & tài liệu | 10 | 8 | 9 | 7 | 7 |
| Tham gia họp & đúng hạn | 10 | 9 | 8 | 8 | 8 |
| Trình bày / demo | 15 | 9 | 8 | 8 | 7 |
| Tinh thần hợp tác | 10 | 9 | 8 | 8 | 8 |
| **ĐIỂM TỔNG (có trọng số)** | **100** | **9.55** | **7.55** | **8.55** | **7.20** |

> **Công thức:** Điểm tổng = Σ(trọng số × điểm) ÷ Σ(trọng số)

### 1.2. Nhận xét từng thành viên

#### Mai Thế Toàn (TV A) — Nhóm trưởng
Toàn là trụ cột kỹ thuật chính của nhóm, đảm nhận phần lớn thiết kế kiến trúc hệ thống theo Clean Architecture và toàn bộ thuật toán lõi bao gồm Graph Coloring (DSatur) và Tabu Search Optimizer. Toàn cũng viết phần lớn unit test cho solver và scorer, đảm bảo 24/24 test cases passed. Với vai trò nhóm trưởng, Toàn luôn chủ động phân chia công việc rõ ràng và hỗ trợ các thành viên khi gặp khó khăn kỹ thuật. Đặc biệt, Toàn đã thiết kế hệ thống chấm điểm HardSoftScore với 14 hard constraints và 13 soft constraints, phản ánh sự hiểu biết sâu về bài toán xếp lịch. Điểm mạnh nổi bật là khả năng tư duy thuật toán và khả năng hoàn thành công việc đúng hạn. Minh chứng: commit thuật toán DSatur, TabuSearch, ScheduleScorer, pipeline solver, test suites.

#### Dương Văn Quang (TV B) — Bản thân
Tôi chịu trách nhiệm phát triển giao diện frontend, tích hợp các API endpoint với giao diện, viết tài liệu kỹ thuật và thực hiện kiểm thử thủ công. Tôi đã xây dựng khung frontend cơ bản cho ứng dụng, kết nối với các API xác thực (login, register, refresh token) và các API xếp lịch (solve, polling status, evaluate-move). Ngoài ra, tôi cũng đóng góp vào việc viết tài liệu hướng dẫn sử dụng và tài liệu kỹ thuật cho dự án. Tuy nhiên, do kinh nghiệm frontend còn hạn chế, tốc độ hoàn thành giao diện chưa nhanh như kỳ vọng, phần UI/UX cần tiếp tục hoàn thiện. Minh chứng: screenshot giao diện, code tích hợp API, tài liệu dự án.

#### Nguyễn Thế Quang (TV C)
Thế Quang đảm nhận các module quan trọng về tính năng real-time và bảo mật: Incremental Scorer cho tính năng kéo-thả, background job (HostedService + Channel) cho solve bất đồng bộ, hệ thống JWT Authentication và Permission-Based Authorization (PBAC). Quang có khả năng tự nghiên cứu và triển khai các pattern phức tạp như async job queue, delta scoring, và token rotation. Incremental Scorer của Quang đáp ứng tốt yêu cầu real-time với thời gian phản hồi ~2ms. Quang cũng viết test cho auth service và token service. Điểm mạnh là khả năng xử lý các bài toán concurrency và security. Minh chứng: commit IncrementalScorer, ScheduleSolverJob, JWT auth flow, PBAC handler.

#### Bùi Quang Vinh (TV D)
Vinh chịu trách nhiệm toàn bộ tầng dữ liệu: thiết kế Entity Framework Core configurations, viết migrations, cấu hình database schema và seeding data. Vinh đã thiết kế cấu trúc bảng cho tất cả scheduling entities (Faculty, Major, Course, CourseSection, SectionTeacher, AvailableWindow, LecturerConstraint, ScheduleConflict) với các mối quan hệ M2M, 1-N phức tạp. Vinh cũng xử lý việc chuyển đổi từ InMemoryRepository sang EF Core Repository. Công việc của Vinh là nền tảng để các thành viên khác xây dựng nghiệp vụ phía trên. Điểm cần cải thiện là tốc độ xử lý task và chủ động hơn trong giao tiếp nhóm. Minh chứng: commit DB configurations, migration Sprint1_DomainModel, seed data.

---

## 2. Tự đánh giá (Self-evaluation)

### 2.1. Đóng góp của bản thân vào sản phẩm (200 – 300 từ)

Trong dự án SortSchedule, tôi đảm nhận vai trò phát triển **Frontend**, **tích hợp API**, **viết tài liệu** và **kiểm thử thủ công** cho hệ thống.

**Về Frontend**, tôi đã xây dựng khung giao diện nền cho ứng dụng web, bao gồm: trang đăng nhập/đăng ký, trang danh sách thời khóa biểu, và giao diện hiển thị kết quả xếp lịch. Tôi sử dụng HTML, CSS và JavaScript để tạo các component giao diện, đảm bảo layout responsive và thân thiện với người dùng.

**Về tích hợp API**, tôi kết nối frontend với các endpoint backend thông qua Fetch API/Axios, bao gồm: luồng xác thực (login, register, refresh token), luồng xếp lịch (POST /api/schedule/solve, GET polling status), và luồng đánh giá move (POST /api/schedule/evaluate-move). Tôi xử lý logic hiển thị trạng thái solve job (Queued → Running → Completed) và hiển thị kết quả conflict report cho admin.

**Về tài liệu**, tôi tham gia viết và biên tập tài liệu kỹ thuật của dự án, bao gồm: mô tả kiến trúc hệ thống, hướng dẫn cài đặt và sử dụng API, tài liệu phân tích yêu cầu chức năng và phi chức năng. Tôi cũng giúp tổng hợp tài liệu báo cáo đồ án nhóm theo cấu trúc yêu cầu.

**Về kiểm thử thủ công**, tôi thực hiện test các luồng chính trên giao diện: đăng nhập, xem lịch, trigger solve, polling kết quả, kéo thả lesson và xem conflict. Tôi ghi nhận các lỗi phát hiện được và phối hợp với các thành viên backend để fix bug.

### 2.2. Phản tỉnh về quá trình thực hiện (200 – 300 từ)

Quá trình thực hiện đồ án là một trải nghiệm vừa thách thức vừa bổ ích. Với vai trò phát triển frontend và tích hợp API, tôi gặp một số khó khăn đáng kể.

**Khó khăn kỹ thuật** lớn nhất là việc tích hợp frontend với backend có kiến trúc phức tạp. Backend sử dụng Clean Architecture với nhiều layer (Domain, Application, Infrastructure, Presentation), các DTO lồng nhau sâu (ScheduleDto chứa LessonDto, CourseSectionDto, SectionTeacherDto...) khiến việc parse và hiển thị dữ liệu trên frontend khá phức tạp. Đặc biệt, luồng solve bất đồng bộ (fire-and-fire) yêu cầu tôi phải implement cơ chế polling status liên tục, xử lý các trạng thái Queued/Running/Completed/Failed một cách chính xác.

**Cách giải quyết**: Tôi đã nghiên cứu kỹ tài liệu API (Swagger UI), đọc code DTO để hiểu cấu trúc dữ liệu, và trao đổi trực tiếp với Toàn (backend lead) khi gặp vấn đề về contract giữa frontend và backend. Tôi cũng sử dụng Postman để test API trước khi tích hợp vào giao diện.

**Điểm mạnh** của bản thân: kiên nhẫn trong việc debug, chủ động hỏi khi không hiểu, và có khả năng viết tài liệu mạch lạc.

**Điểm yếu**: kiến thức frontend framework (React/Vue) còn hạn chế nên tốc độ phát triển giao diện chưa nhanh; đôi khi chưa chủ động đề xuất giải pháp kỹ thuật mà phụ thuộc nhiều vào hướng dẫn của nhóm trưởng. Ngoài ra, kỹ năng thiết kế UI/UX cần được cải thiện để tạo ra giao diện đẹp hơn và trải nghiệm người dùng tốt hơn.

### 2.3. Bài học học hỏi được (200 – 300 từ)

Qua quá trình thực hiện đồ án, tôi đã học được nhiều kiến thức và kỹ năng quý giá, liên quan trực tiếp đến các Chuẩn đầu ra (CĐR) của môn học.

**Về kỹ thuật (CĐR2, CĐR3)**: Tôi hiểu sâu hơn về cách xây dựng ứng dụng web full-stack, đặc biệt là cách frontend giao tiếp với backend REST API thông qua JWT authentication. Tôi học được cách xử lý token (access token, refresh token), implement cơ chế auto-refresh khi token hết hạn, và quản lý trạng thái đăng nhập trên client. Tôi cũng hiểu được pattern async job (fire-and-fire + polling) — một pattern phổ biến trong các ứng dụng thực tế khi có tác vụ xử lý lâu.

**Về kiến trúc phần mềm (CĐR2)**: Dù không trực tiếp code backend, tôi đã hiểu được Clean Architecture qua việc đọc code và tài liệu. Tôi biết cách phân tách Domain, Application, Infrastructure và Presentation layer, cũng như nguyên tắc Dependency Rule. Kiến thức này giúp tôi hiểu tại sao code được tổ chức như vậy và dễ dàng tìm đúng endpoint/DTO khi tích hợp.

**Về làm việc nhóm (CĐR4)**: Tôi học được tầm quan trọng của việc giao tiếp rõ ràng trong nhóm phát triển phần mềm. Khi frontend và backend phát triển song song, việc thống nhất API contract (request/response format, error codes) từ sớm giúp tránh xung đột và rework. Tôi cũng nhận ra rằng viết tài liệu không chỉ là nghĩa vụ mà còn là công cụ giúp chính mình hiểu rõ hơn về hệ thống.

**Kế hoạch cải thiện**: Trong tương lai, tôi sẽ đầu tư học sâu hơn một frontend framework hiện đại (React hoặc Vue.js), nâng cao kỹ năng thiết kế UI/UX, và chủ động hơn trong việc đề xuất giải pháp kỹ thuật thay vì chỉ thực thi.

---

## 3. Phụ lục minh chứng

### 3.1. Công việc đã thực hiện

| STT | Công việc | Mô tả chi tiết | Kết quả |
|---|---|---|---|
| 1 | Xây dựng giao diện đăng nhập/đăng ký | Tạo trang login/register với form validation, kết nối API auth | Hoàn thành |
| 2 | Giao diện danh sách thời khóa biểu | Hiển thị danh sách schedule, filter theo trạng thái | Hoàn thành |
| 3 | Tích hợp API xếp lịch | Kết nối POST /api/schedule/solve, implement polling GET status | Hoàn thành |
| 4 | Tích hợp API evaluate-move | Kết nối POST /api/schedule/evaluate-move cho kéo-thả | Hoàn thành |
| 5 | Xử lý JWT trên frontend | Lưu trữ token, auto-refresh, attach Bearer header | Hoàn thành |
| 6 | Hiển thị Conflict Report | Parse và hiển thị danh sách conflict (Hard/Soft) cho admin | Hoàn thành |
| 7 | Viết tài liệu kỹ thuật | Tham gia viết architecture.md, README.md, hướng dẫn API | Hoàn thành |
| 8 | Viết báo cáo đồ án nhóm | Tổng hợp và biên tập nội dung các chương | Hoàn thành |
| 9 | Kiểm thử thủ công | Test luồng login → solve → view result → drag-drop → conflict | Hoàn thành |
| 10 | Kiểm thử API bằng Postman/Swagger | Test tất cả endpoint trước khi tích hợp frontend | Hoàn thành |

### 3.2. Công nghệ sử dụng

| Công nghệ | Mục đích sử dụng |
|---|---|
| HTML/CSS/JavaScript | Xây dựng giao diện frontend |
| Fetch API / Axios | Gọi REST API từ frontend |
| Swagger UI | Test và tham chiếu API documentation |
| Postman | Kiểm thử API thủ công |
| Git/GitHub | Quản lý mã nguồn |
| Markdown | Viết tài liệu kỹ thuật |

### 3.3. API Endpoints đã tích hợp

| Endpoint | Method | Chức năng |
|---|---|---|
| `/api/auth/register` | POST | Đăng ký tài khoản mới |
| `/api/auth/login` | POST | Đăng nhập, nhận JWT token |
| `/api/auth/refresh-token` | POST | Làm mới access token |
| `/api/schedule/solve` | POST | Trigger solve bất đồng bộ |
| `/api/schedule/solve/{id}` | GET | Polling trạng thái solve job |
| `/api/schedule/result/{id}` | GET | Lấy kết quả xếp lịch + conflicts |
| `/api/schedule/evaluate-move` | POST | Đánh giá move kéo-thả |
| `/api/schedule/hover-lesson` | POST | Xem chi tiết lesson |
| `/api/schedule/scenarios/{id}` | POST | Lưu scenario |

### 3.4. Kiểm thử thủ công

| Mã test | Kịch bản | Kết quả |
|---|---|---|
| MT-01 | Đăng nhập với tài khoản hợp lệ → hiển thị dashboard | ✅ Passed |
| MT-02 | Đăng nhập sai mật khẩu → hiển thị thông báo lỗi | ✅ Passed |
| MT-03 | Trigger solve → polling status → hiển thị kết quả | ✅ Passed |
| MT-04 | Solve job running → hiển thị progress (phase, iteration) | ✅ Passed |
| MT-05 | Xem conflict report → phân biệt Hard/Soft level | ✅ Passed |
| MT-06 | Kéo thả lesson → hiển thị score delta và new conflicts | ✅ Passed |
| MT-07 | Access token hết hạn → auto refresh → tiếp tục request | ✅ Passed |
| MT-08 | Refresh token hết hạn → redirect về trang login | ✅ Passed |

---

*Hà Nội, tháng 6 năm 2026*

*Sinh viên thực hiện*

**Dương Văn Quang**
