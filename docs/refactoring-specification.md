# SOFTWARE REFACTORING SPECIFICATION
# STUDENT INFORMATION MANAGEMENT SYSTEM (SIMS)

## Architecture Refactoring & Lecturer Feedback Refinement

---

## 1. Thông tin dự án

| Nội dung | Thông tin |
|---|---|
| Project Name | Student Information Management System |
| Project Abbreviation | SIMS |
| Document | Software Refactoring Specification |
| Document Version | 2.0 |
| Baseline Source Code | SIMS.0(1).zip |
| Unit | Unit 20 – Applied Programming and Design Principles |
| Framework | ASP.NET Core MVC |
| Programming Language | C# |
| Runtime | .NET 10 |
| Academic Data Storage | CSV |
| Identity Database | SQL Server |
| Authentication | ASP.NET Core Identity |
| Testing Framework | xUnit |
| User Roles | Administrator, Faculty, Student |
| Refactoring Approach | Incremental Refactoring |
| Development Phases | RF01 – RF06 |
| Scope Status | Approved Design Direction |

Tài liệu này áp dụng riêng cho hệ thống SIMS.0 mới nhất, không áp dụng cho hệ thống SIMS 2.0 đã được phát triển trước đây.

# 2. Giới thiệu và mục đích refactor

Student Information Management System là ứng dụng web hỗ trợ quản lý thông tin sinh viên, chương trình đào tạo, môn học, tài khoản người dùng, lớp học, thời khóa biểu và kết quả học tập.

Hệ thống hiện tại đã xây dựng được nền tảng nghiệp vụ tương đối đầy đủ, kết hợp ASP.NET Core MVC, CSV, SQL Server và ASP.NET Core Identity.

Tuy nhiên, qua quá trình đánh giá mã nguồn và tiếp nhận góp ý của giảng viên, một số nghiệp vụ cần được tổ chức lại để phù hợp hơn với cách vận hành thực tế của hệ thống quản lý sinh viên.

Các vấn đề chính bao gồm:

- Chưa phân biệt rõ Class và Class Section.
- Chưa hỗ trợ một lớp sinh viên có nhiều môn học theo mô hình lớp chung.
- Việc thêm sinh viên đang thực hiện tại từng Class Section.
- Giao diện quản lý kỳ học và lớp học phần đang được gộp chung.
- Chức năng tạo lịch học chưa được tách thành nghiệp vụ độc lập.
- Một số biểu mẫu yêu cầu nhập thủ công mã dữ liệu đã tồn tại.
- Dữ liệu CSV hiện hành chưa đủ để trình diễn toàn bộ quy trình nghiệp vụ.
- Một số Controller, Interface và Repository đang đảm nhận nhiều trách nhiệm.
- Luồng sử dụng giữa các trang chưa được tổ chức tối ưu.
- Cấu trúc Sidebar chưa phản ánh đầy đủ các nhóm nghiệp vụ.
- Tài liệu thiết kế và kiểm thử cần được đồng bộ với mã nguồn sau khi refactor.

Mục tiêu của đợt nâng cấp là giải quyết những vấn đề trên mà không mở rộng hệ thống sang các nghiệp vụ ngoài phạm vi Assignment.

# 3. Căn cứ thực hiện

## 3.1. Yêu cầu Assignment

Dự án tiếp tục tuân thủ yêu cầu của Unit 20 – Applied Programming and Design Principles.

Ba nhóm yêu cầu chức năng chính của Assignment bao gồm:

1. Student Registration.
2. Course Management.
3. User Authentication and Authorization.

Các yêu cầu phi chức năng bao gồm:

- Scalability.
- Performance.
- Security.
- Usability.
- Accessibility.
- Reliability.

Các trọng tâm kỹ thuật và học thuật bao gồm:

- Object-Oriented Programming.
- Class Relationships.
- SOLID Principles.
- Clean Coding Techniques.
- Data Structures and Algorithms.
- Design Patterns.
- Large Dataset Processing.
- Automated Testing.

Hệ thống phải tiếp tục sử dụng ASP.NET Core và CSV để xử lý dữ liệu nghiệp vụ. SQL Server được duy trì cho xác thực và quản lý tài khoản theo định hướng công nghệ đã thống nhất.

## 3.2. Tổng hợp ý kiến của giảng viên

| ID | Ý kiến giảng viên | Hướng xử lý |
|---|---|---|
| LF01 | Rà soát luồng chạy của website | Tổ chức lại quy trình nghiệp vụ và kiểm thử xuyên suốt ba vai trò. |
| LF02 | Nên có dữ liệu mẫu trong CSV | Xây dựng bộ dữ liệu demo có liên kết đầy đủ. |
| LF03 | Không nhập tay thông tin đã có, sử dụng Dropdown | Thay các trường nhập mã bằng Select, Searchable Dropdown và Student Picker. |
| LF04 | Một lớp học có thể học nhiều môn | Bổ sung Class và quan hệ một-nhiều với Class Section. |
| LF05 | Tách giao diện Classes và Terms | Tạo hai trang quản lý và Controller độc lập. |
| LF06 | Tạo Class có thể thêm sinh viên, tách khỏi Class Section | Chuyển quản lý thành viên sang cấp Class. |
| LF07 | Tách phần tạo lịch học thành chức năng riêng | Chuyển toàn bộ quản lý lịch sang Timetable. |
| LF08 | Rà soát SOLID và Single Responsibility | Refactor Controller, Service, Interface và Repository theo trách nhiệm. |

## 3.3. Các quyết định cải thiện bổ sung đã thống nhất

Ngoài các yêu cầu trực tiếp của giảng viên, dự án thống nhất thực hiện:

- Tách các nhóm nghiệp vụ thành những trang độc lập phù hợp.
- Tổ chức Sidebar theo nhóm chức năng.
- Tách Academic Records thành trang riêng.
- Tách Import Data và Export Data về mặt giao diện.
- Bổ sung My Class cho Student.
- Tách My Students và Academic Results cho Faculty.
- Chuẩn hóa Page Header, Filter Bar, Data Table, Form và Details Page.
- Cải thiện điều hướng giữa các nghiệp vụ liên quan.
- Cập nhật UML, tài liệu thiết kế và bằng chứng kiểm thử.

Các quyết định này là cải tiến tổ chức chức năng hiện có, không phải mở rộng thành những module nghiệp vụ mới.

# 4. Đánh giá mã nguồn nền tảng

## 4.1. Công nghệ hiện tại

| Thành phần | Công nghệ |
|---|---|
| Language | C# |
| Web Framework | ASP.NET Core MVC |
| Runtime | .NET 10 |
| View Engine | Razor |
| Frontend | HTML, CSS, JavaScript |
| Academic Storage | CSV |
| Identity Storage | SQL Server |
| ORM | Entity Framework Core |
| Authentication | ASP.NET Core Identity |
| Authorization | Role-Based Authorization |
| Testing | xUnit |
| Dependency Management | Dependency Injection |

Không thay đổi công nghệ nếu không có lý do kỹ thuật bắt buộc.

## 4.2. Cấu trúc nghiệp vụ hiện tại

Mã nguồn hiện có các nhóm chức năng:

- Student Management.
- Academic Program Management.
- Course Management.
- Student Course Assignment.
- Academic Term Management.
- Class Section Management.
- Faculty Assignment.
- Section Enrollment.
- Timetable.
- Academic Results.
- User Account Management.
- Bulk Account Creation.
- CSV Import and Export.
- Authentication and Authorization.

Các chức năng đã triển khai phải được bảo toàn về mục đích nghiệp vụ, ngoại trừ những chức năng được xác định cần thay thế do mô hình Class mới.

## 4.3. Các vấn đề phát hiện trong mã nguồn

| Tệp mã nguồn | Hiện trạng và vấn đề |
|---|---|
| Academics/Scheduling.cs | Section liên kết trực tiếp với Term, Course và Faculty; chưa có Class độc lập. |
| Academics/Records.cs | Student Course Assignment được lưu riêng trong Enrollment. Cần rà soát khi chuyển sang phân lớp theo Class. |
| Controllers/SectionsController.cs | Gộp quản lý Term, Section, Faculty, sinh viên và lịch học. |
| Controllers/AcademicPortals.cs | Chứa nhiều Controller và các nghiệp vụ Faculty, Student. |
| Infrastructure/CsvAcademicRecords.cs | Quản lý nhiều bảng dữ liệu, khởi tạo CSV và nhiều quy tắc nghiệp vụ. |
| Infrastructure/CsvSchedulingRecords.cs | Là một phần của partial class CsvAcademicRecords, chứa nhiều trách nhiệm học vụ. |
| Infrastructure/CsvAcademicResults.cs | Tiếp tục triển khai kết quả học tập trong cùng CsvAcademicRecords. |
| Infrastructure/CsvRecordDeletion.cs | Các quy tắc xóa dữ liệu phải được cập nhật theo quan hệ Class mới. |
| Views/Sections/Create.cshtml | Yêu cầu nhập thủ công CourseCode và FacultyEmail. |
| Views/Sections/Details.cshtml | Thêm sinh viên và quản lý lịch trực tiếp tại Section Details. |
| Views/Sections/Meeting.cshtml | Biểu mẫu tạo lịch nằm trong module Sections. |
| Views/DataExchange/Index.cshtml | Import và Export được gộp chung một trang. |
| Views/Shared/_Layout.cshtml | Sidebar chưa có cấu trúc điều hướng theo mô hình mục tiêu. |
| Program.cs | Ba interface nghiệp vụ sử dụng chung một implementation CsvAcademicRecords. |
| docs/verification.md | Kết quả kiểm thử trong tài liệu chưa đồng bộ với báo cáo TRX mới nhất. |

## 4.4. Baseline kiểm thử

Báo cáo TRX mới nhất trong ZIP là:

`Sims.Tests/TestResults/sims-record-deletion.trx`

Thời điểm hoàn tất được ghi nhận: 02/12/2026, 06:00:21, UTC+7.

| Kết quả | Số lượng |
|---|---:|
| Total Tests | 21 |
| Passed | 21 |
| Failed | 0 |
| Skipped | 0 |

Kết quả này là bằng chứng kiểm thử đã được lưu trong ZIP, không phải kết quả chạy lại sau refactor.

Bộ kiểm thử hiện hành phải được chạy lại trước khi sửa mã nguồn để xác nhận baseline thực tế trong môi trường phát triển.

Các bài kiểm thử phụ thuộc vào mô hình Section cũ được phép cập nhật khi nghiệp vụ thay đổi, nhưng không được xóa hoặc vô hiệu hóa test chỉ để đạt kết quả PASS.

# 5. Phạm vi refactoring chính thức

Hệ thống tiếp tục giới hạn trong sáu module chức năng.

| ID | Module | Phạm vi |
|---|---|---|
| M01 | Student Management | Quản lý hồ sơ sinh viên. |
| M02 | Course Management | Quản lý chương trình và môn học. |
| M03 | Academic Scheduling | Kỳ học, lớp, học phần, phân công giảng viên và thời khóa biểu. |
| M04 | Account Management | Tài khoản, xác thực, phân quyền và mật khẩu. |
| M05 | Academic Records | Kết quả học tập cơ bản. |
| M06 | Data Processing | Xử lý CSV và tập dữ liệu lớn. |

Refactoring không được làm tăng số lượng module nghiệp vụ ngoài sáu module trên.

Việc tách một module thành nhiều trang, Controller hoặc Service là thay đổi cấu trúc nội bộ, không phải bổ sung module mới.

# 6. Thiết kế lại Domain Model

## 6.1. Phân biệt các khái niệm nghiệp vụ

| Entity | Trách nhiệm |
|---|---|
| AcademicProgram | Đại diện chương trình đào tạo. |
| Student | Đại diện hồ sơ sinh viên. |
| Course | Đại diện danh mục môn học. |
| AcademicTerm | Đại diện kỳ học. |
| StudentClass | Đại diện một nhóm sinh viên trong một kỳ học. |
| ClassEnrollment | Đại diện quan hệ sinh viên thuộc lớp. |
| ClassSection | Đại diện một môn học được tổ chức cho một lớp. |
| ClassMeeting | Đại diện lịch học định kỳ của Class Section. |
| AcademicResult | Đại diện kết quả học tập của sinh viên theo Section. |
| SimsUser | Đại diện tài khoản xác thực và phân quyền. |

Có thể sử dụng tên `StudentClass` trong C# để tránh nhầm lẫn với khái niệm class trong lập trình.

Các entity `Term` và `Section` hiện có được phép giữ nguyên tên hoặc đổi tên có kiểm soát. Không bắt buộc đổi toàn bộ tên nếu việc đó không mang lại lợi ích thiết kế.

## 6.2. Mô hình hiện tại

Trong mô hình hiện tại:

- Một Section thuộc một Term.
- Một Section có một Course.
- Một Section có một Faculty.
- Sinh viên được thêm trực tiếp vào từng Section.
- Mỗi Section có danh sách lịch học riêng.

Hạn chế:

Nếu lớp IT2601 học ba môn, Administrator phải tạo ba Section và thêm sinh viên lặp lại ở từng Section.

Mô hình này chưa thể hiện lớp sinh viên như một thực thể nghiệp vụ độc lập.

## 6.3. Mô hình mục tiêu

Mô hình sau refactor được tổ chức như sau:

```text
Academic Program
    |
    +-- Students
    |
    +-- Courses
    |
    +-- Classes
           |
           +-- Class Enrollments
           |      |
           |      +-- Students
           |
           +-- Class Sections
                  |
                  +-- Course
                  +-- Faculty Account
                  +-- Class Meetings
                  +-- Academic Results

Academic Term
    |
    +-- Classes
```

Ví dụ nghiệp vụ:

Class IT2601 thuộc chương trình Information Technology và kỳ học 2026-T2.

Class có 20 sinh viên.

Class được tổ chức ba môn học:

- Programming – Faculty A.
- Database Design – Faculty B.
- Web Development – Faculty C.

Hệ thống tạo ba Class Sections tương ứng.

Danh sách 20 sinh viên được quản lý một lần tại Class, không phải thêm lại vào từng Section.

## 6.4. Quan hệ giữa các thực thể

| Thực thể A | Quan hệ | Thực thể B |
|---|---|---|
| AcademicProgram | 1:N | Student |
| AcademicProgram | 1:N | Course |
| AcademicProgram | 1:N | StudentClass |
| AcademicTerm | 1:N | StudentClass |
| StudentClass | 1:N | ClassEnrollment |
| Student | 1:N | ClassEnrollment |
| StudentClass | 1:N | ClassSection |
| Course | 1:N | ClassSection |
| Faculty Account | 1:N | ClassSection |
| ClassSection | 1:N | ClassMeeting |
| ClassSection | 1:N | AcademicResult |
| Student | 1:N | AcademicResult |
| Student | 1:0..1 | Student Account |

ClassEnrollment đóng vai trò liên kết giữa Student và StudentClass.

Một sinh viên có thể thuộc nhiều lớp ở các kỳ học khác nhau nhưng chỉ được thuộc một Class trong cùng một Academic Term.

## 6.5. Quy tắc thiết kế đã chốt

- Một Class thuộc một Academic Program.
- Một Class thuộc một Academic Term.
- Một Class có thể chứa nhiều sinh viên.
- Một Class có thể tổ chức nhiều môn học.
- Mỗi Class Section đại diện cho một môn của Class.
- Mỗi Class Section được phân công một giảng viên.
- Một Course không được tạo trùng Section trong cùng Class.
- Một Section có thể có nhiều lịch học.
- Danh sách sinh viên của Section được truy xuất từ Class Enrollment.
- Kết quả học tập được lưu riêng theo Student và Section.
- Không xây dựng cơ chế học ghép lớp, học lại ở lớp khác hoặc tự chọn học phần trong phiên bản hiện tại.

# 7. Thiết kế lại cấu trúc CSV

## 7.1. Hiện trạng dữ liệu

Thư mục `Sims/App_Data/` hiện có chín tệp CSV nghiệp vụ.

| Tệp CSV | Số bản ghi trong ZIP |
|---|---:|
| programs.csv | 3 |
| students.csv | 0 |
| courses.csv | 0 |
| enrollments.csv | 0 |
| terms.csv | 0 |
| sections.csv | 0 |
| section-enrollments.csv | 0 |
| meetings.csv | 0 |
| academic-records.csv | 0 |

Phần lớn dữ liệu hiện hành đang ở trạng thái rỗng, không đủ để trình diễn luồng nghiệp vụ.

Ngoài ra, ZIP có thư mục dữ liệu reset và các tập dữ liệu kiểm thử hiệu năng. Các dữ liệu này phải được giữ riêng, không tự động đưa trở lại dữ liệu vận hành.

## 7.2. Cấu trúc CSV mục tiêu

| Tệp | Quyết định |
|---|---|
| programs.csv | Giữ lại, chuẩn hóa schema nếu cần. |
| students.csv | Giữ lại. |
| courses.csv | Giữ lại. |
| terms.csv | Giữ lại. |
| classes.csv | Thêm mới. |
| class-enrollments.csv | Thêm mới. |
| sections.csv | Bổ sung quan hệ ClassId, loại bỏ TermCode nếu đã được suy ra từ Class. |
| meetings.csv | Giữ cấu trúc cơ bản, cập nhật quy tắc nghiệp vụ. |
| academic-records.csv | Giữ cấu trúc cơ bản, cập nhật kiểm tra quan hệ. |
| enrollments.csv | Chuyển đổi hoặc lưu trữ dưới dạng legacy. |
| section-enrollments.csv | Chuyển đổi và loại khỏi nguồn dữ liệu vận hành chính. |

Mô hình đích sử dụng chín nhóm dữ liệu CSV nghiệp vụ chính.

## 7.3. Academic Programs

```csv
Code,Name,IsActive
```

Chức năng:

- Quản lý chương trình đào tạo.
- Kiểm tra điều kiện đăng ký sinh viên.
- Kiểm tra điều kiện lựa chọn môn học.
- Kiểm tra điều kiện tạo Class.

Cần tiếp tục hỗ trợ đọc schema cũ chỉ có Code và Name trong quá trình chuyển đổi.

## 7.4. Students

```csv
Id,Name,Email,BirthDate,ProgramCode,AcademicRecord,IsActive
```

Giữ lại thông tin hồ sơ hiện tại.

Trường AcademicRecord dạng văn bản được giữ để bảo toàn thông tin hồ sơ cũ, nhưng không sử dụng thay thế cho Academic Results có cấu trúc.

## 7.5. Courses

```csv
Code,Title,ProgramCode,IsActive
```

Mỗi Course thuộc một Academic Program.

Course đang đóng không được tổ chức cho Class mới. Dữ liệu học tập đã tồn tại phải được bảo toàn.

## 7.6. Academic Terms

```csv
Code,Name,StartDate,EndDate
```

Ngày tháng sử dụng định dạng chuẩn thống nhất với mã nguồn hiện tại.

## 7.7. Classes

Tệp mới:

```csv
Id,Code,Name,ProgramCode,TermCode
```

Trong đó:

- Id là Guid định danh nội bộ.
- Code là mã lớp.
- Name là tên lớp.
- ProgramCode liên kết chương trình đào tạo.
- TermCode liên kết kỳ học.

Mã lớp không được trùng trong cùng kỳ học.

## 7.8. Class Enrollments

Tệp mới:

```csv
ClassId,StudentId
```

Đây là nguồn dữ liệu chính xác định sinh viên thuộc lớp.

Cặp ClassId và StudentId phải duy nhất.

Hệ thống không duy trì danh sách sinh viên lặp lại trong từng Section.

## 7.9. Class Sections

Schema mục tiêu:

```csv
Id,Code,ClassId,CourseCode,FacultyId
```

Trong đó:

- ClassId liên kết Class.
- CourseCode liên kết Course.
- FacultyId liên kết tài khoản Identity có vai trò Faculty.

TermCode được xác định thông qua Class để tránh lưu trùng dữ liệu.

Section ID hiện có phải được bảo toàn trong quá trình chuyển đổi nếu Section đó đã có lịch học hoặc kết quả học tập.

## 7.10. Class Meetings

```csv
Id,SectionId,Day,Start,End,Room
```

Không cần lưu thêm ClassId, CourseCode, FacultyId hoặc TermCode trong Meeting vì có thể truy xuất thông qua Section và Class.

## 7.11. Academic Results

```csv
Id,StudentId,SectionId,Result,Remarks,UpdatedBy,UpdatedAtUtc
```

Giữ nguyên thang đánh giá Pass và Fail hiện tại.

Trạng thái chưa nhập kết quả được biểu diễn bằng việc chưa có bản ghi tương ứng, không mặc định là Fail.

## 7.12. Xử lý Enrollment cũ

Hiện tại `enrollments.csv` lưu quan hệ Student–Course, còn `section-enrollments.csv` lưu quan hệ Student–Section.

Sau refactor:

- ClassEnrollment là nguồn danh sách sinh viên.
- ClassSection là nguồn danh sách môn được tổ chức cho lớp.
- Danh sách môn học của sinh viên được xác định từ ClassEnrollment kết hợp ClassSection.
- Không ghi đồng thời cùng một quan hệ học tập vào nhiều bảng CSV.

Chức năng Assign Course thủ công tại Student Details được thay thế bằng luồng phân lớp và tổ chức môn học cho Class.

Các lượt gán môn cũ chưa có Class hoặc Section tương ứng phải được đưa vào báo cáo chuyển đổi để xử lý, không tự động xóa hoặc suy diễn sai lớp.

Không duy trì hai cơ chế gán môn song song trong mô hình đích.

## 7.13. Chuyển đổi dữ liệu an toàn

Quá trình chuyển đổi phải tuân thủ:

1. Sao lưu toàn bộ dữ liệu CSV và SQL Server cần thiết.
2. Kiểm tra schema hiện tại.
3. Kiểm tra các quan hệ tham chiếu.
4. Xác định các Section có thể liên kết vào Class.
5. Tạo Class và ClassEnrollment.
6. Chuyển đổi Section sang ClassId.
7. Bảo toàn SectionId và MeetingId.
8. Bảo toàn Academic Results.
9. Đối chiếu dữ liệu trước và sau chuyển đổi.
10. Chỉ kích hoạt schema mới sau khi kiểm tra thành công.

Không tự động gộp các Section chỉ vì chúng cùng chương trình đào tạo hoặc kỳ học.

Nếu các Section cũ có danh sách sinh viên khác nhau hoặc không đủ thông tin xác định lớp chung, quá trình chuyển đổi phải báo cáo dữ liệu chưa thể ánh xạ để Administrator hoặc Developer xử lý.

Vì danh sách sinh viên của Class sẽ áp dụng cho tất cả Section, tuyệt đối không tự động hợp nhất roster theo cách làm thay đổi lịch sử học tập.

Các tệp legacy chỉ được đưa ra khỏi thư mục dữ liệu vận hành sau khi đã sao lưu và xác minh thành công.

Quá trình chuyển đổi phải có khả năng chạy lại an toàn và có phương án phục hồi khi thất bại.

# 8. Refactor chức năng Administrator

## 8.1. Dashboard

Dashboard hiển thị thông tin tổng quan của hệ thống:

- Tổng số sinh viên.
- Tổng số sinh viên đang hoạt động.
- Tổng số môn học.
- Tổng số giảng viên.
- Tổng số Class.
- Tổng số Class Section.
- Kỳ học hiện tại.
- Lịch học sắp tới.
- Quick Actions.

Các chỉ số Class và Class Section phải được phân biệt rõ.

Không sử dụng dữ liệu thống kê giả lập cố định trong giao diện thực tế.

## 8.2. Students

Trang Students phụ trách hồ sơ sinh viên.

Chức năng:

- Register Student.
- View Students.
- Student Details.
- Edit Student.
- Activate/Deactivate Student.
- Search and Filter.
- Pagination.
- Delete Student khi không còn dữ liệu tham chiếu và đáp ứng quy tắc hiện hành.

Student Details hiển thị:

- Personal Information.
- Academic Program.
- Student Status.
- Linked Account.
- Classes.
- Courses.
- Academic Records.

Các môn học được truy xuất theo mô hình Class mới.

Không tiếp tục yêu cầu Administrator gán lặp lại từng môn cho sinh viên tại Student Details.

Có thể cung cấp liên kết Add to Class để chuyển sang trang quản lý Class với sinh viên được chọn sẵn.

## 8.3. User Accounts

Giữ nguyên chức năng quản lý tài khoản hiện có:

- Xem danh sách tài khoản.
- Tìm kiếm và lọc.
- Tạo tài khoản Student.
- Tạo tài khoản Faculty.
- Cấp tài khoản hàng loạt.
- Liên kết tài khoản với sinh viên.
- Reset Password.
- Change Password.
- Activate/Deactivate Account.
- First Login Password Change.
- Kiểm soát phiên đăng nhập.
- Xóa tài khoản khi không còn quan hệ phụ thuộc.

Cải thiện việc lựa chọn sinh viên bằng Searchable Student Picker.

Faculty tiếp tục được quản lý thông qua User Accounts, không tạo module Faculty Management độc lập.

Chỉ tài khoản Faculty hợp lệ và đang hoạt động được sử dụng cho phân công giảng dạy mới.

Việc vô hiệu hóa tài khoản không được làm mất lịch sử giảng dạy hoặc kết quả học tập.

## 8.4. Academic Programs

Trang độc lập phụ trách:

- Create Program.
- View Programs.
- Edit Program.
- Activate/Deactivate Program.
- Search Programs.
- Delete Program khi không còn dữ liệu tham chiếu.

Không xây dựng Department Management.

Program được sử dụng làm nguồn dữ liệu Dropdown cho Students, Courses và Classes.

## 8.5. Courses

Trang độc lập phụ trách:

- Create Course.
- View Courses.
- Course Details.
- Edit Course.
- Open/Close Course.
- Search and Filter Courses.
- Delete Course khi hợp lệ.

Course Details có thể hiển thị các Class Section liên quan dưới dạng dữ liệu tổng hợp.

Không xử lý việc thêm sinh viên vào lớp hoặc tạo lịch trực tiếp tại Course Details.

## 8.6. Academic Terms

Tách Academic Terms khỏi SectionsController và trang Classes & Terms hiện tại.

Chức năng:

- Create Term.
- View Terms.
- Term Details.
- Edit Term.
- Delete Term khi không có Class liên quan.

Thông tin Term:

- Term Code.
- Term Name.
- Start Date.
- End Date.

Quy tắc:

- Mã kỳ học phải duy nhất.
- Ngày bắt đầu không được sau ngày kết thúc.
- Không xóa kỳ học còn Class tham chiếu.
- Việc thay đổi thời gian kỳ học phải kiểm tra lại các lịch học thuộc kỳ đó.
- Tiếp tục hỗ trợ kiểm tra xung đột giữa các kỳ học có thời gian chồng lấn.

Term Details có thể hiển thị số Class, số Section và liên kết View Classes.

Không thực hiện tạo Section hoặc tạo lịch học trong module Terms.

## 8.7. Classes

Đây là module giao diện mới được xây dựng từ việc tái cấu trúc Academic Scheduling.

Chức năng:

- Create Class.
- View Classes.
- Class Details.
- Edit Class.
- Add Students.
- Remove Students.
- Search and Filter Classes.
- Delete Class khi không còn dữ liệu phụ thuộc.

### Create Class

Biểu mẫu bao gồm:

| Trường | Phương thức nhập |
|---|---|
| Class Code | Text Input |
| Class Name | Text Input |
| Academic Program | Dropdown |
| Academic Term | Dropdown |
| Students | Searchable Multi-select Student Picker |

Administrator có thể tạo Class cùng danh sách sinh viên ban đầu hoặc tạo Class trước rồi thêm sinh viên sau.

Danh sách sinh viên phải được lọc theo Academic Program.

Không tải toàn bộ 100.000 sinh viên vào trình duyệt.

Student Picker phải hỗ trợ tìm kiếm và phân trang từ server.

### Class Details

Tổ chức thành bốn tab:

1. Overview.
2. Students.
3. Sections.
4. Schedule.

Overview:

- Thông tin Class.
- Academic Program.
- Academic Term.
- Số lượng sinh viên.
- Số lượng Section.

Students:

- Danh sách sinh viên thuộc Class.
- Add Students.
- Remove Students.
- Search and Pagination.

Sections:

- Danh sách môn học được tổ chức.
- Giảng viên phụ trách.
- Liên kết quản lý Class Sections.

Schedule:

- Thời khóa biểu tổng hợp của Class.
- Liên kết đến trang Timetable.

Các tab Sections và Schedule chủ yếu hiển thị dữ liệu tổng hợp, không lặp lại toàn bộ chức năng chỉnh sửa của module chuyên biệt.

### Quy tắc Class Enrollment

- Sinh viên phải tồn tại.
- Sinh viên phải đang hoạt động khi được thêm mới.
- Sinh viên phải thuộc chương trình đào tạo tương ứng.
- Không thêm trùng sinh viên.
- Sinh viên không được thuộc hai Class trong cùng một kỳ.
- Kiểm tra xung đột lịch với các lớp thuộc kỳ khác có thời gian chồng lấn.
- Việc thêm nhiều sinh viên phải được kiểm tra trước khi ghi dữ liệu.
- Không loại sinh viên khỏi Class nếu thao tác làm mất quan hệ với Academic Results đã tồn tại.
- Không xóa lịch sử học tập.
- Thay đổi Program hoặc Term của Class phải bị giới hạn nếu đã có sinh viên, Section hoặc kết quả liên quan.

### Quy tắc xóa Class

Không xóa Class nếu vẫn còn:

- Class Enrollment.
- Class Section.
- Class Meeting thông qua Section.
- Academic Result liên quan.

Không sử dụng xóa dây chuyền để xóa lịch sử học tập.

## 8.8. Class Sections

Class Sections quản lý việc tổ chức môn học cho Class và phân công giảng viên.

Chức năng:

- View Class Sections.
- Create Class Section.
- Create Multiple Class Sections.
- Section Details.
- Edit Section Code.
- Change Assigned Faculty.
- Search and Filter.
- Delete Section khi không còn dữ liệu phụ thuộc.

### Tạo Class Sections

Quy trình:

1. Chọn Academic Term.
2. Chọn Class thuộc Term.
3. Hệ thống xác định Academic Program của Class.
4. Hiển thị danh sách Course hợp lệ.
5. Administrator chọn một hoặc nhiều Course.
6. Chọn Faculty phụ trách từng Course.
7. Hệ thống kiểm tra dữ liệu.
8. Tạo các Section tương ứng.

Ví dụ:

| Selected Course | Assigned Faculty |
|---|---|
| Programming | Faculty A |
| Database Design | Faculty B |
| Web Development | Faculty C |

Kết quả là ba Class Sections cùng thuộc một Class.

Sinh viên của mỗi Section được xác định từ Class Enrollment.

### Section Details

Hiển thị:

- Section Code.
- Class.
- Academic Term.
- Course.
- Faculty.
- Student Count.
- Student Roster.
- Academic Results Summary.
- Schedule Summary.

Không có chức năng thêm hoặc loại sinh viên trực tiếp khỏi Section.

Không có biểu mẫu tạo Meeting trong Section Details.

Có thể cung cấp nút Manage Class Students và Manage Schedule để chuyển sang module phù hợp.

### Quy tắc Class Section

- Class phải tồn tại.
- Course phải tồn tại và thuộc chương trình tương ứng.
- Course phải đang mở khi tổ chức Section mới.
- Faculty phải hợp lệ.
- Không tạo hai Section cho cùng Course trong một Class.
- Thay đổi Faculty phải kiểm tra xung đột lịch.
- Không thay đổi Class hoặc Course tùy ý nếu Section đã có lịch hoặc kết quả học tập.
- Không xóa Section đã có Academic Results.
- Không xóa Section đang có lịch học nếu chưa xử lý các lịch liên quan.

Việc Class đang có sinh viên không đồng nghĩa Section có danh sách Enrollment độc lập cần xóa. Điều kiện xóa phải được điều chỉnh theo mô hình mới thay vì giữ nguyên máy móc quy tắc Section Enrollment cũ.

## 8.9. Timetable

Tách toàn bộ quản lý lịch học khỏi SectionsController.

Timetable trở thành chức năng độc lập bao gồm xem và quản lý lịch.

### Chức năng

- View Weekly Timetable.
- View Monthly Timetable nếu đã có.
- View Schedule List.
- Create Schedule.
- Edit Schedule.
- Delete Schedule.
- Filter by Academic Term.
- Filter by Class.
- Filter by Class Section.
- Filter by Faculty.
- Schedule Conflict Detection.

Các chế độ hiển thị hiện có không cần loại bỏ nếu đang hoạt động tốt.

### Create Schedule

| Trường | Phương thức nhập |
|---|---|
| Academic Term | Dropdown |
| Class | Cascading Dropdown |
| Class Section | Cascading Dropdown |
| Course | Tự động hiển thị |
| Faculty | Tự động hiển thị |
| Day of Week | Dropdown |
| Start Time | Time Picker |
| End Time | Time Picker |
| Room | Dropdown |

Danh sách Class phụ thuộc vào Academic Term.

Danh sách Class Section phụ thuộc vào Class.

Course và Faculty được xác định từ Section, không nhập lại.

Danh sách phòng có thể lấy từ cấu hình đơn giản.

Không xây dựng Room Management độc lập.

### Quy tắc kiểm tra xung đột

| ID | Quy tắc |
|---|---|
| SCH01 | Không trùng lịch của cùng Section. |
| SCH02 | Không trùng lịch giữa các Section thuộc cùng Class, kể cả Class chưa có sinh viên. |
| SCH03 | Không trùng phòng học. |
| SCH04 | Không trùng lịch giảng viên. |
| SCH05 | Không trùng lịch của sinh viên giữa các kỳ có thời gian chồng lấn. |
| SCH06 | Start Time phải trước End Time. |
| SCH07 | Ngày học phải xuất hiện trong khoảng thời gian của Term. |
| SCH08 | Cho phép hai ca học liền nhau không chồng lấn. |
| SCH09 | Khi chỉnh sửa, bỏ qua chính Meeting đang được chỉnh sửa. |
| SCH10 | Kiểm tra lại lịch khi thay đổi Faculty, Term hoặc thành viên Class. |

Tất cả kiểm tra xung đột phải được thực hiện tại backend trước khi lưu.

Không chỉ dựa vào JavaScript hoặc dữ liệu Dropdown.

## 8.10. Academic Records

Tách trang tra cứu kết quả học tập dành cho Administrator.

Chức năng:

- View Academic Results.
- Search Student Results.
- Filter by Academic Term.
- Filter by Class.
- Filter by Course.
- Filter by Result.
- View Result Details.
- Pagination.

Administrator có quyền xem toàn bộ dữ liệu kết quả nhưng không trực tiếp nhập thay Faculty.

Thang kết quả giữ nguyên:

- Pass.
- Fail.

Không bổ sung GPA, xét tốt nghiệp hoặc phê duyệt điểm nhiều cấp.

## 8.11. Import Data

Tách Import thành trang riêng.

Chức năng:

- Download Student CSV Template.
- Upload Student CSV.
- Validate CSV.
- Preview Import.
- Detect Duplicate Records.
- Confirm Import.
- Display Import Results.

Quy trình nhập tài khoản hàng loạt vẫn thuộc User Accounts.

Không tự động tạo tài khoản khi nhập hồ sơ sinh viên nếu Administrator chưa thực hiện quy trình cấp tài khoản.

## 8.12. Export Data

Tách Export thành trang riêng.

Chức năng:

- Export Students CSV.
- Export Courses CSV.
- Hiển thị mô tả loại dữ liệu trước khi xuất.
- Kiểm soát quyền truy cập.
- Đảm bảo Unicode và định dạng CSV hợp lệ.
- Bảo vệ dữ liệu xuất khỏi CSV Formula Injection.

Không bổ sung Excel hoặc PDF Export.

# 9. Refactor Faculty Portal

## 9.1. Dashboard

Hiển thị:

- Assigned Class Sections.
- Assigned Classes.
- Total Students.
- Upcoming Teaching Schedule.
- Quick Actions.

Số lượng sinh viên phải được tính theo số sinh viên duy nhất trong phạm vi giảng dạy, tránh đếm trùng khi Faculty phụ trách nhiều môn của cùng Class.

## 9.2. My Classes

Hiển thị các Class mà Faculty có ít nhất một Section được phân công.

Class Details của Faculty chỉ hiển thị những Section mà Faculty phụ trách.

Faculty được xem:

- Class Information.
- Assigned Courses.
- Student Roster.
- Teaching Schedule.
- Liên kết Academic Results.

Không được chỉnh sửa Class Enrollment hoặc tổ chức môn học.

## 9.3. My Students

Trang độc lập phục vụ tra cứu sinh viên thuộc phạm vi giảng dạy.

Chức năng:

- View Assigned Students.
- Search Students.
- Filter by Class.
- Filter by Assigned Section.
- View Student Details.

Không cho phép truy cập thông tin sinh viên nằm ngoài các Section đang được phân công.

Chỉ hiển thị các thông tin cá nhân cần thiết cho mục đích giảng dạy.

## 9.4. My Timetable

Hiển thị thời khóa biểu giảng dạy cá nhân.

Faculty không được:

- Tạo lịch học.
- Chỉnh sửa lịch.
- Xóa lịch.
- Truy cập lịch riêng tư nằm ngoài phạm vi được phân công.

## 9.5. Academic Results

Trang độc lập phục vụ nhập và chỉnh sửa kết quả học tập.

Quy trình:

1. Faculty lựa chọn Class.
2. Lựa chọn Section được phân công.
3. Hệ thống truy xuất sinh viên từ Class Enrollment.
4. Hiển thị kết quả hiện tại.
5. Faculty lựa chọn Pass hoặc Fail.
6. Nhập Remarks nếu cần.
7. Lưu kết quả.
8. Student được xem kết quả đã lưu.

Có thể cập nhật từng sinh viên hoặc lưu nhiều kết quả trong một thao tác nếu bảo đảm validation và tính toàn vẹn dữ liệu.

Không bắt buộc xây dựng quy trình nhập điểm hàng loạt bằng CSV.

# 10. Refactor Student Portal

## 10.1. Dashboard

Hiển thị:

- Academic Program.
- Current Class.
- Current Academic Term.
- Number of Courses.
- Upcoming Classes.
- Academic Results Summary.
- Quick Actions.

Mọi dữ liệu phải được truy xuất từ tài khoản Student đang đăng nhập.

## 10.2. My Class

Trang mới trong Student Portal.

Hiển thị:

- Class Code.
- Class Name.
- Academic Program.
- Academic Term.
- Class Size.
- Course List.
- Assigned Faculty.

Nếu sinh viên chưa được phân lớp trong kỳ đang xem, hiển thị Empty State phù hợp.

Không hiển thị danh sách thông tin cá nhân hoặc kết quả học tập của những sinh viên khác.

## 10.3. My Courses

Hiển thị các môn học được xác định thông qua:

Student → ClassEnrollment → Class → ClassSection → Course.

Có thể lọc theo Academic Term.

Không cho phép Student tự đăng ký hoặc hủy môn học.

## 10.4. My Timetable

Hiển thị lịch của các Section thuộc Class mà Student tham gia.

Hỗ trợ chọn kỳ học và chế độ hiển thị phù hợp.

Không cung cấp chức năng chỉnh sửa lịch.

## 10.5. Academic Records

Hiển thị:

- Academic Term.
- Class.
- Course.
- Result.
- Remarks.
- Last Updated.

Student chỉ được xem kết quả của bản thân.

Không cho phép chỉnh sửa hoặc gửi yêu cầu thay đổi điểm trong phạm vi hiện tại.

## 10.6. My Profile

Trang hồ sơ cá nhân chỉ đọc.

Hiển thị:

- Student ID.
- Full Name.
- Email.
- Birth Date nếu phù hợp.
- Academic Program.
- Student Status.
- Current Class.

Việc cập nhật thông tin hành chính thuộc quyền Administrator.

# 11. Cấu trúc Sidebar chính thức

## 11.1. Administrator Sidebar

```text
SIMS — ADMINISTRATOR

OVERVIEW
    Dashboard

PEOPLE MANAGEMENT
    Students
    User Accounts

ACADEMIC STRUCTURE
    Academic Programs
    Courses
    Academic Terms

ACADEMIC OPERATIONS
    Classes
    Class Sections
    Timetable
    Academic Records

DATA MANAGEMENT
    Import Data
    Export Data

ACCOUNT
    Account Settings
    Sign Out
```

Tổng cộng 12 mục điều hướng nghiệp vụ.

Account Settings và Sign Out không tính vào số mục nghiệp vụ.

## 11.2. Faculty Sidebar

```text
SIMS — FACULTY

OVERVIEW
    Dashboard

TEACHING
    My Classes
    My Students
    My Timetable
    Academic Results

ACCOUNT
    Account Settings
    Sign Out
```

Tổng cộng năm mục điều hướng nghiệp vụ.

## 11.3. Student Sidebar

```text
SIMS — STUDENT

OVERVIEW
    Dashboard

MY LEARNING
    My Class
    My Courses
    My Timetable
    Academic Records

PERSONAL
    My Profile

ACCOUNT
    Account Settings
    Sign Out
```

Tổng cộng sáu mục điều hướng nghiệp vụ.

## 11.4. Nguyên tắc Sidebar

- Nhóm chức năng theo mục đích nghiệp vụ.
- Chỉ hiển thị các mục phù hợp với vai trò.
- Highlight chính xác trang hiện tại.
- Hỗ trợ mở và thu gọn Sidebar.
- Hỗ trợ màn hình nhỏ.
- Không tạo mục riêng cho Create, Edit hoặc Delete.
- Không tạo nhiều đường dẫn khác nhau dẫn đến các implementation nghiệp vụ trùng lặp.
- Các mục liên quan phải giữ trạng thái điều hướng phù hợp khi truy cập trang con.
- Kiểm tra quyền tại backend độc lập với việc hiển thị Sidebar.

# 12. Chuẩn hóa UI/UX

## 12.1. Global Layout

Giao diện sử dụng hệ thống bố cục thống nhất:

- Sidebar.
- Topbar.
- Breadcrumb.
- Page Header.
- Main Content.
- Account Menu.
- Feedback Notifications.

Giữ lại nhận diện SIMS và Design System đang có.

Không thực hiện thiết kế lại toàn bộ website chỉ vì thay đổi cấu trúc nghiệp vụ.

## 12.2. Management Page Layout

Các trang Students, Courses, Programs, Terms, Classes, Class Sections và User Accounts nên sử dụng bố cục chung:

1. Page Header.
2. Page Description.
3. Primary Action.
4. Summary Cards nếu hữu ích.
5. Search and Filter Bar.
6. Data Table.
7. Pagination.
8. Row Actions.
9. Empty State.

Không bắt buộc sử dụng Summary Cards trên tất cả trang nếu không mang lại giá trị.

## 12.3. Details Page Layout

Trang chi tiết có thể sử dụng:

- Overview.
- Related Records.
- Tabs.
- Contextual Actions.
- Back Navigation.

Một trang chi tiết chỉ thực hiện các thao tác thuộc trách nhiệm của module đó.

Các nghiệp vụ khác được liên kết đến trang chuyên biệt.

## 12.4. Form Design

Các biểu mẫu phải:

- Có tiêu đề rõ ràng.
- Nhóm các trường liên quan.
- Hiển thị Required Fields.
- Cung cấp Validation Messages.
- Giữ dữ liệu đã nhập khi validation thất bại.
- Tự động tải lại các lựa chọn hợp lệ khi biểu mẫu có lỗi.
- Có Save và Cancel.
- Không yêu cầu nhập lại thông tin đã tồn tại.

## 12.5. Dropdown và Student Picker

| Loại dữ liệu | Phương thức |
|---|---|
| Academic Program | Dropdown |
| Academic Term | Dropdown |
| Course | Filtered Dropdown |
| Class | Cascading Dropdown |
| Class Section | Cascading Dropdown |
| Faculty Account | Dropdown hoặc Searchable Dropdown |
| Student | Searchable Student Picker |
| Multiple Students | Multi-select Picker |
| Account Role | Dropdown |
| Result | Dropdown |
| Student Status | Dropdown |
| Day of Week | Dropdown |
| Room | Dropdown |
| Date | Date Picker |
| Time | Time Picker |
| New Name | Text Input |
| New Code | Text Input |
| Remarks | Textarea |

Dữ liệu đã tồn tại phải được lựa chọn từ hệ thống.

Các dữ liệu mới chưa tồn tại như tên sinh viên, tên môn học và mã lớp mới vẫn được nhập bằng Text Input.

Không hiểu yêu cầu Dropdown theo nghĩa bắt buộc thay toàn bộ trường Text Input.

## 12.6. Cascading Dropdown

Các lựa chọn phụ thuộc phải được lọc theo quan hệ dữ liệu.

Ví dụ:

Academic Term → Class → Class Section.

Academic Program → Course.

Academic Program → Eligible Students.

Faculty → Assigned Sections.

Khi lựa chọn cấp cha thay đổi, lựa chọn cấp con không còn hợp lệ phải được reset.

Backend phải xác minh lại quan hệ giữa các ID được gửi lên.

## 12.7. Accessibility

Giao diện phải hỗ trợ:

- Keyboard Navigation.
- Visible Focus Indicators.
- Accessible Labels.
- Semantic HTML.
- Screen Reader Friendly Controls.
- Appropriate Color Contrast.
- Accessible Validation Messages.
- Responsive Layout.

Không chỉ sử dụng màu sắc để phân biệt Pass, Fail, Active hoặc Inactive.

Searchable Dropdown và Student Picker phải sử dụng được bằng bàn phím.

# 13. Luồng nghiệp vụ tổng thể

## 13.1. Administrator Workflow

```text
Login
  |
  v
Dashboard
  |
  v
Academic Programs
  |
  v
Courses
  |
  v
Students & User Accounts
  |
  v
Academic Terms
  |
  v
Classes
  |
  +--> Select Students
  |
  v
Class Sections
  |
  +--> Select Courses
  +--> Assign Faculty
  |
  v
Timetable
  |
  +--> Create Schedule
  +--> Validate Conflicts
  |
  v
Academic Operations Ready
```

Đây là trình tự thiết lập dữ liệu hợp lý, không phải Wizard bắt buộc.

Administrator có thể truy cập trực tiếp từng trang khi các dữ liệu phụ thuộc đã tồn tại.

## 13.2. Faculty Workflow

```text
Login
  |
  v
Faculty Dashboard
  |
  +--> My Classes
  |
  +--> My Students
  |
  +--> My Timetable
  |
  +--> Academic Results
          |
          +--> Select Assigned Class
          +--> Select Assigned Section
          +--> Update Results
          +--> Save
```

## 13.3. Student Workflow

```text
Login
  |
  v
Student Dashboard
  |
  +--> My Class
  |
  +--> My Courses
  |
  +--> My Timetable
  |
  +--> Academic Records
  |
  +--> My Profile
```

## 13.4. Điều hướng theo ngữ cảnh

Các trang phải hỗ trợ liên kết sang nghiệp vụ liên quan.

Ví dụ:

| Trang hiện tại | Contextual Action |
|---|---|
| Students | Add to Class |
| Academic Terms | View Classes |
| Classes | Manage Sections |
| Class Details | Manage Students |
| Class Details | View Timetable |
| Class Sections | Manage Schedule |
| Faculty My Classes | Open Academic Results |
| Student My Class | View My Courses |
| Student My Courses | View My Timetable |

Các liên kết nên giữ các bộ lọc liên quan như Term, Class hoặc Section để người dùng không phải lựa chọn lại thông tin nhiều lần.

# 14. Refactoring theo SOLID Principles

## 14.1. Single Responsibility Principle

Đây là nguyên tắc cần ưu tiên cao nhất trong đợt refactor.

Hiện tại SectionsController chứa nhiều nhóm nghiệp vụ:

- Term Management.
- Section Management.
- Faculty Assignment.
- Student Enrollment.
- Meeting Management.

Ngoài ra, CsvAcademicRecords được chia thành nhiều partial class nhưng vẫn là một implementation chịu trách nhiệm cho nhiều nhóm dữ liệu và quy tắc nghiệp vụ.

Việc chia một lớp thành nhiều tệp partial không tự động chứng minh tuân thủ SRP.

Cần phân tách các thành phần theo những lý do thay đổi khác nhau.

### Controller Responsibilities

| Controller | Trách nhiệm |
|---|---|
| HomeController hoặc DashboardController | Dashboard. |
| StudentsController | Student Management. |
| ProgramsController | Academic Programs. |
| CoursesController | Course Management. |
| TermsController | Academic Terms. |
| ClassesController | Class và Class Enrollment. |
| SectionsController | Class Sections và Faculty Assignment. |
| TimetableController | Quản lý và xem thời khóa biểu. |
| AcademicRecordsController | Administrator Academic Records. |
| UserAccountsController | Quản lý tài khoản. |
| AccountController | Login, Logout và Account Settings. |
| DataImportController | Quy trình nhập dữ liệu. |
| DataExportController | Quy trình xuất dữ liệu. |
| MyClassesController | Faculty Assigned Classes. |
| MyStudentsController | Faculty Assigned Students. |
| FacultyResultsController | Faculty Academic Results. |
| LearningController hoặc các Controller phù hợp | Student Academic Views. |
| ProfileController | Student Profile. |

Các tên trên là cấu trúc mục tiêu đề xuất.

Không bắt buộc tạo Controller mới nếu Controller hiện có đã đáp ứng đúng trách nhiệm và chỉ cần điều chỉnh nhỏ.

### Service Responsibilities

| Service | Trách nhiệm |
|---|---|
| StudentService | Quy tắc hồ sơ sinh viên. |
| AcademicCatalogService | Chương trình và môn học. |
| TermService | Quy tắc kỳ học. |
| ClassService | Quản lý lớp. |
| ClassEnrollmentService | Quản lý thành viên Class. |
| SectionService | Tổ chức môn học và phân công giảng viên. |
| TimetableService | Điều phối thao tác quản lý lịch. |
| ScheduleConflictValidator | Kiểm tra xung đột lịch. |
| AcademicResultService | Quản lý kết quả học tập. |
| AcademicQueryService | Truy xuất dữ liệu tổng hợp theo phạm vi. |
| AccountAdministration | Quản lý tài khoản và Identity. |
| CsvExchangeService hoặc CsvExchange hiện có | Xử lý trao đổi dữ liệu CSV. |
| DemoDataSeeder | Khởi tạo dữ liệu demo. |

Chỉ tách Service khi có trách nhiệm thực sự khác nhau.

Không tạo một Service chỉ để chuyển tiếp lời gọi nếu không mang lại lợi ích thiết kế hoặc kiểm thử.

## 14.2. Open/Closed Principle

Thiết kế cần cho phép mở rộng phù hợp mà không phải chỉnh sửa nhiều thành phần ổn định.

Ví dụ:

- Thay đổi cách kiểm tra CSV mà không sửa Controller.
- Bổ sung thuật toán kiểm tra lịch mà không sửa giao diện.
- Thay đổi phương thức truy xuất dữ liệu mà hạn chế ảnh hưởng nghiệp vụ.

Không xây dựng hệ thống plugin hoặc abstraction quá phức tạp chỉ để minh họa OCP.

## 14.3. Liskov Substitution Principle

Các implementation phải tuân thủ hợp đồng của interface.

Ví dụ:

- CSV Repository thật và In-memory Repository dùng trong kiểm thử phải có hành vi nhất quán đối với những quy tắc đã cam kết.
- Không thay đổi bất ngờ cách trả về dữ liệu không tồn tại.
- Không phát sinh ngoại lệ trái với hợp đồng được định nghĩa.
- Không làm suy yếu quy tắc kiểm tra dữ liệu khi thay thế implementation.

Cần sử dụng kiểm thử hợp đồng khi có nhiều implementation thực tế.

## 14.4. Interface Segregation Principle

Các Interface hiện tại có phạm vi khá rộng.

IAcademicRecords và ISchedulingRecords đang được sử dụng cho nhiều nghiệp vụ khác nhau.

Cần xem xét tách theo nhu cầu sử dụng thực tế:

```text
IStudentRepository
IAcademicCatalogRepository
ITermRepository
IClassRepository
IClassEnrollmentRepository
ISectionRepository
IScheduleRepository
IAcademicResultRepository
IScheduleConflictValidator
```

Không bắt buộc mọi lớp đều phải có Interface.

Interface được sử dụng khi cần abstraction, thay thế implementation hoặc hỗ trợ kiểm thử.

## 14.5. Dependency Inversion Principle

Controller và Service nên phụ thuộc vào abstraction phù hợp thay vì truy cập trực tiếp:

- CSV File.
- File System.
- SQL Server connection.
- Chi tiết xử lý Identity.
- Thời gian hệ thống.

Tiếp tục sử dụng Dependency Injection và TimeProvider.

Repository và Infrastructure chịu trách nhiệm về chi tiết lưu trữ.

Không đưa logic nghiệp vụ hoặc truy cập CSV trực tiếp vào Razor View.

# 15. Kiến trúc hệ thống mục tiêu

```text
Presentation Layer
    Controllers
    Razor Views
    ViewModels
          |
          v
Application Layer
    Application Services
    Business Workflows
    Authorization Coordination
    Validators
          |
          v
Domain Layer
    Domain Models
    Business Rules
    Repository Contracts
          |
          v
Infrastructure Layer
    CSV Repositories
    Shared CSV Storage
    Identity Services
    EF Core
          |
          +--> CSV Academic Data
          |
          +--> SQL Server Identity
```

Đây là kiến trúc logic.

Không bắt buộc tách thành nhiều Visual Studio Project nếu dự án hiện tại có thể phân chia trách nhiệm rõ ràng thông qua namespace và thư mục.

## 15.1. Presentation Layer

Chịu trách nhiệm:

- Tiếp nhận HTTP Request.
- Model Binding.
- Kiểm tra quyền truy cập.
- Điều phối Service.
- Hiển thị View.
- Redirect sau thao tác.
- Truyền Validation Messages.

Controller không nên chứa thuật toán nghiệp vụ dài hoặc trực tiếp thực hiện đọc và ghi CSV.

## 15.2. Application Layer

Chịu trách nhiệm:

- Điều phối use case.
- Kiểm tra điều kiện nghiệp vụ.
- Điều phối nhiều Repository.
- Xử lý các quy trình liên quan nhiều dữ liệu.
- Quản lý lỗi nghiệp vụ.
- Kiểm soát tính nhất quán khi cập nhật.

## 15.3. Domain Layer

Chịu trách nhiệm:

- Domain Models.
- Business Invariants.
- Domain Exceptions.
- Abstractions cần thiết.

Domain không nên phụ thuộc trực tiếp vào Razor View hoặc chi tiết CSV.

## 15.4. Infrastructure Layer

Chịu trách nhiệm:

- Đọc và ghi CSV.
- CSV Serialization.
- CSV Parsing.
- File Locking.
- Repository Implementation.
- SQL Server Identity.
- EF Core.
- Data Initialization.

## 15.5. Shared CSV Infrastructure

Tiếp tục sử dụng và cải thiện CsvTable<T> nếu phù hợp.

Cần có cơ chế điều phối ghi dữ liệu dùng chung giữa các Repository.

Không tạo các khóa độc lập thiếu điều phối khi nhiều thao tác có thể thay đổi các bảng liên quan.

Ví dụ:

- Thêm sinh viên vào Class.
- Thay đổi Term.
- Thay đổi Faculty.
- Tạo hoặc chỉnh sửa Meeting.
- Xóa Student hoặc Course.
- Lưu Academic Result.

Việc kiểm tra dữ liệu và thao tác ghi liên quan phải được điều phối để hạn chế race condition.

Thay thế file nguyên tử chỉ bảo vệ một tệp CSV riêng lẻ, không mặc định đảm bảo transaction giữa nhiều tệp.

Các thao tác nhiều bảng phải có phương án ghi an toàn, phục hồi hoặc đối soát khi thất bại.

# 16. Cấu trúc mã nguồn đề xuất

```text
SIMS.0/
|
+-- Sims/
|   |
|   +-- Academics/
|   |   +-- Models/
|   |   +-- Contracts/
|   |   +-- Rules/
|   |
|   +-- Application/
|   |   +-- Students/
|   |   +-- Catalog/
|   |   +-- Terms/
|   |   +-- Classes/
|   |   +-- Sections/
|   |   +-- Scheduling/
|   |   +-- AcademicResults/
|   |   +-- DataExchange/
|   |
|   +-- Controllers/
|   |   +-- HomeController.cs
|   |   +-- StudentsController.cs
|   |   +-- ProgramsController.cs
|   |   +-- CoursesController.cs
|   |   +-- TermsController.cs
|   |   +-- ClassesController.cs
|   |   +-- SectionsController.cs
|   |   +-- TimetableController.cs
|   |   +-- AcademicRecordsController.cs
|   |   +-- UserAccountsController.cs
|   |   +-- AccountController.cs
|   |   +-- DataImportController.cs
|   |   +-- DataExportController.cs
|   |   +-- MyClassesController.cs
|   |   +-- MyStudentsController.cs
|   |   +-- FacultyResultsController.cs
|   |
|   +-- Infrastructure/
|   |   +-- Csv/
|   |   +-- Repositories/
|   |   +-- Migration/
|   |   +-- Seed/
|   |
|   +-- Identity/
|   +-- Models/
|   |
|   +-- Views/
|   |   +-- Home/
|   |   +-- Students/
|   |   +-- Programs/
|   |   +-- Courses/
|   |   +-- Terms/
|   |   +-- Classes/
|   |   +-- Sections/
|   |   +-- Timetable/
|   |   +-- AcademicRecords/
|   |   +-- UserAccounts/
|   |   +-- DataImport/
|   |   +-- DataExport/
|   |   +-- Faculty/
|   |   +-- Student/
|   |   +-- Account/
|   |   +-- Shared/
|   |
|   +-- App_Data/
|   +-- wwwroot/
|   +-- Program.cs
|
+-- Sims.Tests/
+-- docs/
+-- README.md
```

Cấu trúc trên là định hướng tổ chức, không yêu cầu tạo toàn bộ thư mục và lớp nếu không cần thiết.

Ưu tiên tái sử dụng các thành phần hiện có và thực hiện refactor từng bước.

# 17. Design Patterns và Clean Code

## 17.1. Repository Pattern

Tách việc truy cập dữ liệu khỏi nghiệp vụ.

Repository không chịu trách nhiệm điều hướng giao diện.

## 17.2. MVC Pattern

Giữ nguyên ASP.NET Core MVC:

- Model đại diện dữ liệu.
- View hiển thị giao diện.
- Controller tiếp nhận và điều phối yêu cầu.

## 17.3. Strategy Pattern

Có thể áp dụng cho các quy tắc kiểm tra xung đột nếu cần tách những thuật toán có thể thay đổi.

Ví dụ:

- Room Conflict Rule.
- Faculty Conflict Rule.
- Class Conflict Rule.
- Student Conflict Rule.

Chỉ áp dụng nếu việc phân tách giúp dễ kiểm thử và bảo trì hơn một phương thức validator đơn giản.

## 17.4. Factory Pattern

Có thể sử dụng cho việc khởi tạo các thành phần xử lý dữ liệu hoặc tạo đối tượng có nhiều biến thể thực tế.

Không bổ sung Factory chỉ để tăng số lượng Design Pattern.

## 17.5. Adapter Pattern

Có thể được sử dụng khi cần chuyển đổi giữa mô hình nghiệp vụ và thư viện hoặc định dạng dữ liệu bên ngoài.

## 17.6. Dependency Injection

Tiếp tục sử dụng Dependency Injection trong ASP.NET Core.

Đây là kỹ thuật quản lý dependency hỗ trợ DIP, không nên đánh đồng với toàn bộ các GoF Design Patterns.

## 17.7. Clean Code Requirements

- Meaningful Naming.
- Focused Methods.
- Separation of Concerns.
- Consistent Coding Conventions.
- Avoid Duplicate Logic.
- Avoid Unnecessary Abstractions.
- Centralized Validation Rules.
- Clear Exception Handling.
- Explicit Business Rules.
- Appropriate Data Structures.

Sử dụng HashSet và Dictionary khi phù hợp để xử lý bản ghi trùng, tra cứu quan hệ và kiểm tra xung đột.

Không sử dụng cấu trúc dữ liệu phức tạp nếu không mang lại hiệu quả thực tế.

# 18. Dữ liệu mẫu và Demo Environment

## 18.1. Mục tiêu

Website phải có đủ dữ liệu để giảng viên có thể kiểm tra toàn bộ luồng mà không phải nhập từng bản ghi thủ công.

Dữ liệu mẫu phải thể hiện:

- Nhiều chương trình đào tạo.
- Nhiều sinh viên.
- Một Class học nhiều môn.
- Nhiều Faculty được phân công.
- Thời khóa biểu hợp lệ.
- Kết quả học tập.
- Tài khoản cho cả ba vai trò.

## 18.2. Quy mô dữ liệu đề xuất

| Entity | Số lượng đề xuất |
|---|---:|
| Academic Programs | 3 |
| Students | 60 |
| Faculty Accounts | 6 |
| Courses | 9 |
| Academic Terms | 2 |
| Classes | 3 |
| Class Enrollments | 60 |
| Class Sections | 9 |
| Class Meetings | 18 |
| Academic Results | 60 |
| Administrator Demo Account | 1 |

Đây là quy mô dữ liệu trình diễn, có thể điều chỉnh nhẹ nếu cần bảo đảm các tình huống kiểm thử.

Bộ dữ liệu phải đủ nhỏ để dễ hiểu và đủ đa dạng để trình diễn chức năng.

## 18.3. Ví dụ dữ liệu lớp

| Class | Program | Students | Courses |
|---|---|---:|---:|
| IT2601 | Information Technology | 20 | 3 |
| BUS2601 | Business Administration | 20 | 3 |
| DES2601 | Graphic Design | 20 | 3 |

Các lớp trên có thể thuộc kỳ học demo đang hoạt động.

Kỳ học thứ hai có thể được sử dụng để minh họa lọc dữ liệu hoặc kiểm tra xung đột giữa kỳ học.

## 18.4. Demo Seeder

Đề xuất bổ sung một lệnh quản trị:

```text
seed-demo
```

Chức năng:

1. Kiểm tra môi trường được phép tạo dữ liệu demo.
2. Kiểm tra dữ liệu hiện có.
3. Khởi tạo Programs.
4. Khởi tạo Courses.
5. Khởi tạo Students.
6. Khởi tạo Academic Terms.
7. Tạo tài khoản Faculty bằng Identity.
8. Tạo tài khoản Student demo.
9. Tạo Classes.
10. Tạo Class Enrollments.
11. Tạo Class Sections.
12. Tạo Meetings hợp lệ.
13. Tạo Academic Results.
14. Kiểm tra toàn vẹn dữ liệu.
15. Hiển thị kết quả khởi tạo.

Không tạo Faculty ID giả không tồn tại trong SQL Server.

Không ghi đè dữ liệu thật hoặc tự động reset dữ liệu khi khởi động website.

Seeder phải có khả năng chạy lại mà không tạo dữ liệu trùng.

Nếu cần reset demo, phải là thao tác riêng được xác nhận rõ ràng.

## 18.5. Bảo mật dữ liệu mẫu

- Chỉ sử dụng dữ liệu cá nhân giả lập.
- Không sử dụng mật khẩu thật.
- Không hard-code mật khẩu demo vào mã nguồn.
- Mật khẩu phải được cung cấp qua cấu hình bảo mật phù hợp hoặc tạo tại thời điểm seed.
- Tài khoản demo phải có quy trình đăng nhập rõ ràng để phục vụ trình diễn.
- Không tạo tài khoản demo mặc định trong môi trường production.
- Không lưu thông tin đăng nhập dạng văn bản thuần vào CSV nghiệp vụ.

## 18.6. Large Dataset Fixtures

Giữ lại ba tập dữ liệu kiểm thử hiện có:

- students-1000.csv.
- students-10000.csv.
- students-100000.csv.

Không sử dụng các tập này làm dữ liệu demo mặc định.

Dữ liệu kiểm thử hiệu năng phải được xử lý trong môi trường hoặc thư mục kiểm thử riêng biệt.

# 19. Phân quyền và bảo mật

## 19.1. Role-Based Access Control

| Chức năng | Administrator | Faculty | Student |
|---|---|---|---|
| Manage Students | Yes | No | No |
| Manage Accounts | Yes | No | No |
| Manage Programs | Yes | No | No |
| Manage Courses | Yes | No | No |
| Manage Terms | Yes | No | No |
| Manage Classes | Yes | No | No |
| Manage Class Enrollment | Yes | No | No |
| Manage Class Sections | Yes | No | No |
| Assign Faculty | Yes | No | No |
| Manage Timetable | Yes | No | No |
| View Classes | All | Assigned | Personal |
| View Students | All | Assigned Scope | Self |
| View Timetable | All | Personal | Personal |
| Update Academic Results | No | Assigned Sections | No |
| View Academic Results | All | Assigned Scope | Self |
| Import Data | Yes | No | No |
| Export Data | Yes | No | No |
| Change Own Password | Yes | Yes | Yes |

## 19.2. Object-Level Authorization

Việc xác định Role là chưa đủ.

Hệ thống phải kiểm tra quyền truy cập đến từng Class, Section và Student.

Faculty chỉ được truy cập Section được phân công.

Nếu Faculty được phân công một môn trong Class, điều đó không đồng nghĩa Faculty có quyền cập nhật kết quả của tất cả các môn trong Class.

Student chỉ truy cập dữ liệu học tập của bản thân.

Các URL và HTTP Request bị sửa thủ công phải được kiểm tra tại backend.

## 19.3. Security Regression

Bảo toàn các cơ chế bảo mật hiện có:

- ASP.NET Core Identity.
- Password Hashing.
- Login Lockout.
- Secure Cookie Configuration.
- HTTPS.
- Anti-forgery Protection.
- Local Redirect Validation.
- Account Activation Status.
- Session Revocation.
- First Login Password Change.

Không tái triển khai các chức năng email recovery hoặc xác minh email đã bị loại khỏi phạm vi.

# 20. Testing Strategy

## 20.1. Baseline Testing

Trước khi refactor:

- Build toàn bộ Solution.
- Chạy toàn bộ Automated Tests.
- Ghi nhận Passed, Failed và Skipped.
- Xác minh môi trường SQL Server test.
- Xác minh cấu trúc CSV hiện tại.
- Sao lưu dữ liệu và tạo Git checkpoint.

Kết quả 21/21 PASS trong TRX được xem là baseline lịch sử cần tái xác minh.

## 20.2. Unit Testing

Kiểm thử:

- Class Validation.
- Class Enrollment Rules.
- Course Eligibility.
- Duplicate Detection.
- Faculty Assignment Rules.
- Schedule Conflict Detection.
- Academic Result Validation.
- CSV Schema Validation.

## 20.3. Integration Testing

Kiểm thử:

- CSV Repository.
- CSV Migration.
- Cross-file Data Integrity.
- Class Creation.
- Class Enrollment.
- Multiple Class Sections.
- Timetable Management.
- Faculty Identity Assignment.
- Academic Result Persistence.
- Import and Export.
- Account Management.

## 20.4. Authorization Testing

Kiểm thử:

- Anonymous Access.
- Administrator Access.
- Faculty Assigned Access.
- Faculty Unassigned Access.
- Student Personal Access.
- Student Cross-account Access.
- Invalid Object IDs.
- Disabled Account.
- Session Revocation.
- Tampered Dropdown Values.

## 20.5. Danh sách kiểm thử trọng tâm

| ID | Test Case |
|---|---|
| RF-TC01 | Tạo Academic Term hợp lệ. |
| RF-TC02 | Tạo Class với Program và Term hợp lệ. |
| RF-TC03 | Từ chối Class có mã trùng trong cùng kỳ. |
| RF-TC04 | Thêm nhiều sinh viên khi tạo Class. |
| RF-TC05 | Từ chối sinh viên khác Program. |
| RF-TC06 | Từ chối sinh viên bị thêm trùng. |
| RF-TC07 | Từ chối sinh viên thuộc hai Class trong cùng Term. |
| RF-TC08 | Tạo nhiều Class Section cho một Class. |
| RF-TC09 | Từ chối Course không thuộc Program của Class. |
| RF-TC10 | Từ chối Course đã đóng khi tạo Section mới. |
| RF-TC11 | Từ chối Course trùng trong cùng Class. |
| RF-TC12 | Từ chối tài khoản không có vai trò Faculty. |
| RF-TC13 | Từ chối Faculty không hoạt động khi phân công mới. |
| RF-TC14 | Section Roster được xác định từ Class Enrollment. |
| RF-TC15 | Thêm sinh viên vào Class cập nhật phạm vi roster của các Section. |
| RF-TC16 | Từ chối loại sinh viên nếu đã có kết quả học tập liên quan. |
| RF-TC17 | Tạo Meeting từ Timetable Controller. |
| RF-TC18 | Phát hiện trùng lịch Section. |
| RF-TC19 | Phát hiện trùng lịch giữa các môn của Class chưa có sinh viên. |
| RF-TC20 | Phát hiện trùng lịch Faculty. |
| RF-TC21 | Phát hiện trùng phòng học. |
| RF-TC22 | Phát hiện trùng lịch sinh viên giữa các kỳ chồng lấn. |
| RF-TC23 | Cho phép hai ca học liền nhau. |
| RF-TC24 | Chỉnh sửa Meeting không xung đột với chính nó. |
| RF-TC25 | Kiểm tra lại xung đột khi đổi Faculty. |
| RF-TC26 | Kiểm tra lại xung đột khi đổi ngày Term. |
| RF-TC27 | Kiểm tra xung đột khi thêm sinh viên vào Class. |
| RF-TC28 | Faculty xem đúng các Class được phân công. |
| RF-TC29 | Faculty không nhập kết quả cho Section của người khác. |
| RF-TC30 | Student chỉ xem Class và lịch cá nhân. |
| RF-TC31 | Student không truy cập kết quả của người khác. |
| RF-TC32 | Kết quả học tập được lưu đúng Student và Section. |
| RF-TC33 | Từ chối xóa Class có dữ liệu phụ thuộc. |
| RF-TC34 | Từ chối xóa Section có Academic Results. |
| RF-TC35 | Từ chối HTTP Request chứa ID Dropdown không hợp lệ. |
| RF-TC36 | CSV Import không tạo dữ liệu trùng lặp. |
| RF-TC37 | CSV Export đúng định dạng và an toàn. |
| RF-TC38 | Demo Seeder không tạo bản ghi trùng khi chạy lại. |
| RF-TC39 | Dữ liệu CSV demo liên kết đúng SQL Server Identity. |
| RF-TC40 | Migration bảo toàn SectionId, MeetingId và Academic Results. |
| RF-TC41 | Migration báo lỗi đối với dữ liệu không thể ánh xạ. |
| RF-TC42 | Kiểm tra khả năng phục hồi khi ghi nhiều tệp thất bại. |
| RF-TC43 | Kiểm thử hồi quy chức năng Account Management. |
| RF-TC44 | Kiểm thử hồi quy Authentication và Session Security. |
| RF-TC45 | Kiểm thử tìm kiếm và phân trang trên tập dữ liệu lớn. |

Danh sách trên là các tình huống nghiệm thu trọng tâm, không đồng nghĩa phải tạo đúng 45 phương thức test.

Có thể sử dụng parameterized tests để kiểm tra nhiều trường hợp.

## 20.6. Performance Testing

Tiếp tục kiểm thử với:

| Dataset | Records |
|---|---:|
| Small | 1.000 |
| Medium | 10.000 |
| Large | 100.000 |

Các thao tác cần đo:

- CSV Validation.
- CSV Import.
- Student Search.
- Student Filtering.
- Pagination.
- Student Picker Search.
- CSV Export.
- Duplicate Detection.

Tài liệu kiểm thử hiện tại sử dụng mục tiêu dưới năm giây cho mỗi thao tác đo trong môi trường local.

Có thể duy trì mục tiêu này làm baseline hiệu năng, nhưng phải đo lại trên mã nguồn mới và ghi rõ cấu hình thiết bị, kích thước dữ liệu, phương pháp đo và điều kiện thực thi.

Không sử dụng kết quả hiệu năng cũ để tuyên bố phiên bản refactor đã đạt yêu cầu.

## 20.7. Manual User Acceptance Testing

| UAT | Nội dung |
|---|---|
| UAT01 | Authentication và Account Settings. |
| UAT02 | Administrator Dashboard. |
| UAT03 | Student Management. |
| UAT04 | User Accounts và Bulk Account Creation. |
| UAT05 | Academic Programs và Courses. |
| UAT06 | Academic Terms. |
| UAT07 | Classes và Class Enrollment. |
| UAT08 | Multiple Class Sections và Faculty Assignment. |
| UAT09 | Timetable Management. |
| UAT10 | Faculty Dashboard và My Classes. |
| UAT11 | Faculty My Students và Academic Results. |
| UAT12 | Student My Class và My Courses. |
| UAT13 | Student My Timetable và Academic Records. |
| UAT14 | Import Data và Export Data. |
| UAT15 | Role Authorization và Negative Access. |
| UAT16 | Sidebar, Navigation và Responsive Layout. |
| UAT17 | Dropdown, Student Picker và Form Validation. |
| UAT18 | Accessibility. |
| UAT19 | Demo Dataset và Data Integrity. |
| UAT20 | Build, Publish và Deployment Smoke Test. |

# 21. Lộ trình triển khai chính thức

## RF01 – Domain & CSV Refactoring

### Mục tiêu

Chuyển mô hình dữ liệu sang Class-centric Academic Model.

### Công việc

- Kiểm tra mã nguồn và baseline tests.
- Sao lưu CSV và Identity database.
- Bổ sung StudentClass model.
- Bổ sung ClassEnrollment model.
- Cập nhật Section model.
- Chuẩn hóa quan hệ giữa Class, Term, Course và Faculty.
- Bổ sung classes.csv.
- Bổ sung class-enrollments.csv.
- Xây dựng cơ chế chuyển đổi schema.
- Rà soát enrollments.csv và section-enrollments.csv.
- Điều chỉnh các quy tắc toàn vẹn dữ liệu.
- Bảo toàn kết quả học tập và lịch sử.

### Điều kiện hoàn thành

- Mô hình Class mới được xác định đầy đủ.
- Schema CSV mới hoạt động.
- Không còn nguồn dữ liệu roster trùng lặp trong mô hình đích.
- Migration được kiểm thử trên dữ liệu giả lập và dữ liệu có quan hệ.
- Không làm mất dữ liệu hiện có.

## RF02 – SOLID & SRP Refactoring

### Mục tiêu

Phân tách các trách nhiệm nghiệp vụ và lưu trữ.

### Công việc

- Refactor CsvAcademicRecords theo các nhóm trách nhiệm phù hợp.
- Tách logic quản lý Term.
- Tách logic quản lý Class.
- Tách Class Enrollment.
- Tách Section Management.
- Tách Scheduling Service.
- Tách Schedule Conflict Validator.
- Rà soát Interface Segregation.
- Cập nhật Dependency Injection.
- Giữ cơ chế khóa CSV dùng chung.
- Cập nhật các quy tắc xóa dữ liệu.
- Rà soát AccountAdministration và các dependency liên quan.

### Điều kiện hoàn thành

- Các nhóm nghiệp vụ có trách nhiệm rõ ràng.
- Không còn logic quản lý Term, Class và Meeting tập trung không cần thiết trong cùng Controller.
- Các quy tắc nghiệp vụ có thể kiểm thử độc lập.
- Không tạo implementation trùng lặp.
- Bảo toàn tính toàn vẹn dữ liệu và bảo mật.

## RF03 – Academic Workflow

### Mục tiêu

Hoàn thiện luồng nghiệp vụ theo mô hình mới.

### Công việc

- Academic Term Management.
- Class Management.
- Class Enrollment.
- Multiple Class Sections.
- Faculty Assignment.
- Timetable Management.
- Schedule Conflict Detection.
- Academic Result Integration.
- Faculty Assigned Scope.
- Student Personal Scope.
- Cập nhật Dashboard Queries.
- Thay thế luồng gán môn cũ bằng Class-centric Workflow.

### Điều kiện hoàn thành

Administrator có thể tạo kỳ học, lớp, thêm sinh viên, chọn nhiều môn, phân công giảng viên và tạo lịch.

Faculty xem đúng phạm vi giảng dạy.

Student xem đúng lớp, môn học, thời khóa biểu và kết quả.

## RF04 – UI/UX & Navigation

### Mục tiêu

Cải thiện giao diện và trải nghiệm sử dụng.

### Công việc

- Tách Academic Terms và Classes.
- Tách Class Sections.
- Tách Timetable Management.
- Tách Academic Records.
- Tách Import Data và Export Data.
- Bổ sung My Class.
- Bổ sung My Students.
- Tách Faculty Academic Results.
- Cập nhật Sidebar ba vai trò.
- Chuẩn hóa Page Headers.
- Chuẩn hóa Form Design.
- Thay trường nhập ID bằng Dropdown.
- Xây dựng Student Picker.
- Cải thiện Contextual Navigation.
- Rà soát Responsive Layout.
- Rà soát Accessibility.

### Điều kiện hoàn thành

- Administrator có 12 mục nghiệp vụ.
- Faculty có năm mục nghiệp vụ.
- Student có sáu mục nghiệp vụ.
- Không còn yêu cầu nhập thủ công ID hoặc email của đối tượng đã tồn tại tại các biểu mẫu nghiệp vụ liên quan.
- Mỗi trang có trách nhiệm rõ ràng.
- Không xuất hiện liên kết hỏng hoặc trang không có quyền truy cập phù hợp.

## RF05 – Demo Dataset

### Mục tiêu

Chuẩn bị hệ thống có dữ liệu trình diễn đầy đủ.

### Công việc

- Xây dựng bộ dữ liệu CSV mẫu.
- Tạo dữ liệu liên kết giữa Programs, Students, Courses, Terms và Classes.
- Tạo Faculty Accounts phù hợp.
- Tạo Student Accounts phục vụ demo.
- Khởi tạo Class Enrollment.
- Tạo Class Sections.
- Tạo thời khóa biểu hợp lệ.
- Tạo Academic Results mẫu.
- Xây dựng Demo Seeder.
- Kiểm tra tính toàn vẹn.
- Chuẩn bị hướng dẫn trình diễn.

### Điều kiện hoàn thành

- Website có dữ liệu đủ để trình diễn cả ba vai trò.
- Có ít nhất một Class học nhiều môn.
- Có lịch học hợp lệ.
- Có kết quả học tập mẫu.
- Các tài khoản demo đăng nhập được.
- Không có bản ghi tham chiếu sai.
- Demo Seeder không ghi đè dữ liệu thật.

## RF06 – Final Testing & Acceptance

### Mục tiêu

Kiểm thử, đánh giá và bàn giao phiên bản refactor.

### Công việc

- Build Debug và Release.
- Chạy toàn bộ Automated Tests.
- Kiểm tra Integration Tests.
- Kiểm tra Authorization Tests.
- Kiểm tra Migration.
- Kiểm tra Security Regression.
- Kiểm tra Large Dataset Performance.
- Thực hiện Manual UAT.
- Kiểm tra giao diện và điều hướng.
- Kiểm tra Accessibility.
- Kiểm tra Publish.
- Cập nhật README.
- Cập nhật Scope Baseline.
- Cập nhật Use Case Diagram.
- Cập nhật Class Diagram.
- Cập nhật Package Diagram.
- Cập nhật Data Model.
- Cập nhật Test Plan.
- Chuẩn bị Final Verification Report.

### Điều kiện hoàn thành

Tất cả yêu cầu thuộc phạm vi refactor được xác minh bằng kết quả kiểm thử thực tế.

Không còn lỗi nghiệp vụ hoặc bảo mật nghiêm trọng đã biết cản trở các luồng chính.

Tài liệu và mã nguồn nhất quán.

# 22. Acceptance Criteria

| ID | Tiêu chí nghiệm thu |
|---|---|
| AC01 | Hệ thống build thành công. |
| AC02 | Academic Terms được tách thành trang riêng. |
| AC03 | Classes được tách thành trang riêng. |
| AC04 | Class Sections được quản lý độc lập. |
| AC05 | Một Class có thể học nhiều Course. |
| AC06 | Administrator thêm được sinh viên khi tạo Class. |
| AC07 | Sinh viên được quản lý tại Class thay vì từng Section. |
| AC08 | Section Roster được xác định từ Class Enrollment. |
| AC09 | Tạo và chỉnh sửa lịch tại Timetable. |
| AC10 | Không còn Meeting Management trực tiếp tại SectionsController. |
| AC11 | Các dữ liệu tham chiếu được chọn bằng Dropdown hoặc Picker. |
| AC12 | Backend xác minh tính hợp lệ của các lựa chọn. |
| AC13 | Kiểm tra xung đột phòng, Faculty, Class và Student. |
| AC14 | Faculty chỉ truy cập dữ liệu được phân công. |
| AC15 | Student chỉ truy cập dữ liệu cá nhân. |
| AC16 | Academic Results hoạt động đúng với mô hình Class mới. |
| AC17 | User Account Management không bị hồi quy. |
| AC18 | CSV Import và Export tiếp tục hoạt động. |
| AC19 | Sidebar Administrator có đủ 12 mục nghiệp vụ. |
| AC20 | Sidebar Faculty có đủ năm mục nghiệp vụ. |
| AC21 | Sidebar Student có đủ sáu mục nghiệp vụ. |
| AC22 | Có bộ dữ liệu CSV demo đầy đủ. |
| AC23 | Tài khoản SQL Server demo liên kết đúng dữ liệu CSV. |
| AC24 | Refactor thể hiện SRP và các nguyên tắc SOLID phù hợp. |
| AC25 | Không tạo dữ liệu trùng lặp hoặc quan hệ sai. |
| AC26 | Migration bảo toàn dữ liệu lịch sử. |
| AC27 | Automated Tests bắt buộc đạt yêu cầu. |
| AC28 | Không có test thất bại chưa được xử lý. |
| AC29 | Có kết quả Performance Testing mới. |
| AC30 | Manual UAT đạt yêu cầu. |
| AC31 | Tài liệu UML được cập nhật. |
| AC32 | Source Code và README nhất quán. |
| AC33 | Publish và Smoke Test thành công. |

Các tiêu chí chỉ được đánh dấu PASS khi có bằng chứng xác minh.

Không đánh dấu toàn bộ hệ thống hoàn thành chỉ dựa trên việc build thành công.

# 23. Các thành phần phải được bảo toàn

| Thành phần | Quyết định |
|---|---|
| ASP.NET Core MVC | Keep |
| C# và .NET 10 | Keep |
| CSV Academic Storage | Keep |
| SQL Server Identity | Keep |
| ASP.NET Core Identity | Keep |
| Entity Framework Core | Keep |
| Three User Roles | Keep |
| Authentication | Keep |
| Account Management | Keep |
| Bulk Account Creation | Keep |
| Password Management | Keep |
| Session Security | Keep |
| Student Management | Keep and Refine |
| Course Management | Keep and Refine |
| Academic Program Management | Keep |
| Scheduling Conflict Detection | Refactor and Preserve |
| Academic Results Pass/Fail | Keep |
| CSV Import and Export | Keep and Separate UI |
| Existing Design System | Keep and Improve |
| xUnit | Keep |
| Performance Datasets | Keep |

Không giữ nguyên những implementation sai với mô hình Class mới chỉ vì chúng đã tồn tại.

Bảo toàn mục đích nghiệp vụ và dữ liệu hợp lệ, đồng thời thay thế các quy trình không còn phù hợp.

# 24. Các chức năng ngoài phạm vi

Không triển khai:

- Department Management.
- Standalone Faculty Management.
- Attendance Management.
- Standalone Room Management.
- Automatic Timetable Generation.
- Tuition and Payments.
- Scholarship Management.
- Notifications Center.
- Announcements.
- GPA Calculation.
- Graduation Management.
- Advanced Grade Approval.
- Official Transcript PDF.
- Advanced Analytics.
- Business Intelligence.
- Excel Import and Export.
- Email Recovery.
- Social Login.
- Multi-Factor Authentication.
- Mobile Application.
- Artificial Intelligence.
- Learning Management System.
- Online Examination.
- Self-service Course Registration.
- Complex Elective Course Registration.
- Cross-class Course Enrollment.
- Dedicated Audit Log Portal.
- Backup and Restore Portal.

Việc sao lưu dữ liệu trong quá trình refactor là yêu cầu an toàn kỹ thuật, không phải xây dựng module Backup and Restore trên website.

# 25. Quy định dành cho Developer hoặc Coding Agent

Khi thực hiện tài liệu này, Developer hoặc Coding Agent phải tuân thủ:

1. Chỉ sử dụng SIMS.0(1).zip mới nhất làm mã nguồn nền tảng.
2. Không sử dụng mã nguồn SIMS cũ.
3. Không xây dựng lại toàn bộ dự án từ đầu.
4. Không thay đổi Technology Stack đã thống nhất.
5. Kiểm tra mã nguồn thực tế trước khi chỉnh sửa.
6. Tạo checkpoint và sao lưu dữ liệu trước khi thay đổi schema.
7. Triển khai lần lượt RF01 đến RF06.
8. Giữ hệ thống ở trạng thái có thể build và kiểm thử tại mỗi checkpoint tích hợp.
9. Không tự ý bổ sung module ngoài phạm vi.
10. Không thay đổi nghiệp vụ bảo mật nếu không cần thiết.
11. Không xóa dữ liệu CSV hoặc SQL Server chưa được sao lưu.
12. Không tạo dữ liệu giả trong mã nguồn giao diện.
13. Không hard-code thông tin tài khoản hoặc mật khẩu.
14. Không sử dụng dữ liệu cá nhân thật cho demo.
15. Không bỏ qua validation tại backend.
16. Không vô hiệu hóa kiểm tra phân quyền.
17. Không xóa hoặc skip test chỉ để đạt kết quả PASS.
18. Không tạo quá nhiều lớp hoặc Interface không cần thiết.
19. Không sử dụng partial class như giải pháp duy nhất cho SRP.
20. Không sao chép cùng logic sang nhiều Controller.
21. Phải cập nhật tài liệu khi thay đổi nghiệp vụ.
22. Phải báo cáo những vấn đề phát hiện ngoài phạm vi thay vì tự ý mở rộng dự án.
23. Không tự xác nhận nghiệm thu khi chưa có kết quả kiểm thử.
24. Không chuyển sang giai đoạn tiếp theo nếu điều kiện nghiệm thu quan trọng của giai đoạn hiện tại chưa đạt.

## 25.1. Báo cáo sau mỗi giai đoạn

Mỗi báo cáo triển khai cần có:

```text
PHASE:
STATUS:

1. Objective
2. Existing Problems
3. Implementation Summary
4. Files Added
5. Files Modified
6. Files Removed
7. Data Schema Changes
8. Migration Results
9. Build Results
10. Automated Test Results
11. Manual Verification Required
12. Known Issues and Limitations
13. Acceptance Checklist
14. Rollback Instructions
15. Next Phase
```

Báo cáo phải phân biệt:

- Đã triển khai.
- Đã kiểm thử.
- Chưa kiểm thử.
- Cần kiểm thử thủ công.
- Chưa đạt nghiệm thu.

# 26. Sản phẩm bàn giao

| ID | Deliverable |
|---|---|
| DEL01 | Refactored Source Code. |
| DEL02 | Updated Project Scope. |
| DEL03 | Functional Requirements. |
| DEL04 | Non-Functional Requirements. |
| DEL05 | Updated Use Case Diagram. |
| DEL06 | Updated Class Diagram. |
| DEL07 | Updated Package Diagram. |
| DEL08 | Updated CSV Schema. |
| DEL09 | Data Migration Documentation. |
| DEL10 | Demo CSV Dataset. |
| DEL11 | Demo Account Initialization Instructions. |
| DEL12 | Test Plan. |
| DEL13 | Automated Test Source Code. |
| DEL14 | Automated Test Results. |
| DEL15 | Performance Test Results. |
| DEL16 | Manual UAT Evidence. |
| DEL17 | Final Verification Report. |
| DEL18 | Updated README and Installation Guide. |
| DEL19 | Updated Assignment Documentation. |

Bản ZIP mã nguồn bàn giao cuối cùng nên loại bỏ:

- bin/.
- obj/.
- .vs/.
- Các cache không cần thiết.
- Thông tin bí mật.
- Dữ liệu cá nhân thật.
- Các bản backup vận hành không cần đưa vào gói mã nguồn.

Các báo cáo kiểm thử, dữ liệu giả lập, tài liệu và hướng dẫn cần thiết được lưu trong các thư mục phù hợp.

# 27. Liên hệ với tiêu chí Assignment

| Tiêu chí | Bằng chứng sau refactor |
|---|---|
| P1 | OOP, Class Relationships, SOLID. |
| P2 | Clean Code, Data Structures và Algorithms. |
| P3 | Application Architecture, Domain Model và Design Patterns. |
| P4 | Test Plan và Automated Testing Regime. |
| P5 | Ứng dụng xử lý dữ liệu lớn được xây dựng theo thiết kế. |
| P6 | Phân tích các phương pháp kiểm thử tự động. |
| P7 | Automated Test Implementation và Execution Results. |
| M1 | Phân tích Creational, Structural và Behavioural Patterns. |
| M2 | Thiết kế được cải tiến với nhiều Design Patterns phù hợp. |
| M3 | Đánh giá hiệu quả SOLID, Clean Code và Programming Patterns. |
| M4 | So sánh Developer-produced và Vendor-provided Testing Tools. |
| D1 | Đánh giá tác động của SOLID đối với phát triển ứng dụng hướng đối tượng. |
| D2 | Phân tích ưu và nhược điểm của các hình thức kiểm thử tự động. |

Đợt refactor cung cấp cơ sở để phân tích sự khác biệt giữa kiến trúc trước và sau khi cải tiến.

Đặc biệt, các ví dụ về SectionsController, CsvAcademicRecords, Class Enrollment và ScheduleConflictValidator có thể được sử dụng để giải thích tác động thực tế của SRP, ISP, DIP, khả năng bảo trì và khả năng kiểm thử.

Tuy nhiên, việc đáp ứng tiêu chí học thuật phải được chứng minh bằng mã nguồn thực tế, kết quả kiểm thử và nội dung phân tích trong báo cáo.

Không mặc định đạt Merit hoặc Distinction chỉ vì đã thực hiện refactor.

# 28. Kết luận

Đợt refactor SIMS tập trung vào ba định hướng chính:

Thứ nhất, điều chỉnh mô hình nghiệp vụ từ Section-centric sang Class-centric để một lớp sinh viên có thể học nhiều môn và danh sách sinh viên được quản lý tập trung.

Thứ hai, cải thiện kiến trúc phần mềm theo SOLID, đặc biệt là Single Responsibility Principle, thông qua việc phân tách trách nhiệm của Controller, Service, Repository và Validator.

Thứ ba, nâng cao trải nghiệm sử dụng bằng cách tổ chức lại Sidebar, tách các trang nghiệp vụ, sử dụng Dropdown, cung cấp Student Picker và xây dựng bộ dữ liệu demo đầy đủ.

Hệ thống tiếp tục duy trì sáu module nghiệp vụ, ba vai trò người dùng và nền tảng ASP.NET Core MVC kết hợp CSV và SQL Server.

Phạm vi này không hướng đến việc xây dựng thêm một hệ thống quản lý trường học quy mô lớn. Mục tiêu là hoàn thiện hệ thống hiện tại theo góp ý của giảng viên, nâng cao chất lượng thiết kế, tính thực tế, khả năng bảo trì và khả năng kiểm thử, đồng thời đáp ứng yêu cầu của Unit 20 – Applied Programming and Design Principles.

Tài liệu này là đặc tả mục tiêu và cơ sở nghiệm thu cho toàn bộ quá trình refactor RF01–RF06.