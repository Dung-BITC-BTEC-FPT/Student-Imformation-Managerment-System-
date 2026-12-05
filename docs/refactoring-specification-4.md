# SOFTWARE REFACTORING SPECIFICATION 4.0
# STUDENT INFORMATION MANAGEMENT SYSTEM

## Task-Oriented Academic Workspace & User Experience Refinement

---

# 1. Thông tin dự án

| Thuộc tính | Nội dung |
|---|---|
| Project Name | Student Information Management System |
| Project Abbreviation | SIMS |
| Document Version | 4.0 |
| Baseline Source Code | SIMS.0(3).zip |
| Previous Specification | Final Refinement Specification 3.0 |
| Development Direction | Task-Oriented Academic Workspace |
| Refactoring Type | Business Workflow and User Experience Refinement |
| Programming Language | C# |
| Runtime | .NET 10 |
| Framework | ASP.NET Core MVC |
| Academic Data Storage | CSV |
| Identity Database | SQL Server |
| Authentication | ASP.NET Core Identity |
| Testing Framework | xUnit |
| User Roles | Administrator, Faculty, Student |
| Implementation Phases | UX01–UX05 |
| Target Status | Final Acceptance and Code Freeze |

Tài liệu này chỉ áp dụng cho bản SIMS.0(3).zip mới nhất, không sử dụng mã nguồn của những hệ thống SIMS trước đây.

Tài liệu kế thừa các yêu cầu kỹ thuật, bảo mật, dữ liệu và kiểm thử của Software Refactoring Specification 2.0 và Final Refinement Specification 3.0.

Những quyết định về tổ chức giao diện, Sidebar và quy trình sử dụng trong tài liệu này thay thế các quyết định tương ứng của hai bản đặc tả trước.

# 2. Giới thiệu và mục tiêu cải tiến

## 2.1. Bối cảnh

Hệ thống SIMS đã trải qua nhiều đợt phát triển và refactor nhằm đáp ứng các yêu cầu của Unit 20 – Applied Programming and Design Principles.

Các đợt cải tiến trước đã giải quyết được những vấn đề quan trọng:

- Phân biệt Class và Class Section.
- Hỗ trợ một lớp học nhiều môn.
- Quản lý sinh viên tại Class.
- Tách Academic Terms khỏi Classes.
- Tách chức năng quản lý thời khóa biểu.
- Sử dụng Dropdown và Student Picker.
- Bổ sung dữ liệu CSV mẫu.
- Phân tách các Repository theo trách nhiệm.
- Hoàn thiện cơ chế kiểm tra tính toàn vẹn dữ liệu.
- Cải thiện bảo mật và kiểm thử tự động.

Tuy nhiên, việc tổ chức giao diện dựa quá nhiều vào cấu trúc module kỹ thuật khiến người dùng mới gặp khó khăn khi sử dụng.

Hệ thống có đủ chức năng nhưng chưa tạo thành những quy trình nghiệp vụ dễ hiểu và liền mạch.

## 2.2. Vấn đề cần giải quyết

Người dùng phải tự hiểu:

- Academic Program khác Course như thế nào.
- Class khác Class Section như thế nào.
- Cần tạo kỳ học trước hay tạo lớp trước.
- Thêm sinh viên ở đâu.
- Tổ chức môn học ở đâu.
- Phân công giảng viên ở đâu.
- Tạo lịch học ở đâu.
- Sau khi hoàn thành một thao tác thì cần thực hiện thao tác nào tiếp theo.

Việc yêu cầu người dùng hiểu toàn bộ mối quan hệ dữ liệu trước khi sử dụng là không phù hợp với mục tiêu Usability.

## 2.3. Mục tiêu cải tiến

- Giảm độ phức tạp của quy trình sử dụng.
- Giảm số lần chuyển trang không cần thiết.
- Giảm việc lựa chọn lại cùng một thông tin.
- Cung cấp hướng dẫn theo từng bước nghiệp vụ.
- Tổ chức các chức năng theo mục đích sử dụng.
- Đơn giản hóa thuật ngữ trên giao diện.
- Giúp người dùng nhận biết công việc chưa hoàn thành.
- Tạo một không gian quản lý lớp học thống nhất.
- Giữ nguyên kiến trúc backend đã refactor.
- Không bổ sung nghiệp vụ ngoài phạm vi Assignment.
- Hoàn thành nghiệm thu về chức năng, bảo mật, hiệu năng và trải nghiệm sử dụng.

# 3. Đánh giá mã nguồn nền tảng

## 3.1. Baseline kiểm thử

Báo cáo kiểm thử mới nhất:

`Sims.Tests/TestResults/sims-faculty-directory.trx`

Thời điểm kết thúc: 04/12/2026, 03:01:54, UTC+7.

| Chỉ số | Kết quả |
|---|---:|
| Total Tests | 31 |
| Passed | 31 |
| Failed | 0 |

Đây là kết quả kiểm thử đã lưu trong ZIP, chưa phải kết quả kiểm thử sau khi triển khai tài liệu này.

Các chức năng và hành vi nghiệp vụ đã được kiểm thử phải được bảo toàn.

## 3.2. Các vấn đề cụ thể trong mã nguồn

| Tệp mã nguồn | Vấn đề cần cải thiện |
|---|---|
| Controllers/ClassesController.cs | Sau khi tạo lớp, chuyển về Details nhưng chưa dẫn dắt người dùng thực hiện các bước tiếp theo. |
| Views/Classes/Form.cshtml | Biểu mẫu tạo lớp cần trở thành điểm bắt đầu của quy trình thiết lập lớp. |
| Views/Classes/Details.cshtml | Overview chưa thể hiện đầy đủ tiến độ thiết lập lớp; các tab chưa tạo thành trải nghiệm thống nhất. |
| Controllers/SectionsController.cs | Việc xác định môn được chọn hiện dựa vào FacultyId có giá trị. |
| Views/Sections/Create.cshtml | Người dùng phải lựa chọn Faculty để xác định môn học được tổ chức; sử dụng Skip this course gây khó hiểu. |
| Views/Sections/Index.cshtml | Danh sách thiếu các thông tin trực quan như Class, Faculty và tình trạng xếp lịch. |
| Views/Timetable/CreateSchedule.cshtml | Đã hỗ trợ tạo lịch độc lập nhưng cần liên kết tốt hơn với quy trình thiết lập lớp. |
| Views/Timetable/Index.cshtml | Cần duy trì ngữ cảnh khi truy cập từ Class Workspace. |
| Views/Home/Index.cshtml | Dashboard thiên về thống kê; một số Quick Actions còn sử dụng mô tả nghiệp vụ cũ. |
| Views/Shared/_Layout.cshtml | Nhiều mục điều hướng ở cùng một cấp, chưa phân biệt chức năng thường dùng và cấu hình hệ thống. |
| Controllers/FacultyController.cs | Faculty Directory đã có nhưng cần phân biệt mục đích với User Accounts. |
| Models/ClassModels.cs | Cần bổ sung các ViewModel phục vụ tiến độ và thông tin tổng hợp lớp học. |
| wwwroot/js/site.js | Cần cải thiện việc giữ ngữ cảnh, hướng dẫn thao tác và tương tác biểu mẫu. |

## 3.3. Các thành phần kỹ thuật đã được cải thiện

Program.cs hiện đăng ký các implementation lưu trữ độc lập:

- IAcademicRecords → CsvAcademicRepository.
- ITermRecords → CsvTermRepository.
- IClassRecords → CsvClassRepository.
- ISectionRecords → CsvSectionRepository.
- IScheduleRecords → CsvScheduleRepository.
- IAcademicResults → CsvAcademicResults.

Các thành phần hạ tầng dùng chung như CsvAcademicStore, CsvWriteCoordinator và CsvMigrationService phải được tiếp tục bảo toàn.

Không quay lại mô hình một Repository lớn chịu trách nhiệm cho toàn bộ nghiệp vụ.

# 4. Nguyên tắc thiết kế tổng thể

## 4.1. Task-Oriented Design

Giao diện phải được thiết kế theo công việc người dùng muốn thực hiện.

Ví dụ:

Người dùng muốn mở lớp IT2601.

Hệ thống phải hướng dẫn họ:

1. Tạo thông tin lớp.
2. Thêm sinh viên.
3. Chọn môn học.
4. Phân công giảng viên.
5. Xếp lịch học.

Người dùng không cần biết rằng các thao tác trên được xử lý bởi nhiều Controller, Service, Repository và tệp CSV khác nhau.

## 4.2. Progressive Disclosure

Chỉ hiển thị những thông tin cần thiết cho công việc hiện tại.

Các thông tin kỹ thuật hoặc chức năng ít sử dụng được đặt trong trang chi tiết, nhóm điều hướng thu gọn hoặc Advanced Options khi thực sự cần thiết.

Không hiển thị toàn bộ chức năng cùng lúc trên mọi màn hình.

## 4.3. Single Source of Truth

Mỗi loại dữ liệu nghiệp vụ phải có một nguồn chính thức.

- Hồ sơ sinh viên được quản lý tại Students.
- Hồ sơ lớp và thành viên lớp được quản lý tại Classes.
- Môn học danh mục được quản lý tại Course Catalog.
- Môn và giảng viên của từng lớp được quản lý thông qua Class Section.
- Lịch học được quản lý tại Timetable.
- Tài khoản được quản lý tại User Accounts.
- Kết quả học tập được quản lý thông qua Academic Results.

Một chức năng có thể được truy cập từ nhiều vị trí trên giao diện, nhưng không được có nhiều implementation nghiệp vụ khác nhau.

## 4.4. Context Preservation

Khi người dùng chuyển từ một lớp sang chức năng liên quan, hệ thống phải duy trì các thông tin đã xác định:

- Academic Term.
- Academic Program.
- ClassId.
- SectionId.
- Các bộ lọc phù hợp.
- Trang hoặc tab quay lại.

Không yêu cầu người dùng lựa chọn lại kỳ học, lớp hoặc môn học nếu hệ thống đã xác định được ngữ cảnh.

## 4.5. Separation of Concerns

Việc liên kết nhiều chức năng trên giao diện không đồng nghĩa gộp tất cả logic vào một Controller hoặc Repository.

Phải phân biệt:

- User Experience: quy trình sử dụng thống nhất.
- Business Logic: trách nhiệm nghiệp vụ độc lập.
- Data Access: truy xuất và lưu trữ chuyên biệt.
- Shared Infrastructure: cơ chế dùng chung.

# 5. Phạm vi hệ thống sau cải tiến

## 5.1. Module nghiệp vụ

Giữ nguyên sáu module.

| ID | Module | Trách nhiệm |
|---|---|---|
| M01 | Student Management | Hồ sơ sinh viên. |
| M02 | Course Management | Chương trình đào tạo và danh mục môn học. |
| M03 | Academic Scheduling | Kỳ học, lớp, môn của lớp, giảng viên và thời khóa biểu. |
| M04 | Account Management | Tài khoản, xác thực, phân quyền và danh bạ giảng viên. |
| M05 | Academic Records | Kết quả học tập. |
| M06 | Data Processing | Nhập, xuất và xử lý dữ liệu CSV. |

Class Workspace, Guided Class Setup và Dashboard là các thành phần tổ chức trải nghiệm, không phải module nghiệp vụ mới.

## 5.2. Domain Model

Giữ nguyên các entity hiện có:

- AcademicProgram.
- Student.
- Course.
- Term.
- StudentClass.
- ClassEnrollment.
- Section.
- ClassMeeting.
- AcademicResult.
- SimsUser.

Quy tắc đã chốt:

- Một Class thuộc một Program và một Term.
- Một Class có nhiều sinh viên.
- Một Class có thể học nhiều môn.
- Mỗi Section đại diện cho một môn được tổ chức cho Class.
- Mỗi Section có Faculty phụ trách.
- ClassEnrollment là nguồn thành viên của Class.
- Một sinh viên chỉ thuộc một Class trong cùng Term.
- Không thêm sinh viên riêng tại từng Section.
- Kết quả học tập được xác định theo Student và Section.

Không thay đổi Domain Model chỉ để đơn giản hóa giao diện.

## 5.3. Cấu trúc dữ liệu

Giữ nguyên chín tệp CSV:

```text
programs.csv
students.csv
courses.csv
terms.csv
classes.csv
class-enrollments.csv
sections.csv
meetings.csv
academic-records.csv
```

SQL Server tiếp tục quản lý dữ liệu Identity.

Không bổ sung bảng Workflow, WizardProgress hoặc Notification chỉ để phục vụ việc hướng dẫn sử dụng.

Tiến độ thiết lập lớp được tính trực tiếp từ dữ liệu thực tế.

# 6. Phân bổ các nhóm nghiệp vụ

Hệ thống cần phân biệt rõ bốn nhóm trách nhiệm ở cấp độ trải nghiệm sử dụng.

## 6.1. Master Data – Dữ liệu nền

Bao gồm:

- Academic Programs.
- Course Catalog.
- Academic Terms.

Đây là những dữ liệu được thiết lập trước hoặc cập nhật khi cần thiết.

Không yêu cầu người dùng tạo lại chúng mỗi khi mở lớp.

## 6.2. People Management – Quản lý con người

Bao gồm:

- Students.
- Faculty Directory.
- User Accounts.

Students quản lý hồ sơ sinh viên.

Faculty Directory phục vụ tra cứu giảng viên và thông tin phân công.

User Accounts quản lý quyền truy cập và bảo mật tài khoản.

Không đồng nhất việc quản lý hồ sơ nghiệp vụ với việc quản lý thông tin đăng nhập.

## 6.3. Academic Operations – Vận hành học vụ

Bao gồm:

- Classes.
- Class Subjects and Teaching Assignments.
- Timetable.
- Academic Records.

Đây là nhóm chức năng được sử dụng thường xuyên.

Classes là trung tâm của quy trình tổ chức học tập.

## 6.4. System Administration – Quản trị hệ thống

Bao gồm:

- User Accounts.
- Import Data.
- Export Data.
- Các dữ liệu danh mục ít sử dụng thường xuyên.

User Accounts chỉ có một trang quản lý chính thức, được đặt trong nhóm Administration. People Management có thể cung cấp liên kết ngữ cảnh đến trang này.

Không tạo thêm trang quản lý tài khoản trùng lặp.

# 7. Cấu trúc điều hướng chính thức

## 7.1. Administrator Sidebar

```text
SIMS

WORKSPACE
    Dashboard

PEOPLE
    Students
    Faculty

ACADEMIC MANAGEMENT
    Academic Terms
    Classes
    Timetable
    Academic Records

ADMINISTRATION
    Academic Programs
    Course Catalog
    User Accounts
    Import / Export

ACCOUNT
    Account Settings
    Sign Out
```

Nhóm Administration có khả năng mở và thu gọn.

Có bảy mục nghiệp vụ chính thường xuyên hiển thị và bốn mục trong nhóm Administration.

Import / Export là một điểm điều hướng chung dẫn đến hai trang nghiệp vụ độc lập.

## 7.2. Xử lý Class Sections

Class Sections không còn là mục Sidebar cấp cao.

Người dùng truy cập thông qua:

- Classes → Class Workspace → Subjects.
- Guided Class Setup → Assign Subjects & Teachers.
- Các liên kết ngữ cảnh phù hợp từ Timetable.
- Liên kết View All Teaching Assignments khi cần tra cứu toàn bộ.

Giữ nguyên SectionsController, Section Repository và các View cần thiết.

Không xóa chức năng quản lý Section.

## 7.3. Faculty Sidebar

```text
SIMS

WORKSPACE
    Dashboard

TEACHING
    My Classes
    My Students
    My Timetable
    Student Results

ACCOUNT
    Account Settings
    Sign Out
```

Giữ nguyên năm mục nghiệp vụ.

## 7.4. Student Sidebar

```text
SIMS

WORKSPACE
    Dashboard

MY LEARNING
    My Class
    My Courses
    My Timetable
    My Results

PERSONAL
    My Profile

ACCOUNT
    Account Settings
    Sign Out
```

Giữ nguyên sáu mục nghiệp vụ.

## 7.5. Quy tắc điều hướng

- Khi truy cập trang quản lý môn của lớp, Classes được đánh dấu là mục đang hoạt động.
- Khi truy cập trang Import hoặc Export, Administration được mở và Import / Export được đánh dấu phù hợp.
- Khi truy cập Course Catalog hoặc Academic Programs, nhóm Administration tự động mở.
- Giữ trạng thái thu gọn Sidebar hiện có.
- Không làm mất ngữ cảnh khi quay lại trang trước.
- Không tạo nhiều mục Sidebar dẫn đến cùng một trang mà không có mục đích rõ ràng.
- Sidebar chỉ hiển thị các chức năng phù hợp với vai trò.
- Backend vẫn thực hiện kiểm tra Authorization độc lập.

# 8. Chuẩn hóa thuật ngữ trên giao diện

Toàn bộ giao diện tiếp tục sử dụng tiếng Anh.

Các thuật ngữ cần thống nhất:

| Thuật ngữ kỹ thuật | Tên hiển thị đề xuất |
|---|---|
| Academic Program | Academic Program |
| Course | Course |
| Course Management | Course Catalog |
| Class | Class |
| Class Section | Class Subject |
| Section Management | Subjects & Teachers |
| Organize Class Sections | Assign Subjects & Teachers |
| Section Roster | Class Students |
| Section Code | Subject Assignment Code |
| Create Selected Sections | Save Subject Assignments |
| Class Meeting | Lesson |
| Weekly Meeting | Weekly Lesson |
| Academic Results – Faculty | Student Results |
| Academic Results – Student | My Results |
| Faculty Directory | Faculty |
| Account Management | User Accounts |

Class Subject là tên giao diện của Class Section, không phải một entity mới.

Course Catalog là danh mục môn học chung. Subjects & Teachers là các môn được tổ chức cụ thể cho một lớp.

Các tên class, route, interface và CSV hiện hành không bắt buộc phải đổi theo tên hiển thị.

Không thay đổi tên kỹ thuật nếu việc thay đổi có nguy cơ gây hồi quy không cần thiết.

# 9. Administrator Dashboard – Task-Oriented Dashboard

## 9.1. Mục đích

Dashboard phải giúp Administrator nhanh chóng xác định:

- Công việc nào cần bắt đầu.
- Công việc nào đang thực hiện.
- Công việc nào chưa hoàn thành.
- Những lịch học nào sắp diễn ra.

## 9.2. Bố cục mục tiêu

Dashboard được tổ chức thành:

1. Page Header.
2. Academic Term Context.
3. Quick Actions.
4. Needs Attention.
5. Academic Overview.
6. Upcoming Lessons.

## 9.3. Quick Actions

| Thao tác | Điều hướng |
|---|---|
| Register Student | Student Registration. |
| Create Class | Guided Class Setup. |
| Create Schedule | Timetable CreateSchedule. |
| Create User Account | User Accounts Create. |

Thay thế các mô tả Quick Actions cũ không còn phù hợp với mô hình Class-centric.

Create Class phải là một thao tác nổi bật vì đây là điểm bắt đầu của quá trình tổ chức học tập.

## 9.4. Needs Attention

Hiển thị các công việc chưa hoàn thành dựa trên dữ liệu thực tế.

| Trạng thái | Thông báo |
|---|---|
| Class chưa có sinh viên | This class has no students. |
| Class chưa có môn học | Assign subjects and teachers. |
| Có môn chưa được xếp lịch | One or more subjects need a schedule. |
| Faculty phụ trách không còn hoạt động | Review assigned teacher. |
| Sinh viên đủ điều kiện nhưng chưa được phân lớp trong kỳ đang chọn | Students without a class. |

Mỗi thông báo cung cấp liên kết trực tiếp đến nơi giải quyết.

Chỉ hiển thị các thông tin phù hợp với kỳ học đang chọn.

Không đánh dấu toàn bộ sinh viên lịch sử hoặc sinh viên thuộc kỳ khác là chưa được phân lớp.

Không xây dựng Notification Center hoặc hệ thống thông báo lưu trữ riêng.

## 9.5. Academic Overview

Giữ các thống kê hữu ích:

- Total Students.
- Faculty.
- Classes.
- Courses.
- User Accounts.

Có thể giữ số lượng Class Subjects nếu thực sự hữu ích, nhưng không ưu tiên hiển thị thuật ngữ kỹ thuật.

Các số liệu phải được truy xuất từ dữ liệu hiện tại.

Không hard-code dữ liệu thống kê.

## 9.6. Empty State

Khi hệ thống chưa có dữ liệu cần thiết, Dashboard hiển thị hướng dẫn thiết lập ban đầu.

Ví dụ:

"Create an academic program before adding courses and classes."

"Create an academic term before setting up a class."

"Register students and create faculty accounts to prepare your academic operations."

Các liên kết phải đưa người dùng đến đúng chức năng cần thực hiện.

# 10. Guided Class Setup

## 10.1. Mục đích

Guided Class Setup là quy trình hướng dẫn Administrator tạo và thiết lập một lớp học từ đầu đến cuối.

Đây là cải tiến trọng tâm của phiên bản 4.0.

Quy trình gồm bốn bước:

```text
STEP 1 — Class Information
          ↓
STEP 2 — Add Students
          ↓
STEP 3 — Subjects & Teachers
          ↓
STEP 4 — Arrange Timetable
          ↓
CLASS WORKSPACE
```

## 10.2. Kiến trúc triển khai

Không xây dựng một Wizard Controller chứa toàn bộ logic của bốn nghiệp vụ.

Tái sử dụng:

| Bước | Nghiệp vụ xử lý |
|---|---|
| Step 1 | ClassesController và Class Management. |
| Step 2 | ClassesController và Class Enrollment. |
| Step 3 | SectionsController và Section Management. |
| Step 4 | TimetableController và Schedule Management. |

Các trang được liên kết bằng ClassId và ngữ cảnh thiết lập lớp.

Sử dụng thành phần Step Indicator dùng chung để tạo cảm giác đây là một quy trình liên tục.

## 10.3. Cơ chế lưu

Hệ thống sử dụng cơ chế lưu tiến độ sau từng bước thành công.

Không lưu toàn bộ bốn bước dưới dạng một giao dịch lớn.

Không yêu cầu người dùng hoàn thành toàn bộ quy trình trong một lần truy cập.

Sau khi tạo thông tin lớp thành công, Class được lưu vào CSV.

Sau đó, sinh viên, môn học và lịch học được bổ sung thông qua các nghiệp vụ tương ứng.

Nếu người dùng thoát khỏi quy trình, những dữ liệu đã lưu thành công được bảo toàn.

Khi quay lại lớp, hệ thống xác định bước chưa hoàn thành dựa trên dữ liệu thực tế.

Thông tin chưa lưu tại bước hiện tại không được xem là đã hoàn thành.

## 10.4. Step 1 – Class Information

Biểu mẫu:

| Trường | Phương thức nhập |
|---|---|
| Class Code | Text Input. |
| Class Name | Text Input. |
| Academic Program | Dropdown. |
| Academic Term | Dropdown. |

Nếu chỉ có một kỳ học hợp lệ hoặc người dùng truy cập từ Term Details, hệ thống có thể điền sẵn kỳ học.

Không tự ý chọn sai kỳ học khi tồn tại nhiều kỳ có khả năng áp dụng.

Các nút:

- Cancel.
- Save & Continue.
- Save & Exit.

Save & Continue lưu Class và chuyển sang Add Students.

Save & Exit lưu Class và chuyển về Class Workspace.

Nếu Class chưa có sinh viên, hệ thống hiển thị trạng thái chưa hoàn thành thiết lập thay vì xem đây là lỗi toàn bộ quy trình.

## 10.5. Step 2 – Add Students

Hệ thống đã biết Program và Term của Class.

Không yêu cầu chọn lại.

Hiển thị:

- Class Code.
- Class Name.
- Academic Program.
- Academic Term.
- Current Student Count.
- Eligible Student Picker.
- Selected Students.

Student Picker hỗ trợ:

- Tìm kiếm theo Student ID hoặc tên.
- Phân trang từ server.
- Multi-select.
- Select All Visible Students.
- Clear Selection.
- Số lượng đã chọn.
- Danh sách đã chọn.
- Duy trì lựa chọn khi chuyển trang.

Chỉ hiển thị sinh viên đủ điều kiện:

- Đang hoạt động.
- Thuộc Program của Class.
- Chưa thuộc Class khác trong cùng Term.
- Đáp ứng các quy tắc nghiệp vụ hiện hành.

Các nút:

- Back.
- Save & Continue.
- Add Later.
- Save & Exit.

Add Later cho phép tiếp tục tổ chức môn học khi Class chưa có sinh viên.

Class chưa có sinh viên vẫn được nhận diện là chưa hoàn tất thiết lập.

Backend tiếp tục thực hiện tất cả validation trước khi lưu.

Không bỏ qua kiểm tra xung đột lịch khi thêm sinh viên vào Class đã có lịch học.

## 10.6. Step 3 – Subjects & Teachers

Đây là bước tổ chức các môn học của Class và phân công giảng viên.

Hệ thống tự xác định:

- ClassId.
- Academic Program.
- Academic Term.

Không yêu cầu người dùng lựa chọn lại những dữ liệu này.

Danh sách hiển thị các Course hợp lệ thuộc Program của Class.

### Cấu trúc giao diện

| Select | Subject | Assigned Teacher |
|---|---|---|
| Checkbox | Programming | Faculty Dropdown |
| Checkbox | Database Design | Faculty Dropdown |
| Checkbox | Web Development | Faculty Dropdown |

Khi người dùng chọn một môn:

- Hiển thị hoặc kích hoạt Faculty Dropdown.
- Hiển thị mã môn và tên môn.
- Yêu cầu chọn một Faculty hợp lệ.
- Hiển thị Subject Assignment Code nếu cần.

Không sử dụng việc lựa chọn Faculty làm điều kiện ngầm xác định môn được chọn.

Loại bỏ cách diễn đạt Skip this course khỏi Faculty Dropdown.

### Subject Assignment Code

Hệ thống có thể đề xuất mã mặc định dựa trên Class Code và Course Code.

Ví dụ:

```text
IT2601-PROG
IT2601-DB
IT2601-WEB
```

Mã đề xuất phải đáp ứng độ dài, định dạng và quy tắc duy nhất hiện có.

Nếu mã vượt giới hạn hoặc bị trùng, hệ thống yêu cầu chỉnh sửa hoặc tạo đề xuất hợp lệ khác.

Không thay đổi quy tắc định danh Section ngoài phạm vi cần thiết.

### Quy tắc xử lý

- Môn đã được tổ chức cho lớp phải được hiển thị rõ.
- Không tạo trùng môn trong cùng Class.
- Không chọn Course không phù hợp Program.
- Không chọn Course đã đóng cho phân công mới.
- Faculty phải tồn tại, đúng vai trò và đang hoạt động.
- Chỉ tạo các Section được người dùng chọn.
- Không tạo Section thiếu Faculty.
- Duy trì lựa chọn khi validation thất bại.

Cần cập nhật SectionChoice hoặc ViewModel tương ứng để biểu diễn lựa chọn môn học một cách tường minh.

Không lưu trạng thái lựa chọn checkbox vào CSV.

### Các nút

- Back.
- Save & Continue.
- Save & Exit.
- Assign Later.

Khi đã lưu các môn hợp lệ, chuyển sang bước xếp lịch.

Nếu quay lại bước này, những môn đã tồn tại được hiển thị cùng Faculty đã phân công. Không thực hiện tạo lại bản ghi.

Việc thay đổi Faculty của môn đã tồn tại phải sử dụng chức năng cập nhật Section hiện có.

## 10.7. Step 4 – Arrange Timetable

Hiển thị danh sách các môn đã được tổ chức cho lớp.

Ví dụ:

| Subject | Teacher | Scheduled Lessons | Action |
|---|---|---:|---|
| Programming | Faculty A | 2 | Manage Schedule |
| Database Design | Faculty B | 1 | Manage Schedule |
| Web Development | Faculty C | 0 | Add Schedule |

Người dùng chọn Add Schedule hoặc Manage Schedule để chuyển đến chức năng Timetable độc lập.

Các thông tin Term, Class và Section được truyền sẵn.

Biểu mẫu chỉ yêu cầu người dùng lựa chọn:

- Day of Week.
- Start Time.
- End Time.
- Room.

Course và Faculty được lấy tự động từ Section.

Sau khi lưu lịch thành công, hệ thống cho phép quay về bước Arrange Timetable hoặc Class Workspace.

Không bắt buộc tạo một lịch duy nhất cho mỗi môn. Một môn vẫn có thể có nhiều buổi học.

### Tiêu chí hoàn thành bước

Tất cả môn đang được tổ chức cho Class có ít nhất một lịch học hợp lệ.

Đây là chỉ số hoàn thành thiết lập lịch, không phải khẳng định đã đủ toàn bộ số buổi học hoặc thời lượng của môn.

Các nút:

- Back.
- Add Schedule.
- Finish Setup.
- Complete Later.

Không tạo lại thuật toán lưu lịch trong Guided Class Setup.

## 10.8. Tiếp tục quy trình sau khi thoát

Khi Administrator mở lại một Class chưa hoàn thành:

- Nếu chưa có sinh viên, đề xuất Add Students.
- Nếu chưa có môn học, đề xuất Assign Subjects & Teachers.
- Nếu có môn chưa có lịch, đề xuất Arrange Timetable.
- Nếu có Faculty không còn hoạt động, đề xuất Review Teacher Assignment.

Không cần lưu số bước cố định vào database.

Hệ thống tính toán trạng thái dựa trên các quan hệ hiện có.

Việc quay lại bước trước không được tạo trùng dữ liệu hoặc hoàn tác ngầm những thay đổi đã lưu.

# 11. Class Workspace

## 11.1. Mục đích

Class Workspace thay thế cách trình bày Class Details hiện tại bằng một không gian quản lý lớp thống nhất.

Đây là điểm truy cập chính để Administrator xem và quản lý mọi thông tin liên quan đến một lớp.

## 11.2. Class Directory

Trang Classes hiển thị:

| Cột | Nội dung |
|---|---|
| Class | Mã và tên lớp. |
| Program | Chương trình đào tạo. |
| Academic Term | Kỳ học. |
| Students | Số sinh viên. |
| Subjects | Số môn được tổ chức. |
| Setup Progress | Tiến độ thiết lập. |
| Action | Open Workspace. |

Bộ lọc:

- Academic Term.
- Academic Program.
- Setup Progress nếu truy vấn phù hợp.
- Search theo Class Code hoặc Class Name.

Không sử dụng các trạng thái cố định được ghi thủ công vào CSV.

## 11.3. Workspace Header

Hiển thị:

- Class Name.
- Class Code.
- Academic Program.
- Academic Term.
- Setup Status.

Các chỉ số:

- Total Students.
- Assigned Subjects.
- Assigned Teachers.
- Scheduled Subjects.

Assigned Teachers được tính theo số Faculty duy nhất.

Scheduled Subjects được tính theo số Section có ít nhất một Meeting.

## 11.4. Workspace Tabs

```text
Overview | Students | Subjects & Teachers | Timetable
```

Có thể giữ các route hoặc tab key nội bộ hiện hành như `sections` và `schedule` để bảo toàn tương thích.

Chỉ thay đổi tên hiển thị phù hợp với người dùng.

## 11.5. Overview

Hiển thị tiến độ:

| Công việc | Điều kiện hoàn thành |
|---|---|
| Class Information | Class có Program và Term hợp lệ. |
| Add Students | Class có ít nhất một sinh viên. |
| Assign Subjects & Teachers | Có ít nhất một Section với Faculty hợp lệ. |
| Arrange Timetable | Tất cả Section có ít nhất một Meeting hợp lệ. |

Nếu Faculty được phân công đã bị vô hiệu hóa, hiển thị cảnh báo cần kiểm tra thay vì đánh dấu toàn bộ quy trình hoàn tất.

Các trạng thái đề xuất:

- Setup incomplete.
- Setup complete.
- Needs review.

Setup complete chỉ thể hiện đã có đủ dữ liệu tối thiểu theo checklist.

Không đồng nghĩa Class đã hoàn thành mọi hoạt động giảng dạy.

Overview phải cung cấp nút Continue Setup dẫn đến công việc chưa hoàn thành phù hợp.

Không bổ sung trường Status mới vào Class CSV chỉ để hiển thị các trạng thái trên.

## 11.6. Students Tab

Hiển thị:

- Student ID.
- Full Name.
- Academic Program.
- Student Status.
- Row Actions.

Thao tác:

- Add Students.
- Search.
- Pagination.
- Remove Student.
- View Student Profile.

Remove Student phải tiếp tục bảo vệ Academic Results và các dữ liệu lịch sử liên quan.

Không tạo một cơ chế thêm sinh viên mới trong Section Details.

## 11.7. Subjects & Teachers Tab

Hiển thị:

| Subject | Assigned Teacher | Students | Lessons | Action |
|---|---|---:|---:|---|
| Programming | Faculty A | 20 | 2 | Manage |
| Database Design | Faculty B | 20 | 1 | Manage |
| Web Development | Faculty C | 20 | 0 | Add Schedule |

Thao tác:

- Assign Subjects & Teachers.
- View Subject Details.
- Change Teacher.
- Manage Schedule.
- Remove Subject khi đáp ứng điều kiện xóa.

Các thao tác được điều hướng đến SectionsController hoặc TimetableController tương ứng.

Không sao chép logic tạo, sửa và xóa Section vào ClassesController.

## 11.8. Timetable Tab

Hiển thị thời khóa biểu của Class.

Cung cấp:

- Week View hoặc danh sách lịch tóm tắt.
- Môn học.
- Faculty.
- Day.
- Start Time.
- End Time.
- Room.

Thao tác:

- Create Schedule.
- Manage Schedule.
- Open Full Timetable.

Các thao tác thay đổi lịch được chuyển đến TimetableController.

Class Workspace không tự thực hiện việc ghi Meeting.

## 11.9. Secondary Actions

Các chức năng ít sử dụng như:

- Edit Class Information.
- Delete Class.

được đặt trong khu vực Secondary Actions hoặc menu thao tác phù hợp.

Không để các thao tác nguy hiểm cạnh nút Continue Setup theo cách dễ nhấn nhầm.

Giữ nguyên các điều kiện xóa dữ liệu hiện có.

# 12. Academic Terms

Academic Terms tiếp tục là một trang độc lập theo yêu cầu giảng viên.

Chức năng:

- Create Term.
- View Terms.
- Edit Term.
- Delete Term khi hợp lệ.

Trang Term Details hiển thị:

- Term Information.
- Number of Classes.
- Number of Students trong phạm vi kỳ.
- Number of Class Subjects.
- Schedule Summary.

Contextual Actions:

- Create Class in This Term.
- View Classes.
- View Timetable.

Khi nhấn Create Class in This Term, Guided Class Setup được mở với Term đã được điền sẵn.

Academic Terms không chịu trách nhiệm trực tiếp thêm sinh viên, phân công giảng viên hoặc ghi lịch học.

# 13. Class Subjects and Teaching Assignments

## 13.1. Trách nhiệm

Section Management tiếp tục là một nhóm nghiệp vụ độc lập.

Chịu trách nhiệm:

- Tổ chức Course cho Class.
- Quản lý Subject Assignment Code.
- Phân công Faculty.
- Thay đổi Faculty.
- Quản lý quan hệ Section.
- Bảo vệ dữ liệu liên quan khi xóa.

## 13.2. Global Teaching Assignment Directory

Trang Sections Index hiện có được duy trì dưới tên Teaching Assignments.

Trang này hữu ích khi Administrator cần tra cứu nhiều lớp cùng lúc.

Cải thiện danh sách:

| Class | Subject | Assigned Teacher | Students | Schedule | Action |
|---|---|---|---:|---|---|

Các bộ lọc:

- Academic Term.
- Class.
- Search theo môn hoặc mã phân công.
- Faculty nếu có nhu cầu tra cứu.

Không cần đặt trang này thành Sidebar cấp cao.

Có thể cung cấp liên kết View All Teaching Assignments tại Classes.

## 13.3. Subject Details

Hiển thị:

- Class Information.
- Course Information.
- Assigned Faculty.
- Class Student Count.
- Schedule Summary.
- Academic Result Summary.

Thao tác:

- Change Teacher.
- Edit Assignment Code.
- Manage Schedule.
- View Class Workspace.
- Delete Subject Assignment khi hợp lệ.

Không thêm hoặc loại sinh viên tại Subject Details.

Roster được xác định từ Class Enrollment.

# 14. Timetable Management

## 14.1. Trách nhiệm

Timetable tiếp tục là chức năng quản lý lịch học độc lập.

Không chuyển toàn bộ thao tác tạo lịch vào ClassesController hoặc SectionsController.

## 14.2. Hai cách truy cập

### Global Access

Administrator truy cập từ Sidebar:

```text
Timetable → Create Schedule
```

Người dùng lựa chọn Term, Class và Subject.

### Contextual Access

Administrator truy cập từ Class Workspace:

```text
Classes → IT2601 → Subjects & Teachers → Add Schedule
```

Hệ thống điền sẵn Term, Class và Subject.

Cả hai cách truy cập sử dụng chung chức năng CreateSchedule hiện có.

## 14.3. Create Schedule Form

| Trường | Cách xử lý |
|---|---|
| Academic Term | Dropdown hoặc giá trị đã điền sẵn. |
| Class | Dropdown hoặc giá trị đã điền sẵn. |
| Subject | Dropdown theo Class. |
| Teacher | Tự động xác định. |
| Day of Week | Dropdown. |
| Start Time | Time Picker. |
| End Time | Time Picker. |
| Room | Dropdown. |

Trong ngữ cảnh thiết lập lớp, các thông tin đã xác định được hiển thị rõ ràng và không yêu cầu nhập lại.

Không tin tưởng ClassId hoặc SectionId chỉ vì chúng được truyền từ giao diện.

Backend phải xác minh lại toàn bộ quan hệ.

## 14.4. Xử lý sau khi lưu

Nếu tạo lịch từ Global Timetable:

- Quay về Timetable.
- Giữ bộ lọc và chế độ xem phù hợp.

Nếu tạo lịch từ Guided Class Setup:

- Quay lại bước Arrange Timetable.
- Cập nhật trạng thái lịch của môn vừa được tạo.

Nếu tạo lịch từ Class Workspace:

- Quay về tab Timetable hoặc Subjects & Teachers phù hợp.

Chỉ sử dụng các return context được xác định và kiểm tra ở server.

Không chấp nhận URL chuyển hướng tùy ý từ người dùng.

## 14.5. Thông báo xung đột

Thông báo lỗi phải giúp người dùng hiểu được vấn đề và cách xử lý.

Ví dụ minh họa:

"This lesson conflicts with Database Design for class IT2601 on Monday, 08:00–10:00."

"Room A is already occupied during the selected time."

"The assigned teacher has another lesson at this time."

Nếu thông tin được phép hiển thị cho Administrator, có thể cung cấp Class, Subject và khung giờ xung đột.

Không tự động chọn lịch thay người dùng.

Không xây dựng thuật toán xếp lịch tự động.

Tiếp tục sử dụng ScheduleConflictValidator hiện hành và bảo toàn tất cả quy tắc kiểm tra lịch.

# 15. Student Management

## 15.1. Trách nhiệm

Students chỉ quản lý hồ sơ sinh viên.

Chức năng:

- Register Student.
- View Students.
- Search and Filter.
- Edit Student.
- Manage Student Status.
- Delete Student khi hợp lệ.
- View Student Details.

## 15.2. Student Details

Bố cục:

```text
Overview | Academic Information | Classes | Results
```

Có thể dùng các khu vực thông tin thay cho Tabs nếu nội dung không đủ lớn.

Overview:

- Student ID.
- Name.
- Email.
- Birth Date.
- Student Status.

Academic Information:

- Academic Program.
- Linked Account.
- Academic Record Information.

Classes:

- Class hiện tại theo kỳ đã chọn.
- Các Class lịch sử.
- Assigned Subjects.

Results:

- Kết quả học tập.

## 15.3. Contextual Actions

- Add to Class.
- Open Class Workspace.
- Create Linked Account.
- View Academic Records.

Add to Class dẫn đến danh sách Class hợp lệ đã được lọc theo Program của sinh viên.

Không tạo lại Student–Course Assignment độc lập.

Việc thêm sinh viên phải sử dụng Class Enrollment.

# 16. Faculty Directory

Faculty Directory được giữ lại từ SIMS.0(3).

## 16.1. Mục đích

Tra cứu giảng viên và thông tin giảng dạy.

Không quản lý mật khẩu hoặc bảo mật tài khoản tại đây.

## 16.2. Thông tin hiển thị

- Faculty Name.
- Email.
- Account Status.
- Assigned Classes.
- Assigned Subjects.
- Academic Programs được suy ra từ phân công thực tế.

Không tạo thông tin Program của Faculty nếu chưa có dữ liệu chứng minh quan hệ đó.

## 16.3. Contextual Actions

- View Teaching Assignments.
- View Teaching Timetable.
- Manage User Account.

Việc tạo Faculty mới có thể sử dụng nút Add Faculty dẫn đến User Accounts với Role Faculty được điền sẵn.

Không xây dựng một biểu mẫu tạo Faculty Account thứ hai.

Không bổ sung Faculty Profile CSV hoặc bảng hồ sơ giảng viên độc lập.

# 17. Course Catalog và Academic Programs

## 17.1. Academic Programs

Quản lý chương trình đào tạo.

Giữ các chức năng hiện có:

- Create.
- View.
- Edit.
- Manage Status.
- Delete khi hợp lệ.

Program Details có thể cung cấp các liên kết:

- View Courses.
- View Students.
- View Classes.

Không đưa trực tiếp toàn bộ chức năng quản lý các entity khác vào Program Details.

## 17.2. Course Catalog

Đây là danh mục môn học dùng chung.

Chức năng:

- Create Course.
- View Courses.
- Edit Course.
- Open/Close Course.
- Search and Filter.
- Delete khi hợp lệ.

Course Catalog không phải nơi phân công môn học cho từng lớp.

Course Details có thể hiển thị các lớp đang tổ chức môn đó, nhưng các thao tác phân công vẫn thuộc Section Management.

## 17.3. Hỗ trợ khi thiếu dữ liệu

Nếu Administrator tạo Class nhưng chưa có Academic Program hoặc Term, biểu mẫu phải hướng dẫn đến đúng trang tạo dữ liệu.

Nếu Class chưa có Course hợp lệ, Step Subjects & Teachers cung cấp liên kết Course Catalog.

Khi quay lại quy trình thiết lập lớp, giữ ClassId và ngữ cảnh đã có.

Không xây dựng biểu mẫu CRUD đầy đủ của các dữ liệu danh mục ngay bên trong Wizard.

# 18. User Accounts

User Accounts là nơi duy nhất thực hiện các chức năng quản lý tài khoản.

Giữ nguyên:

- Create Student Account.
- Create Faculty Account.
- Bulk Account Creation.
- Link Student Account.
- Reset Password.
- Change Password.
- Activate/Deactivate Account.
- Session Revocation.
- First Login Password Change.
- Delete Account theo điều kiện hiện hành.

Cải thiện giao diện:

- Phân nhóm theo Role.
- Hiển thị rõ trạng thái tài khoản.
- Hiển thị hồ sơ liên kết.
- Cho phép truy cập từ Students và Faculty Directory với ngữ cảnh điền sẵn.
- Thông báo rõ các bước tiếp theo sau khi tạo tài khoản.

Không yêu cầu Administrator ghi nhớ Student ID để nhập thủ công.

Tiếp tục sử dụng Student Picker.

Không thay đổi chính sách bảo mật hiện có chỉ vì mục tiêu giảm số bước thao tác.

# 19. Academic Records

Administrator tiếp tục có quyền tra cứu kết quả học tập.

Trang Academic Records nên cung cấp:

- Academic Term.
- Class.
- Subject.
- Student.
- Result.

Các bộ lọc phụ thuộc theo quan hệ:

```text
Term → Class → Subject → Student
```

Giữ khả năng tìm kiếm và phân trang hiện có.

Administrator không có quyền nhập thay Faculty.

Kết quả giữ nguyên Pass và Fail.

Sinh viên chưa có bản ghi kết quả được hiển thị là Not Recorded hoặc Not Graded.

Không xem sinh viên chưa có kết quả là Fail.

Không bổ sung GPA hoặc quy trình phê duyệt điểm.

# 20. Import / Export Workspace

## 20.1. Tổ chức giao diện

Gộp một mục Sidebar là Import / Export.

Bên trong sử dụng hai tab hoặc hai liên kết điều hướng:

```text
Import Data | Export Data
```

Giữ nguyên hai Controller và trách nhiệm backend hiện có.

## 20.2. Import Data

Quy trình:

1. Download Template.
2. Upload CSV.
3. Validate Data.
4. Preview Results.
5. Confirm Import.
6. View Import Summary.

Hiển thị rõ:

- Total Rows.
- Valid Rows.
- Invalid Rows.
- Duplicate Rows.
- Imported Records.
- Failed Records.

Kết quả và số lượng phải phản ánh dữ liệu thực tế.

Không tự động tạo tài khoản khi nhập sinh viên.

## 20.3. Export Data

Người dùng lựa chọn loại dữ liệu:

- Students CSV.
- Courses CSV.

Hiển thị mô tả ngắn gọn trước khi xuất.

Giữ nguyên các kiểm tra quyền truy cập và CSV Formula Injection Protection.

Không bổ sung Excel hoặc PDF Export.

# 21. Faculty Portal

## 21.1. Dashboard

Cải thiện theo mục đích giảng dạy.

Hiển thị:

- My Assigned Classes.
- My Subjects.
- Upcoming Lessons.
- Student Results Summary.

Quick Actions:

- View My Classes.
- Open My Timetable.
- Record Student Results.

Không đếm trùng một sinh viên khi Faculty phụ trách nhiều môn của cùng Class.

## 21.2. My Classes

Danh sách các lớp mà Faculty có phân công giảng dạy.

Hiển thị:

| Class | My Subjects | Students | Upcoming Lessons |
|---|---|---:|---|

Khi mở một lớp, Faculty chỉ được xem các Subject mình phụ trách.

Không được truy cập kết quả học tập của các môn do giảng viên khác phụ trách chỉ vì cùng một Class.

Các liên kết:

- View Students.
- View My Schedule.
- Record Results.

## 21.3. My Students

Tra cứu sinh viên thuộc phạm vi giảng dạy.

Bộ lọc:

- Academic Term.
- Assigned Class.
- Assigned Subject.
- Search.

Chỉ hiển thị thông tin cần thiết phục vụ giảng dạy.

## 21.4. My Timetable

Giữ nguyên chức năng xem lịch cá nhân.

Hiển thị tên Class, tên Course và thời gian rõ ràng thay vì ưu tiên mã Section.

## 21.5. Student Results

Đây là trang thao tác chính để Faculty nhập kết quả.

Quy trình:

1. Chọn Term phù hợp.
2. Chọn Class được phân công.
3. Chọn Subject đang phụ trách.
4. Xem danh sách sinh viên.
5. Nhập hoặc cập nhật kết quả.
6. Lưu.

Nếu Faculty truy cập từ My Classes, Class và Subject được điền sẵn.

Không yêu cầu lựa chọn lại.

Mọi thao tác cập nhật vẫn phải xác minh Faculty đang được phân công cho Section tương ứng.

# 22. Student Portal

## 22.1. Dashboard

Hiển thị:

- My Class.
- Academic Program.
- Academic Term.
- My Courses.
- Upcoming Lessons.
- Results Summary.

Quick Actions:

- Open My Timetable.
- View My Courses.
- View My Results.

## 22.2. My Class

Đây là nơi sinh viên xem thông tin lớp của mình.

Hiển thị:

- Class Code.
- Class Name.
- Academic Program.
- Academic Term.
- Class Size.
- Assigned Subjects.
- Assigned Teachers.

Không hiển thị thông tin cá nhân hoặc kết quả học tập của các sinh viên khác.

Nếu chưa có lớp trong kỳ đang chọn, hiển thị thông báo dễ hiểu.

## 22.3. My Courses

Hiển thị môn học được tổ chức cho Class của sinh viên.

Thông tin:

- Course Code.
- Course Name.
- Assigned Teacher.
- Schedule Summary.

Có liên kết xem thời khóa biểu tương ứng.

Không cho phép sinh viên tự đăng ký hoặc hủy môn học.

## 22.4. My Timetable

Hiển thị lịch học cá nhân.

Ưu tiên kỳ học phù hợp nếu xác định được.

Khi tồn tại nhiều kỳ hoặc không có kỳ hiện tại, cung cấp lựa chọn rõ ràng.

## 22.5. My Results

Hiển thị:

- Academic Term.
- Course.
- Result.
- Remarks.
- Last Updated.

Sinh viên chỉ truy cập kết quả của bản thân.

## 22.6. My Profile

Giữ nguyên trang hồ sơ cá nhân chỉ đọc.

Không tạo chức năng chỉnh sửa thông tin hành chính cho Student.

# 23. Phân tách kiến trúc backend

## 23.1. Logical Architecture

```text
PRESENTATION LAYER
    Dashboard
    Guided Class Setup
    Class Workspace
    Management Pages
    Faculty Portal
    Student Portal
            |
APPLICATION / USE CASE LAYER
    Student Operations
    Catalog Operations
    Class Operations
    Teaching Assignment Operations
    Scheduling Operations
    Academic Result Operations
    Account Operations
    Read-only Workflow Queries
            |
DOMAIN / CONTRACTS
    Domain Models
    Business Rules
    Repository Contracts
    Authorization Rules
            |
INFRASTRUCTURE
    Specialized CSV Repositories
    Shared CSV Store
    Write Coordination
    Identity
    EF Core
            |
CSV Academic Data / SQL Server
```

Các tầng trên là sự phân chia trách nhiệm về mặt logic.

Không bắt buộc tách thành nhiều Visual Studio Project.

## 23.2. Controller Responsibilities

| Controller | Trách nhiệm chính |
|---|---|
| HomeController | Dashboard và các truy vấn tổng quan. |
| StudentsController | Quản lý hồ sơ sinh viên. |
| FacultyController | Danh bạ giảng viên. |
| ProgramsController | Chương trình đào tạo. |
| CoursesController | Danh mục môn học. |
| TermsController | Kỳ học. |
| ClassesController | Class và Class Enrollment. |
| SectionsController | Tổ chức môn học và phân công Faculty. |
| TimetableController | Quản lý và xem lịch học. |
| AcademicRecordsController | Administrator tra cứu kết quả. |
| UserAccountsController | Quản lý tài khoản. |
| AccountController | Xác thực và cài đặt tài khoản. |
| DataImportController | Quy trình nhập dữ liệu. |
| DataExportController | Quy trình xuất dữ liệu. |
| Các Controller Faculty hiện có | Dữ liệu giảng dạy và cập nhật kết quả. |
| Các Controller Student hiện có | Dữ liệu học tập cá nhân. |

Không tạo một AcademicWorkspaceController khổng lồ thay thế các Controller hiện có.

Không cần tạo thêm Controller cho mỗi tab giao diện.

## 23.3. Application Queries bổ sung

Để hỗ trợ trải nghiệm mới, có thể bổ sung một nhóm truy vấn chỉ đọc.

### ClassWorkspaceQuery

Chịu trách nhiệm:

- Tổng hợp thông tin Class.
- Đếm sinh viên.
- Đếm Subject.
- Đếm Faculty duy nhất.
- Xác định Subject đã có lịch.
- Truy xuất thông tin cần hiển thị trong Workspace.

Không ghi dữ liệu CSV.

### ClassSetupProgressEvaluator

Chịu trách nhiệm:

- Xác định các bước đã hoàn thành.
- Xác định các bước chưa hoàn thành.
- Xác định thao tác tiếp theo phù hợp.
- Nhận diện dữ liệu cần kiểm tra.

Có thể triển khai dưới dạng lớp hoặc hàm nghiệp vụ nhỏ, dễ Unit Test.

### DashboardWorkQuery

Chịu trách nhiệm:

- Tổng hợp công việc chưa hoàn thành.
- Tính Needs Attention trong phạm vi kỳ học.
- Chuẩn bị dữ liệu Quick Actions và thông tin tổng quan.

### AcademicNavigationContext

Có thể sử dụng một ViewModel hoặc thành phần nhỏ để truyền:

- TermCode.
- ClassId.
- SectionId.
- SetupStep.
- ReturnContext.
- ViewMode.

Không tạo Service phức tạp nếu một ViewModel đã đủ đáp ứng.

## 23.4. Repository Responsibilities

Giữ nguyên các implementation:

| Repository | Trách nhiệm |
|---|---|
| CsvAcademicRepository | Programs, Students và Courses. |
| CsvTermRepository | Academic Terms. |
| CsvClassRepository | Class và Class Enrollment. |
| CsvSectionRepository | Class Sections. |
| CsvScheduleRepository | Class Meetings. |
| CsvAcademicResults | Academic Results. |

Không gộp lại các Repository đã được tách trong FR01.

## 23.5. Shared Infrastructure

Tiếp tục sử dụng:

- CsvAcademicStore.
- CsvTable.
- CsvWriteCoordinator.
- CsvAcademicQueries.
- CsvMigrationService.
- AcademicDataVerifier.
- ScheduleConflictValidator.
- AccountAdministration.

Các truy vấn giao diện mới phải sử dụng abstraction và dữ liệu hiện có.

Không đọc trực tiếp CSV từ Razor View.

Không đưa logic hiển thị Sidebar, Breadcrumb hoặc Setup Progress vào Repository lưu trữ.

## 23.6. Dependency Management

- Giữ Dependency Injection hiện có.
- Tôn trọng lifetime của Identity services.
- Không inject Scoped dependency trực tiếp vào Singleton.
- Không tạo circular dependency.
- Không tạo Service chỉ để chuyển tiếp một phương thức không cần thiết.
- Không tạo Interface cho mọi lớp nếu không có lý do thiết kế.

# 24. ViewModel và thành phần giao diện dùng chung

## 24.1. ViewModel đề xuất

| ViewModel | Mục đích |
|---|---|
| ClassWorkspaceViewModel | Dữ liệu tổng hợp Class Workspace. |
| ClassSetupProgressViewModel | Trạng thái các bước thiết lập. |
| SubjectAssignmentViewModel | Môn được chọn và Faculty tương ứng. |
| ScheduleSetupViewModel | Tiến độ xếp lịch theo Subject. |
| DashboardWorkViewModel | Quick Actions và Needs Attention. |
| AcademicNavigationContext | Ngữ cảnh điều hướng nghiệp vụ. |

Có thể mở rộng các ViewModel hiện có thay vì tạo toàn bộ lớp mới.

Các thuộc tính chỉ phục vụ giao diện không được ghi vào CSV.

## 24.2. Razor Partials

Có thể bổ sung hoặc chuẩn hóa:

```text
Views/Shared/
    _PageHeader.cshtml
    _Breadcrumb.cshtml
    _SetupProgress.cshtml
    _EmptyState.cshtml
    _ContextActions.cshtml

Views/Classes/
    _WorkspaceHeader.cshtml
    _SetupOverview.cshtml
    _StudentPicker.cshtml
    _ClassSubjects.cshtml
    _ClassSchedule.cshtml
```

Tên tệp được điều chỉnh phù hợp với cấu trúc hiện tại.

Không chia nhỏ mọi thành phần Razor nếu việc đó làm mã nguồn khó đọc hơn.

Chỉ sử dụng Partial View khi có khả năng tái sử dụng hoặc giúp phân chia trách nhiệm hiển thị rõ ràng.

# 25. Cấu trúc mã nguồn mục tiêu

```text
Sims/
    Academics/
        Domain Models
        Repository Contracts
        ScheduleConflictValidator

    Application/
        ClassWorkspaceQuery
        ClassSetupProgressEvaluator
        DashboardWorkQuery

    Controllers/
        HomeController.cs
        StudentsController.cs
        FacultyController.cs
        ProgramsController.cs
        CoursesController.cs
        TermsController.cs
        ClassesController.cs
        SectionsController.cs
        TimetableController.cs
        AcademicRecordsController.cs
        UserAccountsController.cs
        DataImportController.cs
        DataExportController.cs
        Existing Role Portal Controllers

    Infrastructure/
        CsvAcademicRepository
        CsvTermRepository
        CsvClassRepository
        CsvSectionRepository
        CsvScheduleRepository
        CsvAcademicResults
        CsvAcademicStore
        CsvWriteCoordinator
        CsvMigrationService
        AcademicDataVerifier

    Identity/

    Models/
        Existing ViewModels
        Workspace ViewModels
        Setup Progress ViewModels

    Views/
        Home/
        Classes/
        Sections/
        Terms/
        Timetable/
        Students/
        Faculty/
        Courses/
        Programs/
        UserAccounts/
        AcademicRecords/
        DataImport/
        DataExport/
        Existing Faculty and Student Views/
        Shared/

    App_Data/
    wwwroot/
    Program.cs

Sims.Tests/
docs/
```

Đây là cấu trúc định hướng.

Không di chuyển toàn bộ mã nguồn đang hoạt động chỉ để phù hợp tuyệt đối với cây thư mục minh họa.

# 26. Áp dụng SOLID vào phiên bản 4.0

## 26.1. Single Responsibility Principle

Mỗi thành phần có một nhóm trách nhiệm rõ ràng.

Ví dụ:

- ClassesController quản lý Class và thành viên lớp.
- SectionsController quản lý môn của lớp và Faculty.
- TimetableController quản lý lịch.
- ClassSetupProgressEvaluator xác định tiến độ.
- ClassWorkspaceQuery tổng hợp dữ liệu hiển thị.
- Repository thực hiện truy xuất và lưu trữ.

Không để việc tích hợp giao diện làm mất sự phân tách này.

## 26.2. Open/Closed Principle

Có thể thay đổi cách trình bày Class Workspace hoặc bổ sung hướng dẫn tiến độ mà không phải viết lại các Repository.

Không tạo hệ thống Workflow Engine hoặc plugin phức tạp chỉ để minh họa nguyên tắc OCP.

## 26.3. Liskov Substitution Principle

Các implementation tiếp tục tuân thủ hợp đồng của interface.

Những hành vi đã kiểm thử trước đây phải được bảo toàn khi refactor.

## 26.4. Interface Segregation Principle

Các Controller và truy vấn chỉ phụ thuộc những abstraction cần thiết.

Không đưa toàn bộ chức năng quản lý học vụ trở lại một interface chung.

## 26.5. Dependency Inversion Principle

Presentation và Application sử dụng abstraction nghiệp vụ phù hợp.

Không phụ thuộc trực tiếp File System hoặc chi tiết định dạng CSV.

Các truy vấn tổng hợp có thể sử dụng những read contract phù hợp với nhu cầu.

# 27. Global UI/UX Design System

## 27.1. Page Layout

Các trang sử dụng bố cục chung:

1. Breadcrumb.
2. Page Title.
3. Short Description.
4. Primary Action.
5. Main Content.
6. Secondary Actions.
7. Feedback Message.

## 27.2. Primary Actions

Mỗi màn hình nên có một thao tác chính nổi bật.

Ví dụ:

| Trang | Primary Action |
|---|---|
| Students | Register Student. |
| Classes | Create Class. |
| Class Workspace | Continue Setup hoặc thao tác phù hợp. |
| Subjects & Teachers | Assign Subjects & Teachers. |
| Timetable | Create Schedule. |
| Faculty Results | Save Results. |

Không đặt quá nhiều nút nổi bật có cùng mức độ ưu tiên.

## 27.3. Form Design

- Nhóm các trường có liên quan.
- Sử dụng Dropdown cho dữ liệu tham chiếu.
- Sử dụng Searchable Picker cho tập dữ liệu lớn.
- Hiển thị dữ liệu đã xác định thay vì yêu cầu chọn lại.
- Giữ lựa chọn khi validation thất bại.
- Phân biệt Save, Save & Continue và Cancel.
- Cảnh báo khi rời trang có dữ liệu chưa lưu nếu phù hợp.
- Không sử dụng placeholder thay cho Label.

## 27.4. Data Tables

- Cột dữ liệu phù hợp với mục đích của trang.
- Search và Filter rõ ràng.
- Pagination.
- Row Actions.
- Empty States.
- Hiển thị tốt trên màn hình nhỏ.

Không đưa tất cả thuộc tính kỹ thuật lên bảng danh sách.

## 27.5. Feedback Messages

Thông báo thành công cần chỉ rõ công việc đã được thực hiện.

Ví dụ:

"Class IT2601 created. You can now add students."

"Three subjects have been assigned to IT2601."

"Programming schedule saved successfully."

Thông báo lỗi cần chỉ rõ nguyên nhân và hướng xử lý phù hợp.

Không hiển thị exception kỹ thuật trực tiếp cho người dùng.

## 27.6. Accessibility

- Keyboard Navigation.
- Visible Focus.
- Accessible Labels.
- Accessible Names cho nút icon.
- Focus Management.
- Color Contrast.
- Semantic HTML.
- Responsive Layout.
- Thông báo trạng thái không chỉ phụ thuộc màu sắc.

Step Indicator và Sidebar thu gọn phải sử dụng được bằng bàn phím.

Không tuyên bố đạt chứng nhận WCAG toàn diện nếu chưa có đánh giá tương ứng.

# 28. Ma trận yêu cầu chức năng cải tiến

| ID | Requirement |
|---|---|
| UX-FR01 | Dashboard cung cấp Quick Actions theo công việc. |
| UX-FR02 | Dashboard hiển thị các công việc chưa hoàn thành từ dữ liệu thực tế. |
| UX-FR03 | Sidebar phân biệt nghiệp vụ thường dùng và Administration. |
| UX-FR04 | Class Sections được truy cập theo ngữ cảnh của Class. |
| UX-FR05 | Có Guided Class Setup gồm bốn bước. |
| UX-FR06 | Class được lưu độc lập sau bước thông tin lớp. |
| UX-FR07 | Người dùng thêm sinh viên bằng Student Picker. |
| UX-FR08 | Lựa chọn môn học và Faculty là hai thao tác rõ ràng. |
| UX-FR09 | Có thể tiếp tục thiết lập Class chưa hoàn thành. |
| UX-FR10 | Không tạo trùng Class, Enrollment hoặc Section khi quay lại bước trước. |
| UX-FR11 | Class Workspace tổng hợp thông tin lớp. |
| UX-FR12 | Workspace hiển thị tiến độ thiết lập. |
| UX-FR13 | Workspace có thao tác tiếp tục phù hợp với trạng thái thực tế. |
| UX-FR14 | Workspace cung cấp quản lý sinh viên và liên kết quản lý môn. |
| UX-FR15 | Timetable được truy cập với ngữ cảnh đã điền sẵn. |
| UX-FR16 | Giữ chức năng tạo lịch độc lập từ Sidebar. |
| UX-FR17 | Giữ thông tin đã chọn khi chuyển trang. |
| UX-FR18 | Empty State hướng dẫn người dùng xử lý dữ liệu còn thiếu. |
| UX-FR19 | Faculty Directory phân biệt rõ với User Accounts. |
| UX-FR20 | Import và Export có điều hướng chung nhưng backend độc lập. |
| UX-FR21 | Faculty truy cập Student Results từ Class được phân công. |
| UX-FR22 | Student truy cập lớp, môn, lịch và kết quả cá nhân thuận tiện. |
| UX-FR23 | Thuật ngữ giao diện được thống nhất. |
| UX-FR24 | Không thay đổi Domain Model và CSV Schema ngoài trường hợp sửa lỗi bắt buộc. |
| UX-FR25 | Bảo toàn kiến trúc SOLID và các quy tắc bảo mật. |
| UX-FR26 | Bảo toàn các chức năng và test hồi quy hiện có. |

# 29. Yêu cầu phi chức năng

## 29.1. Usability

- Người dùng mới có thể xác định điểm bắt đầu công việc.
- Các thao tác liên quan được tổ chức liên tục.
- Không yêu cầu hiểu khái niệm kỹ thuật Section để tổ chức môn học.
- Không yêu cầu lựa chọn lại dữ liệu không cần thiết.
- Có hướng dẫn khi thiếu dữ liệu hoặc xảy ra lỗi.
- Có khả năng tiếp tục công việc chưa hoàn thành.

## 29.2. Performance

Các chỉ số Dashboard và Setup Progress phải được tính toán hiệu quả.

Không đọc lại toàn bộ CSV riêng biệt cho từng Class trong danh sách nếu có thể sử dụng một lần đọc và tổng hợp.

Sử dụng Dictionary, HashSet hoặc truy vấn tổng hợp phù hợp.

Student Picker tiếp tục tìm kiếm và phân trang từ server.

Không tải toàn bộ 100.000 sinh viên lên trình duyệt.

Duy trì mục tiêu hiệu năng local dưới năm giây đối với các thao tác đã được định nghĩa trong baseline kiểm thử.

Đo lại các truy vấn mới có khả năng ảnh hưởng đến tập dữ liệu lớn.

## 29.3. Security

- Bảo toàn Role-Based Authorization.
- Bảo toàn Object-Level Authorization.
- Kiểm tra toàn bộ ID nhận từ biểu mẫu và URL.
- Không tin tưởng các trường Hidden hoặc Dropdown.
- Bảo toàn Anti-forgery Protection.
- Không thay đổi Password Policy ngoài phạm vi sửa lỗi.
- Bảo toàn Session Revocation.
- Kiểm tra return context để ngăn Open Redirect.
- Không hiển thị thông tin ngoài quyền hạn của Faculty và Student.

## 29.4. Reliability

- Mỗi bước thiết lập chỉ được đánh dấu hoàn thành sau khi dữ liệu đã lưu thành công.
- Lỗi ở một bước không được làm mất dữ liệu đã lưu ở các bước trước.
- Không tạo trùng dữ liệu khi submit lại.
- Không làm mất thông tin lịch sử.
- Giữ Shared CSV Write Lock và cơ chế phục hồi hiện hành.
- Các thao tác nhiều bản ghi tiếp tục sử dụng quy tắc lưu an toàn.

## 29.5. Maintainability

- Tái sử dụng Controller và Repository.
- Không sao chép logic nghiệp vụ.
- Sử dụng ViewModel phù hợp.
- Tách truy vấn tổng hợp khỏi thao tác ghi.
- Không tạo abstraction không cần thiết.
- Cập nhật tài liệu khi thay đổi luồng sử dụng.

# 30. Testing Strategy

## 30.1. Baseline Protection

Trước khi bắt đầu:

- Tạo Git checkpoint hoặc source snapshot.
- Sao lưu CSV và SQL Server.
- Chạy build Debug và Release.
- Chạy lại bộ test đầy đủ.
- Xác minh baseline 31/31 PASS theo môi trường kiểm thử thực tế.
- Ghi nhận nếu kết quả khác báo cáo trong ZIP.

Không thay đổi dữ liệu vận hành khi thực hiện kiểm thử.

## 30.2. Automated Testing

| ID | Test Case |
|---|---|
| UX-TC01 | Tạo Class và chuyển đến bước Add Students. |
| UX-TC02 | Save & Exit chuyển về Class Workspace. |
| UX-TC03 | Tiếp tục thiết lập Class chưa có sinh viên. |
| UX-TC04 | Student Picker trả về sinh viên đủ điều kiện. |
| UX-TC05 | Thêm nhiều sinh viên hợp lệ. |
| UX-TC06 | Từ chối sinh viên sai Program. |
| UX-TC07 | Từ chối sinh viên đã thuộc Class khác cùng Term. |
| UX-TC08 | Chỉ tạo Section cho các môn được chọn. |
| UX-TC09 | Từ chối môn được chọn nhưng thiếu Faculty. |
| UX-TC10 | Không tạo trùng Section khi submit lại. |
| UX-TC11 | Subject Assignment Code đáp ứng validation. |
| UX-TC12 | Từ chối Faculty không hoạt động. |
| UX-TC13 | Tạo lịch với Term, Class và Section điền sẵn. |
| UX-TC14 | Từ chối ngữ cảnh Term, Class và Section không khớp. |
| UX-TC15 | Kiểm tra xung đột lịch tiếp tục hoạt động. |
| UX-TC16 | Quay lại Class Workspace sau khi lưu lịch. |
| UX-TC17 | Setup Progress phản ánh đúng dữ liệu. |
| UX-TC18 | Class không có Subject chưa được đánh dấu hoàn thành. |
| UX-TC19 | Môn chưa có lịch xuất hiện trong Needs Attention. |
| UX-TC20 | Faculty không hoạt động được nhận diện cần kiểm tra. |
| UX-TC21 | Dashboard chỉ tính dữ liệu theo đúng phạm vi. |
| UX-TC22 | Faculty không truy cập Section ngoài phân công. |
| UX-TC23 | Student không truy cập Workspace của Administrator. |
| UX-TC24 | Student chỉ xem dữ liệu cá nhân. |
| UX-TC25 | Từ chối return URL không an toàn. |
| UX-TC26 | Không thay đổi CSV khi thực hiện truy vấn tiến độ. |
| UX-TC27 | Các Repository tiếp tục hoạt động đúng. |
| UX-TC28 | CSV Import và Export không bị hồi quy. |
| UX-TC29 | Authentication và Session Security không bị hồi quy. |
| UX-TC30 | Hiệu năng Student Picker và truy vấn mới đạt yêu cầu. |

Danh sách trên là các tình huống kiểm thử, không phải yêu cầu tạo đúng 30 phương thức test mới.

Tái sử dụng các test hiện có nếu đã bao phủ đúng hành vi.

## 30.3. Manual User Acceptance Testing

Tiếp tục hoàn thành toàn bộ checklist UAT của FR04.

Đặc biệt kiểm tra các thay đổi:

- Guided Class Setup.
- Class Workspace.
- Sidebar.
- Dashboard Quick Actions.
- Needs Attention.
- Contextual Navigation.
- Subjects & Teachers.
- Timetable Return Context.
- Faculty Directory.
- Import / Export Navigation.
- Accessibility.
- Responsive Layout.

## 30.4. Usability Testing với người dùng mới

Mời khoảng 3–5 người chưa từng sử dụng SIMS thực hiện các nhiệm vụ.

Sử dụng bộ dữ liệu giả lập và tài khoản demo phù hợp.

Không giải thích trước cách hệ thống tổ chức Controller, Repository hoặc CSV.

### Nhiệm vụ kiểm thử

| ID | User Task |
|---|---|
| UT01 | Tìm nơi đăng ký sinh viên mới. |
| UT02 | Tạo một Class trong kỳ học đã có. |
| UT03 | Thêm sinh viên vào Class. |
| UT04 | Tổ chức ba môn học cho Class. |
| UT05 | Phân công Faculty cho từng môn. |
| UT06 | Tạo lịch học cho các môn. |
| UT07 | Tiếp tục thiết lập lớp chưa hoàn thành. |
| UT08 | Xử lý một lỗi xung đột lịch. |
| UT09 | Faculty cập nhật kết quả học tập. |
| UT10 | Student tìm thời khóa biểu và kết quả cá nhân. |

### Chỉ số ghi nhận

- Task Completion Rate.
- Time on Task.
- Number of Incorrect Actions.
- Number of Requests for Assistance.
- User Feedback.
- Những vị trí người dùng bị nhầm lẫn.

### Mục tiêu đề xuất

- Các nhiệm vụ quan trọng về tạo lớp, thêm sinh viên, tổ chức môn và xếp lịch có thể được hoàn thành mà không cần giải thích thuật ngữ kỹ thuật.
- Người dùng biết công việc tiếp theo sau khi tạo lớp.
- Người dùng không phải lựa chọn lại Class hoặc Term ngoài trường hợp cần thay đổi.
- Không phát sinh tình huống bế tắc không có hướng xử lý.
- Tỷ lệ hoàn thành nhiệm vụ không cần trợ giúp đạt mục tiêu đề xuất từ 90% trở lên trong nhóm kiểm thử nhỏ.

Đây là mục tiêu nghiệm thu Usability do dự án đề xuất, không phải ngưỡng bắt buộc của Assignment Brief.

Kết quả phải được ghi nhận thực tế, không tự tạo dữ liệu khảo sát.

# 31. Lộ trình triển khai

## UX00 – Baseline Preparation

Bước chuẩn bị trước năm giai đoạn chính.

- Kiểm tra đúng mã nguồn SIMS.0(3).
- Tạo checkpoint.
- Sao lưu dữ liệu.
- Xác nhận build và automated test baseline.
- Chụp hoặc ghi nhận giao diện trước cải tiến.
- Xác định những chức năng cần bảo toàn.

## UX01 – Navigation & Terminology

Công việc:

- Tổ chức lại Sidebar Administrator.
- Bổ sung nhóm Administration thu gọn.
- Đưa Class Sections về ngữ cảnh Classes.
- Giữ Faculty Directory.
- Phân biệt Faculty Directory và User Accounts.
- Gộp điều hướng Import / Export.
- Chuẩn hóa thuật ngữ.
- Cập nhật Breadcrumb và Active Navigation.
- Giữ điều hướng Faculty và Student đơn giản.

Điều kiện hoàn thành:

- Không có liên kết hỏng.
- Không mất chức năng hiện có.
- Các trang kỹ thuật độc lập vẫn truy cập được.
- Thuật ngữ và điều hướng thống nhất.

## UX02 – Guided Class Setup

Công việc:

- Step 1: Class Information.
- Step 2: Add Students.
- Step 3: Subjects & Teachers.
- Step 4: Arrange Timetable.
- Step Indicator dùng chung.
- Save & Continue.
- Save & Exit.
- Cơ chế tiếp tục thiết lập.
- Giữ Term, Class và Section trong ngữ cảnh.
- Kiểm tra submit lặp lại.
- Kiểm tra validation và quyền hạn.

Điều kiện hoàn thành:

Administrator có thể hoàn thành quy trình thiết lập lớp với nhiều môn học mà không cần tự tìm kiếm các module hoặc lựa chọn lại thông tin đã có.

## UX03 – Class Workspace

Công việc:

- Cải thiện Classes Directory.
- Xây dựng Class Workspace Header.
- Tổng hợp Setup Progress.
- Overview.
- Students.
- Subjects & Teachers.
- Timetable.
- Continue Setup.
- Cải thiện Teaching Assignments Directory.
- Contextual Actions.
- Tái sử dụng các Controller hiện có.

Điều kiện hoàn thành:

Administrator có thể bắt đầu, tiếp tục và theo dõi toàn bộ quá trình quản lý lớp từ một Workspace thống nhất.

## UX04 – Task-Oriented Dashboard & Portal Refinement

Công việc:

- Cải thiện Administrator Dashboard.
- Quick Actions.
- Needs Attention.
- Empty State có hướng dẫn.
- Liên kết từ Academic Terms.
- Liên kết từ Students và Faculty.
- Cải thiện Faculty My Classes và Student Results.
- Cải thiện Student My Class, My Courses và My Results.
- Chuẩn hóa giao diện và thông báo lỗi.

Điều kiện hoàn thành:

Các vai trò có thể xác định công việc và truy cập chức năng phù hợp mà không cần hiểu cấu trúc kỹ thuật.

## UX05 – Final Verification & Acceptance

Công việc:

- Chạy lại toàn bộ Automated Tests.
- Kiểm tra dữ liệu CSV.
- Kiểm tra bảo mật.
- Kiểm tra hiệu năng.
- Manual UAT.
- Usability Testing với người dùng mới.
- Responsive Testing.
- Accessibility Testing.
- Build và Publish.
- Cập nhật UML.
- Cập nhật README.
- Chuẩn bị Demo Dataset.
- Đóng gói mã nguồn sạch.
- Final Acceptance.
- Code Freeze.

Không phát triển thêm nghiệp vụ trong UX05.

Chỉ xử lý các lỗi hoặc vấn đề được phát hiện khi nghiệm thu.

# 32. Acceptance Criteria

| ID | Tiêu chí nghiệm thu |
|---|---|
| UX-AC01 | Giữ nguyên sáu module và ba vai trò. |
| UX-AC02 | Domain Model Class-centric được bảo toàn. |
| UX-AC03 | Không thay đổi cấu trúc CSV ngoài sửa lỗi có kiểm soát. |
| UX-AC04 | Sidebar được tổ chức theo công việc và nhóm Administration. |
| UX-AC05 | Người dùng truy cập được toàn bộ chức năng hiện có. |
| UX-AC06 | Guided Class Setup hoạt động đủ bốn bước. |
| UX-AC07 | Có thể lưu và thoát sau từng bước. |
| UX-AC08 | Có thể tiếp tục thiết lập lớp mà không tạo trùng dữ liệu. |
| UX-AC09 | Thêm sinh viên tại Class. |
| UX-AC10 | Một Class có nhiều Subject. |
| UX-AC11 | Lựa chọn môn học không phụ thuộc ngầm vào Faculty Dropdown. |
| UX-AC12 | Class Workspace hiển thị đúng thông tin tổng hợp. |
| UX-AC13 | Setup Progress được tính từ dữ liệu thực tế. |
| UX-AC14 | Có hướng dẫn tiếp tục cho Class chưa hoàn thành. |
| UX-AC15 | Tạo lịch từ Class với thông tin được điền sẵn. |
| UX-AC16 | Timetable vẫn là chức năng độc lập. |
| UX-AC17 | Academic Terms vẫn là trang độc lập. |
| UX-AC18 | Dashboard có Quick Actions phù hợp. |
| UX-AC19 | Needs Attention chỉ hiển thị thông tin đúng phạm vi. |
| UX-AC20 | Faculty Directory và User Accounts không trùng trách nhiệm. |
| UX-AC21 | Import / Export giữ hai quy trình độc lập. |
| UX-AC22 | Faculty chỉ truy cập dữ liệu được phân công. |
| UX-AC23 | Student chỉ truy cập dữ liệu cá nhân. |
| UX-AC24 | Backend giữ các Repository và trách nhiệm độc lập. |
| UX-AC25 | Shared CSV Write Coordination được bảo toàn. |
| UX-AC26 | Tất cả test hồi quy bắt buộc đạt yêu cầu. |
| UX-AC27 | Không còn test FAIL chưa được xử lý. |
| UX-AC28 | Data Integrity Verification đạt yêu cầu. |
| UX-AC29 | Hiệu năng được xác minh sau cải tiến. |
| UX-AC30 | Có kết quả Manual UAT. |
| UX-AC31 | Có bằng chứng Usability Testing. |
| UX-AC32 | Các vấn đề Accessibility thuộc phạm vi được kiểm tra. |
| UX-AC33 | Build và Publish thành công. |
| UX-AC34 | UML, tài liệu và mã nguồn nhất quán. |
| UX-AC35 | Bản bàn giao có thể tái thiết lập theo hướng dẫn. |

# 33. Dữ liệu mẫu và môi trường trình diễn

Tiếp tục sử dụng DemoDataSeeder đã có.

Bộ dữ liệu demo mục tiêu:

| Entity | Records |
|---|---:|
| Academic Programs | 3 |
| Students | 60 |
| Courses | 9 |
| Faculty Accounts | 6 |
| Academic Terms | 2 |
| Classes | 3 |
| Class Enrollments | 60 |
| Class Sections | 9 |
| Class Meetings | 18 |
| Academic Results | 60 |

Bộ dữ liệu đầy đủ được sử dụng để trình diễn luồng học vụ thông thường.

Có thể tạo thêm một Class chưa hoàn thành trong môi trường kiểm thử riêng để minh họa Continue Setup và Needs Attention.

Không làm sai dữ liệu demo chính thức chỉ để tạo tình huống cảnh báo.

Không ghi đè dữ liệu vận hành.

Không sao chép CSV chứa Faculty ID sang một Identity database không tương thích.

# 34. Các thành phần phải bảo toàn

| Thành phần | Quyết định |
|---|---|
| C# và .NET 10 | Keep |
| ASP.NET Core MVC | Keep |
| CSV Schema | Keep |
| SQL Server Identity | Keep |
| Domain Model | Keep |
| Class-centric Model | Keep |
| Specialized Repositories | Keep |
| Shared CSV Store | Keep |
| CsvWriteCoordinator | Keep |
| AcademicDataVerifier | Keep |
| ScheduleConflictValidator | Keep |
| Migration | Keep |
| DemoDataSeeder | Keep |
| Authentication | Keep |
| Authorization | Keep |
| Account Security | Keep |
| Faculty Directory | Keep and Improve |
| Student Picker | Keep and Improve |
| Timetable Management | Keep and Connect |
| Academic Results Pass/Fail | Keep |
| Import/Export | Keep and Reorganize |
| Existing Design System | Keep and Improve |
| xUnit Tests | Preserve and Extend |

# 35. Các chức năng ngoài phạm vi

Không bổ sung:

- Department Management.
- Faculty Profile Database độc lập.
- Room Management độc lập.
- Attendance Management.
- Automatic Timetable Generation.
- Tuition Management.
- Payment System.
- Scholarship Management.
- GPA.
- Graduation Management.
- Grade Approval Workflow.
- Online Examination.
- Learning Management System.
- Notification Center.
- Announcement Management.
- Artificial Intelligence.
- Mobile Application.
- Excel Export.
- PDF Transcript.
- Advanced Analytics.
- Audit Log Portal.
- Backup and Restore Portal.
- Student Self-service Enrollment.
- Cross-class Course Registration.
- Workflow Engine.

Không bổ sung database hoặc bảng CSV chỉ để lưu tiến độ giao diện.

# 36. Quy định dành cho Developer hoặc Coding Agent

1. Chỉ sử dụng SIMS.0(3).zip làm baseline.
2. Không sử dụng mã nguồn SIMS cũ.
3. Không viết lại toàn bộ hệ thống.
4. Không thay đổi Technology Stack.
5. Không thay đổi Domain Model đã được thống nhất.
6. Không gộp lại các Repository đã refactor.
7. Không tạo một Controller lớn chịu trách nhiệm cho Guided Class Setup.
8. Tái sử dụng các chức năng nghiệp vụ hiện có.
9. Chỉ thay đổi cách truy cập, phối hợp và hiển thị khi phù hợp.
10. Không sao chép logic ghi dữ liệu.
11. Không yêu cầu nhập lại dữ liệu tham chiếu đã xác định.
12. Không vô hiệu hóa server-side validation.
13. Không vô hiệu hóa Authorization.
14. Không xóa dữ liệu hoặc test tùy ý.
15. Không hard-code dữ liệu demo vào giao diện.
16. Không tạo bảng dữ liệu không cần thiết.
17. Không tạo abstraction chỉ nhằm tăng số lượng lớp.
18. Không thêm thư viện frontend lớn nếu Razor và JavaScript hiện có đủ đáp ứng.
19. Tạo checkpoint sau mỗi giai đoạn.
20. Chạy kiểm thử sau mỗi giai đoạn.
21. Ghi nhận rõ nội dung chưa được kiểm thử.
22. Không đánh dấu Final Acceptance khi chưa có bằng chứng.
23. Không bổ sung module ngoài phạm vi.
24. Ưu tiên sự đơn giản, rõ ràng và khả năng sử dụng.

# 37. Báo cáo sau mỗi giai đoạn

Sử dụng cấu trúc:

```text
SIMS UX REFINEMENT REPORT

Phase:
Baseline:
Status:

1. Objectives
2. Existing Usability Problems
3. Implementation Summary
4. Workflow Improvements
5. Navigation Changes
6. Architecture and SOLID Impact
7. Files Added
8. Files Modified
9. Files Removed
10. Data and Security Impact
11. Build Results
12. Automated Test Results
13. Manual Verification
14. Usability Verification
15. Acceptance Criteria
16. Known Issues
17. Rollback Instructions
18. Next Phase
```

Trạng thái hợp lệ:

- NOT STARTED.
- IMPLEMENTED.
- VERIFIED.
- PARTIALLY VERIFIED.
- ACCEPTED.
- BLOCKED.

Không đồng nhất IMPLEMENTED với ACCEPTED.

# 38. Sản phẩm bàn giao

- Refactored Source Code.
- Updated Software Refactoring Specification.
- Updated Sitemap.
- Updated Business Workflow.
- Updated Use Case Diagram.
- Updated Class Diagram khi kiến trúc thay đổi.
- Updated Package Diagram.
- UI Screenshots.
- Guided Class Setup Documentation.
- Class Workspace Documentation.
- User Guide.
- Automated Test Results.
- Manual UAT Results.
- Usability Testing Results.
- Accessibility Review.
- Performance Verification.
- Security Verification.
- Demo Dataset.
- Clean Source Code ZIP.
- Final Acceptance Report.

Bản bàn giao loại trừ bin, obj, .vs, cache, dữ liệu cá nhân thật và thông tin bí mật.

# 39. Liên hệ với Assignment

Đợt cải tiến này hỗ trợ phân tích:

- SOLID và Separation of Concerns.
- Clean Code.
- Khả năng bảo trì.
- Object-Oriented Programming.
- Data Structures and Algorithms.
- Design Patterns.
- Functional và Non-Functional Requirements.
- Usability.
- Accessibility.
- Automated Testing.
- User Acceptance Testing.
- Software Refinement.

Trong báo cáo, cần phân tích sự khác biệt giữa:

Module-centric UI và Task-oriented UI.

Đặc biệt cần chứng minh rằng hệ thống có thể cung cấp một trải nghiệm sử dụng thống nhất mà không đánh đổi nguyên tắc Single Responsibility ở backend.

Không đánh giá SOLID chỉ dựa trên số lượng trang, Controller hoặc Repository.

Kết quả cải tiến phải dựa trên mã nguồn và bằng chứng kiểm thử thực tế.

# 40. Kết luận

SIMS – Task-Oriented Academic Workspace tập trung cải thiện cách người dùng tiếp cận và sử dụng hệ thống.

Thay vì buộc người dùng hiểu các module kỹ thuật, hệ thống sử dụng Dashboard định hướng công việc, Guided Class Setup và Class Workspace để kết nối những nghiệp vụ độc lập thành một quy trình liền mạch.

Administrator có thể tạo lớp, lựa chọn sinh viên, tổ chức nhiều môn học, phân công giảng viên và xếp lịch mà không phải ghi nhớ cấu trúc dữ liệu hoặc tự xác định thứ tự các trang.

Faculty và Student tiếp tục sử dụng những Portal đơn giản, đúng phạm vi quyền hạn.

Kiến trúc backend, Domain Model, CSV, SQL Server, Authentication, Authorization và các Repository chuyên biệt được bảo toàn.

Sau khi hoàn thành UX01–UX05 và đạt các điều kiện nghiệm thu, hệ thống được đóng băng mã nguồn để phục vụ báo cáo Assignment Part 1 và Part 2.

Mục tiêu cuối cùng là xây dựng một hệ thống không chỉ đúng về kỹ thuật mà còn dễ hiểu, dễ sử dụng, có khả năng bảo trì và phù hợp với người dùng thực tế.