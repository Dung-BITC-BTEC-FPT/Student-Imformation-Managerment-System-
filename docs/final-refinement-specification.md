# SOFTWARE FINAL REFINEMENT SPECIFICATION
# STUDENT INFORMATION MANAGEMENT SYSTEM – SIMS

## Final Architecture, Workflow, Data Integrity & Acceptance

---

# 1. Thông tin dự án

| Thuộc tính | Nội dung |
|---|---|
| Project Name | Student Information Management System |
| Project Abbreviation | SIMS |
| Document Name | Software Final Refinement Specification |
| Document Version | 3.0 |
| Baseline Source Code | SIMS.0(2).zip |
| Previous Specification | Software Refactoring Specification 2.0 |
| Previous Development Phases | RF01–RF06 |
| Current Development Phases | FR01–FR04 |
| Unit | Unit 20 – Applied Programming and Design Principles |
| Programming Language | C# |
| Runtime | .NET 10 |
| Framework | ASP.NET Core MVC |
| Academic Data Storage | CSV |
| Identity Database | SQL Server |
| Authentication | ASP.NET Core Identity |
| ORM | Entity Framework Core |
| Automated Testing | xUnit |
| User Roles | Administrator, Faculty, Student |
| Refactoring Strategy | Incremental and Targeted Refactoring |
| Current Status | Functionally Ready – Final Refinement Required |
| Target Status | Final Acceptance – Ready for Coursework Submission |

Tài liệu này chỉ áp dụng cho phiên bản mã nguồn mới nhất SIMS.0(2).zip, không áp dụng cho những phiên bản SIMS cũ hoặc hệ thống SIMS 2.0 đã phát triển trước đây.

# 2. Mục đích của đợt chỉnh sửa

Hệ thống SIMS đã trải qua quá trình refactor RF01–RF06 nhằm đáp ứng góp ý của giảng viên, đặc biệt là việc chuyển đổi từ mô hình Section-centric sang Class-centric, phân tách các nghiệp vụ, cải thiện giao diện và bổ sung dữ liệu mẫu.

Phiên bản hiện tại đã có nền tảng chức năng tương đối hoàn chỉnh. Tuy nhiên, một số vấn đề về Single Responsibility Principle, phân chia tầng nghiệp vụ, trải nghiệm sử dụng, tính toàn vẹn dữ liệu và bằng chứng kiểm thử vẫn chưa được giải quyết đầy đủ.

Đợt Final Refinement nhằm hoàn thiện những vấn đề còn lại trước khi nghiệm thu và đóng băng mã nguồn.

Các mục tiêu chính bao gồm:

- Hoàn thiện việc phân tách trách nhiệm trong mã nguồn.
- Giảm sự phụ thuộc vào CsvAcademicRecords.
- Cải thiện khả năng bảo trì và kiểm thử.
- Hoàn thiện luồng tạo và quản lý thời khóa biểu.
- Cải thiện Dropdown, Student Picker và Sidebar.
- Kiểm tra tính toàn vẹn giữa dữ liệu CSV và SQL Server.
- Hạn chế các rủi ro khi thực hiện nhiều thao tác đồng thời.
- Xác minh lại dữ liệu mẫu.
- Kiểm chứng hiệu năng xử lý tập dữ liệu lớn.
- Hoàn thành Automated Testing và Manual UAT.
- Cập nhật tài liệu thiết kế phù hợp với mã nguồn thực tế.
- Chuẩn bị phiên bản bàn giao có thể chạy trên máy tính khác.

Đợt nâng cấp này không được mở rộng thành một dự án phát triển chức năng mới.

# 3. Hiện trạng hệ thống trước Final Refinement

## 3.1. Đối chiếu góp ý của giảng viên

| ID | Yêu cầu | Hiện trạng |
|---|---|---|
| LF01 | Rà soát luồng chạy website | Đã triển khai, còn thiếu nghiệm thu đầy đủ. |
| LF02 | Có dữ liệu mẫu trong CSV | Đã triển khai bộ dữ liệu demo và seeder. |
| LF03 | Lựa chọn dữ liệu có sẵn bằng Dropdown | Đã triển khai Dropdown và Student Picker. |
| LF04 | Một lớp học được nhiều môn | Đã triển khai Class-centric Model. |
| LF05 | Tách Classes và Terms | Đã triển khai. |
| LF06 | Thêm sinh viên tại Class thay vì Class Section | Đã triển khai. |
| LF07 | Tách chức năng tạo lịch học | Đã triển khai, cần hoàn thiện luồng sử dụng. |
| LF08 | SOLID và Single Responsibility | Đã cải thiện, chưa hoàn thiện toàn bộ trách nhiệm lưu trữ và nghiệp vụ. |

Không cần thực hiện lại các yêu cầu đã đáp ứng nếu không phát hiện lỗi hồi quy.

## 3.2. Kết quả kiểm thử hiện tại

Báo cáo kiểm thử mới nhất:

`Sims.Tests/TestResults/sims-refactor-final.trx`

Thời điểm kết thúc: 03/12/2026, 16:19:10, UTC+7.

| Chỉ số | Kết quả |
|---|---:|
| Total Tests | 26 |
| Executed | 26 |
| Passed | 26 |
| Failed | 0 |
| Skipped | 0 |

Lịch sử kiểm thử của đợt refactor:

| Giai đoạn | Kết quả |
|---|---|
| Refactor Baseline | 21/21 PASS |
| Refactor Integration | 23/23 PASS |
| Refactor Final | 26/26 PASS |

Các kết quả trên là baseline lịch sử được ghi nhận trong mã nguồn bàn giao.

Trước khi thực hiện FR01, Developer phải chạy lại toàn bộ bộ kiểm thử để xác nhận baseline trên môi trường phát triển thực tế.

## 3.3. Các tài liệu cần tham chiếu

| Tài liệu | Mục đích |
|---|---|
| README.md | Hướng dẫn cài đặt và chạy hệ thống. |
| docs/design.md | Thiết kế hệ thống hiện tại. |
| docs/scope-baseline.md | Phạm vi nghiệp vụ đã thống nhất. |
| docs/refactoring-specification.md | Đặc tả refactor RF01–RF06. |
| docs/refactor-phases.md | Trạng thái triển khai từng giai đoạn. |
| docs/refactor-operations.md | Hướng dẫn migration, demo và rollback. |
| docs/verification.md | Bằng chứng kiểm thử và nghiệm thu. |
| docs/assignment-part-1.md | Nội dung liên quan Assignment Part 1. |
| docs/assignment-part-2.md | Nội dung liên quan Assignment Part 2. |

Trong đó, docs/refactor-phases.md đã xác định rõ RF02 mới hoàn thành một phần, còn RF06 chưa hoàn thành toàn bộ Manual UAT và Accessibility Testing.

Đây là hai nhóm vấn đề trọng tâm cần xử lý trong Final Refinement.

# 4. Phạm vi hệ thống được giữ nguyên

## 4.1. Sáu module chức năng

| ID | Module |
|---|---|
| M01 | Student Management |
| M02 | Course Management |
| M03 | Academic Scheduling |
| M04 | Account Management |
| M05 | Academic Records |
| M06 | Data Processing |

Không bổ sung module thứ bảy.

## 4.2. Ba vai trò người dùng

- Administrator.
- Faculty.
- Student.

Không bổ sung Super Administrator, Moderator, Parent hoặc Guest Portal riêng.

## 4.3. Công nghệ

Tiếp tục sử dụng:

- C# và .NET 10.
- ASP.NET Core MVC.
- Razor Views.
- HTML, CSS và JavaScript.
- CSV.
- SQL Server.
- ASP.NET Core Identity.
- Entity Framework Core.
- Dependency Injection.
- xUnit.

Không chuyển đổi sang React, Angular, Blazor hoặc kiến trúc Microservices.

Không chuyển toàn bộ dữ liệu học vụ từ CSV sang SQL Server.

## 4.4. Domain Model

Giữ nguyên mô hình Class-centric đã triển khai.

Các entity chính bao gồm:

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

Quan hệ nghiệp vụ:

```text
Academic Program
    ├── Students
    ├── Courses
    └── Student Classes
            ├── Class Enrollments
            │       └── Students
            └── Class Sections
                    ├── Course
                    ├── Faculty Account
                    ├── Class Meetings
                    └── Academic Results

Academic Term
    └── Student Classes
```

Quy tắc bắt buộc:

- Một Class thuộc một Academic Program và một Term.
- Một Class có thể học nhiều môn.
- Mỗi Section đại diện cho một môn học của Class.
- Mỗi Section có một Faculty phụ trách.
- Một sinh viên chỉ thuộc một Class trong cùng Term.
- ClassEnrollment là nguồn danh sách thành viên chính.
- Section không quản lý một danh sách sinh viên độc lập.
- Kết quả học tập được xác định theo Student và Section.
- Không tạo lại Student–Course Assignment như một nguồn dữ liệu song song.

Không thay đổi các quy tắc trên trong đợt Final Refinement.

# 5. FR00 – Preparation and Baseline Protection

FR00 là bước chuẩn bị bắt buộc trước bốn giai đoạn Final Refinement, không phải một giai đoạn phát triển nghiệp vụ mới.

## 5.1. Kiểm tra môi trường

Xác định:

- Đường dẫn project đang làm việc.
- Phiên bản .NET SDK.
- SQL Server instance.
- Identity connection string.
- AcademicData path.
- Cấu hình Development.
- Cấu hình kiểm thử.
- Trạng thái dữ liệu hiện tại.

Không sử dụng mặc định đường dẫn hoặc connection string của máy tính khác.

## 5.2. Tạo checkpoint

Trước khi thay đổi mã nguồn:

- Tạo Git commit hoặc source checkpoint.
- Sao lưu thư mục dữ liệu CSV.
- Sao lưu SQL Server Identity.
- Ghi nhận schema hiện tại.
- Ghi nhận số lượng bản ghi.
- Ghi nhận checksum của các tệp CSV quan trọng.
- Ghi nhận kết quả build và test baseline.

Nếu không sử dụng Git, phải tạo source snapshot có thể phục hồi.

Không ghi đè checkpoint RF01–RF06 đang tồn tại.

## 5.3. Chạy baseline

Tại thư mục Solution, thực hiện:

```powershell
dotnet restore Sims.slnx
dotnet build Sims.slnx -c Debug
dotnet build Sims.slnx -c Release
```

Cấu hình SQL Server test riêng:

```powershell
$env:SIMS_TEST_SQL_CONNECTION = 'Server=.\SQLEXPRESS;Database=SimsIdentity_Test;Integrated Security=True;TrustServerCertificate=True'

dotnet test Sims.slnx -c Release --logger 'trx;LogFileName=sims-final-refinement-baseline.trx'

Remove-Item Env:SIMS_TEST_SQL_CONNECTION
```

Connection string trên chỉ là ví dụ và phải được điều chỉnh phù hợp với môi trường thực tế.

Không chạy Integration Tests trên database đang sử dụng để trình diễn hoặc lưu trữ dữ liệu làm việc.

## 5.4. Điều kiện bắt đầu FR01

- Build thành công.
- Baseline tests được thực thi đầy đủ.
- Không có lỗi nghiêm trọng chưa được xác định.
- Có checkpoint mã nguồn và dữ liệu.
- Có phương án rollback.

Nếu baseline khác với 26/26 PASS đã ghi nhận, phải xác định nguyên nhân trước khi tiếp tục.

# 6. FR01 – Complete SOLID & SRP Refactoring

## 6.1. Mục tiêu

Hoàn thiện phần refactor kiến trúc còn dang dở của RF02.

Tập trung vào Single Responsibility Principle, Interface Segregation Principle và Dependency Inversion Principle.

Không xây dựng lại kiến trúc toàn bộ hệ thống.

## 6.2. Vấn đề hiện tại

Trong Program.cs, bốn interface sau vẫn sử dụng chung một implementation CsvAcademicRecords:

- IAcademicRecords.
- ISchedulingRecords.
- ITermRecords.
- IClassRecords.

Các tệp:

```text
Infrastructure/
    CsvAcademicRecords.cs
    CsvClasses.cs
    CsvSchedulingRecords.cs
    CsvRecordDeletion.cs
    CsvClassMigration.cs
```

đều là các phần của cùng một partial class CsvAcademicRecords.

Mặc dù việc tách thành các tệp giúp tổ chức mã nguồn tốt hơn, lớp này vẫn đảm nhận nhiều nhóm trách nhiệm:

- Student Management.
- Academic Program Management.
- Course Management.
- Academic Term Management.
- Class Management.
- Class Enrollment.
- Section Management.
- Faculty Assignment.
- Scheduling.
- Referential Integrity.
- Record Deletion.
- Legacy Data Migration.
- CSV Initialization.
- Shared File Locking.

CsvAcademicResults đã được tách thành implementation riêng, nhưng vẫn phụ thuộc trực tiếp vào CsvAcademicRecords để lấy ResultTable, truy xuất Section, Student, roster và cơ chế khóa ghi.

Do đó, mục tiêu FR01 là phân tách trách nhiệm thực tế, không chỉ đổi tên hoặc di chuyển các phương thức sang tệp mới.

## 6.3. Kiến trúc mục tiêu

```text
Presentation
    Controllers
    Razor Views
    ViewModels

Application
    Academic Catalog Operations
    Class Operations
    Section Operations
    Scheduling Operations
    Academic Result Operations
    Data Integrity Rules

Domain
    Domain Models
    Business Rules
    Interfaces
    ScheduleConflictValidator

Infrastructure
    CSV Repositories
    Shared CSV Storage
    CSV Write Coordination
    Data Migration
    Identity Persistence
```

Đây là kiến trúc logic.

Không bắt buộc tạo thêm Visual Studio Project.

## 6.4. Tách nhóm trách nhiệm lưu trữ

Cấu trúc đề xuất:

| Thành phần mục tiêu | Trách nhiệm |
|---|---|
| CsvAcademicRepository | Student, Program và Course persistence. |
| CsvTermRepository | Truy xuất và lưu trữ Academic Term. |
| CsvClassRepository | StudentClass và ClassEnrollment persistence. |
| CsvSectionRepository | Section và quan hệ Faculty. |
| CsvScheduleRepository | ClassMeeting persistence. |
| CsvAcademicResults | AcademicResult persistence. |
| CsvAcademicStore | Quản lý các CsvTable và cấu hình lưu trữ dùng chung. |
| CsvWriteCoordinator | Điều phối khóa ghi và các thao tác liên quan nhiều tệp. |
| CsvMigrationService | Chuyển đổi schema và dữ liệu legacy. |
| DataIntegrityService | Kiểm tra tính toàn vẹn dữ liệu. |

Tên lớp có thể thay đổi để phù hợp với coding convention hiện tại.

Không bắt buộc phải tạo chính xác chín lớp trên nếu một số trách nhiệm có thể được tổ chức chung một cách hợp lý.

Tuy nhiên, không được tiếp tục tập trung toàn bộ nghiệp vụ vào một lớp CsvAcademicRecords lớn.

## 6.5. Phân biệt Shared Storage và Business Logic

CsvAcademicStore được phép quản lý tập hợp các CsvTable vì trách nhiệm của thành phần này là tổ chức và cung cấp hạ tầng lưu trữ.

CsvAcademicStore không được trở thành một lớp mới chứa toàn bộ nghiệp vụ cũ.

Ví dụ, Shared Storage có thể chịu trách nhiệm:

- Xác định thư mục CSV.
- Khởi tạo các bảng.
- Cung cấp cơ chế đọc và ghi.
- Điều phối khóa.
- Cung cấp snapshot dữ liệu khi cần thiết.

Không đưa vào Shared Storage:

- Kiểm tra sinh viên đủ điều kiện vào lớp.
- Phân công giảng viên.
- Xác định quyền truy cập của Faculty.
- Kiểm tra xung đột lịch.
- Điều kiện cập nhật kết quả học tập.
- Các quy tắc quản lý hồ sơ sinh viên.

Các quy tắc này phải nằm trong nhóm nghiệp vụ phù hợp.

## 6.6. Tổ chức Application Services

Chỉ bổ sung Service khi cần điều phối một use case hoặc nhiều Repository.

| Service đề xuất | Trách nhiệm |
|---|---|
| AcademicCatalogService | Quy tắc liên quan Student, Program và Course. |
| TermService | Quản lý kỳ học và kiểm tra dữ liệu liên quan. |
| ClassService | Quản lý Class và Class Enrollment. |
| SectionService | Tổ chức môn học cho Class và phân công Faculty. |
| TimetableService | Điều phối việc tạo, sửa và xóa lịch. |
| AcademicResultService | Điều phối quy tắc lưu kết quả học tập. |
| DataIntegrityService | Kiểm tra quan hệ dữ liệu. |

Không tạo Service chỉ chứa một lời gọi chuyển tiếp sang Repository mà không mang lại giá trị thiết kế.

Không chia một nghiệp vụ nhỏ thành quá nhiều lớp.

## 6.7. Hoàn thiện Interface Segregation

Hiện tại ISchedulingRecords kế thừa ITermRecords, đồng thời chứa các phương thức liên quan đến Section, Meeting, roster và timetable.

IClassRecords cũng đang chứa một số phương thức liên quan trực tiếp đến Section và phạm vi giảng dạy.

Cần rà soát và phân chia theo nhu cầu của thành phần sử dụng.

Ví dụ:

```text
IAcademicRecords
ITermRecords
IClassRecords
ISectionRecords
IScheduleRecords
IAcademicResults
```

Các tên interface hiện hành có thể tiếp tục được sử dụng để giảm ảnh hưởng đến mã nguồn.

Yêu cầu chính:

- TermsController không cần phụ thuộc toàn bộ chức năng Scheduling.
- ClassesController chỉ phụ thuộc các abstraction cần thiết cho Class.
- SectionsController sử dụng abstraction quản lý Section.
- TimetableController sử dụng abstraction quản lý lịch và dữ liệu tra cứu cần thiết.
- AccountAdministration sử dụng abstraction phù hợp để kiểm tra liên kết tài khoản.
- CsvAcademicResults không phụ thuộc trực tiếp vào CsvAcademicRecords như một nguồn chứa toàn bộ nghiệp vụ.

Có thể dùng chung các thành phần đọc dữ liệu khi cần, nhưng phải tránh tạo vòng phụ thuộc giữa Repository và Service.

## 6.8. Hoàn thiện Dependency Injection

Program.cs phải đăng ký các implementation phù hợp với từng nhóm trách nhiệm.

Ví dụ định hướng:

```csharp
services.AddSingleton<CsvAcademicStore>();

services.AddSingleton<IAcademicRecords, CsvAcademicRepository>();
services.AddSingleton<ITermRecords, CsvTermRepository>();
services.AddSingleton<IClassRecords, CsvClassRepository>();
services.AddSingleton<ISectionRecords, CsvSectionRepository>();
services.AddSingleton<IScheduleRecords, CsvScheduleRepository>();
services.AddSingleton<IAcademicResults, CsvAcademicResults>();
```

Đây là ví dụ thiết kế mục tiêu, không phải đoạn mã có thể sao chép trực tiếp mà không điều chỉnh.

Các Service có dependency vào IdentityDatabase hoặc UserManager phải sử dụng lifetime phù hợp.

Không inject Scoped Service vào Singleton Service theo cách làm sai vòng đời của dependency.

Các thành phần có trạng thái dùng chung phải bảo đảm thread safety.

## 6.9. Bảo toàn Shared CSV Locking

Đây là yêu cầu bắt buộc trong quá trình tách Repository.

Mã nguồn hiện tại sử dụng `academic.lock` để điều phối thao tác ghi dữ liệu giữa nhiều instance của CSV store.

Khi refactor:

- Tiếp tục sử dụng khóa ghi dùng chung cho cùng thư mục dữ liệu.
- Không tạo một khóa riêng biệt cho từng Repository nếu các Repository có quan hệ dữ liệu với nhau.
- Không thay thế hoàn toàn khóa tệp bằng một object lock chỉ hoạt động trong một process.
- Kiểm tra dữ liệu và ghi dữ liệu phải nằm trong phạm vi khóa phù hợp.
- Không thực hiện nested lock gây deadlock.
- Không đọc dữ liệu cũ ngoài khóa rồi ghi đè dữ liệu mới.
- Không làm mất cơ chế phục hồi khi tạo Class gặp lỗi ghi nhiều tệp.
- Không làm mất khả năng chạy lại migration khi bị gián đoạn.

Các thao tác liên quan đến SQL Server và CSV phải giữ thứ tự khóa nhất quán.

Không tuyên bố dữ liệu CSV và SQL Server có distributed transaction nếu hệ thống thực tế không triển khai cơ chế đó.

## 6.10. Bảo toàn các thành phần đang hoạt động tốt

Ưu tiên giữ lại:

- CsvTable<T>.
- ScheduleConflictValidator.
- CsvExchange.
- ImportPreviews.
- AccountSession.
- AccountAdministration.
- TimeProvider.
- ASP.NET Core Identity.
- Các cơ chế kiểm tra quyền truy cập hiện tại.

CsvAcademicResults có thể tiếp tục là implementation riêng nhưng cần giảm coupling với implementation lưu trữ lớn.

Không viết lại ScheduleConflictValidator nếu thuật toán hiện tại đáp ứng đúng nghiệp vụ và có test phù hợp.

## 6.11. Áp dụng năm nguyên tắc SOLID

| Nguyên tắc | Yêu cầu hoàn thiện |
|---|---|
| SRP | Tách các nhóm trách nhiệm có lý do thay đổi khác nhau. |
| OCP | Cho phép thay đổi quy tắc và mở rộng hành vi với tác động tối thiểu đến thành phần khác. |
| LSP | Các implementation tuân thủ hợp đồng của abstraction. |
| ISP | Interface phù hợp với nhu cầu của từng client. |
| DIP | Thành phần cấp cao phụ thuộc abstraction thay vì chi tiết lưu trữ. |

Không tạo implementation giả hoặc design pattern không cần thiết chỉ để minh họa SOLID trong báo cáo.

Nếu chỉ có một implementation của một interface, không được tuyên bố LSP đã được chứng minh đầy đủ bằng khả năng thay thế chưa từng được kiểm thử.

## 6.12. Tiêu chí nghiệm thu FR01

| ID | Acceptance Criteria |
|---|---|
| FR01-AC01 | Các nhóm lưu trữ Academic, Class, Term, Section và Schedule được phân tách trách nhiệm phù hợp. |
| FR01-AC02 | Không còn phụ thuộc không cần thiết vào implementation CsvAcademicRecords tập trung. |
| FR01-AC03 | CsvAcademicResults sử dụng các abstraction và hạ tầng phù hợp. |
| FR01-AC04 | Các Controller không phụ thuộc những interface quá rộng khi không cần thiết. |
| FR01-AC05 | Dependency Injection được đăng ký đúng lifetime. |
| FR01-AC06 | Không xuất hiện circular dependency. |
| FR01-AC07 | Shared CSV Write Lock được bảo toàn. |
| FR01-AC08 | Migration và cơ chế phục hồi dữ liệu tiếp tục hoạt động. |
| FR01-AC09 | Dữ liệu vận hành và schema hiện hành không bị thay đổi ngoài dự kiến. |
| FR01-AC10 | Toàn bộ test hồi quy và test mới của giai đoạn đạt yêu cầu. |
| FR01-AC11 | Không phát sinh lỗi chức năng hoặc lỗi phân quyền do refactor. |
| FR01-AC12 | Có tài liệu giải thích kiến trúc trước và sau khi cải tiến. |

# 7. FR02 – Final Workflow & UI/UX Refinement

## 7.1. Mục tiêu

Hoàn thiện trải nghiệm sử dụng theo những góp ý của giảng viên.

Không thay đổi toàn bộ nhận diện giao diện và không bổ sung mục Sidebar mới ngoài cấu trúc đã thống nhất.

## 7.2. Hoàn thiện Create Schedule

### Vấn đề hiện tại

Trong `Views/Timetable/Index.cshtml`, nút Create Schedule chỉ hiển thị khi Administrator đã chọn Section.

```cshtml
@if (admin && sectionId.HasValue)
{
    // Create schedule link
}
```

Trong TimetableController, phương thức Meeting hiện yêu cầu Guid id đại diện cho Section đã tồn tại.

Do đó, Administrator phải lựa chọn Section trước khi có thể mở biểu mẫu tạo lịch.

### Yêu cầu thay đổi

Tách rõ hai use case:

- Create Schedule: tạo lịch từ trang Timetable mà không cần chọn Section trước.
- Edit Schedule: chỉnh sửa lịch đã tồn tại.

Nút Create Schedule phải luôn hiển thị cho Administrator trên trang Timetable.

Nếu chưa có Class hoặc Section hợp lệ, biểu mẫu phải cung cấp Empty State và hướng dẫn tạo dữ liệu cần thiết.

Faculty và Student không được nhìn thấy hoặc truy cập các thao tác quản lý lịch.

### Luồng tạo lịch mới

```text
Timetable
    |
Create Schedule
    |
Select Academic Term
    |
Select Class
    |
Select Class Section
    |
Automatically Display Course and Faculty
    |
Select Day, Start Time, End Time and Room
    |
Validate Schedule
    |
Save
    |
Return to Filtered Timetable
```

### Biểu mẫu Create Schedule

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

Tên môn học và Faculty được lấy từ Section đã chọn.

Không cho phép người dùng nhập lại CourseCode hoặc FacultyEmail.

### Quy tắc xử lý

- Term phải tồn tại.
- Class phải thuộc Term đã chọn.
- Section phải thuộc Class đã chọn.
- Faculty được xác định từ Section.
- Room phải thuộc danh sách được cấu hình hoặc được phép theo quy tắc chỉnh sửa dữ liệu lịch hiện có.
- Day of Week phải hợp lệ.
- Start Time phải trước End Time.
- Backend phải kiểm tra toàn bộ quan hệ và xung đột.
- Khi đổi Term, reset Class và Section không còn phù hợp.
- Khi đổi Class, reset Section không còn phù hợp.
- Khi validation thất bại, giữ lại dữ liệu người dùng đã chọn.
- Khi lưu thành công, chuyển về Timetable với bộ lọc phù hợp.

Không tạo logic lưu lịch thứ hai độc lập với SaveMeeting hiện có.

Create Schedule và Edit Schedule phải sử dụng chung quy tắc nghiệp vụ.

### Tệp mã nguồn cần xem xét

```text
Controllers/TimetableController.cs
Models/SchedulingModels.cs
Views/Timetable/Index.cshtml
Views/Timetable/Meeting.cshtml
wwwroot/js/site.js
```

Có thể bổ sung một CreateScheduleViewModel hoặc View riêng nếu cần.

## 7.3. Hoàn thiện Timetable View

Giữ nguyên Week và Month View đã có.

Cần kiểm tra:

- Bộ lọc Term, Class, Section và Faculty.
- Hiển thị đúng Class Code.
- Hiển thị đúng Course Name.
- Hiển thị ngày, giờ và phòng học.
- Hiển thị giảng viên khi cần thiết cho Administrator.
- Edit và Remove chỉ dành cho Administrator.
- Duy trì bộ lọc khi chuyển Week và Month.
- Không làm mất bộ lọc sau khi tạo hoặc chỉnh sửa lịch.
- Empty State rõ ràng khi chưa có dữ liệu.

Weekly Calendar dạng lưới trực quan và Schedule List riêng chỉ là cải tiến tùy chọn.

Không bắt buộc xây dựng lại Calendar nếu giao diện hiện tại đã đáp ứng việc xem và quản lý lịch.

## 7.4. Hoàn thiện Student Picker

Student Picker hiện có nền tảng tìm kiếm, phân trang và lưu lựa chọn.

Chỉ bổ sung các cải tiến cần thiết:

- Hiển thị số sinh viên đang được chọn.
- Hiển thị danh sách sinh viên đã chọn.
- Select All Visible Students.
- Clear Selection.
- Giữ lựa chọn khi chuyển trang tìm kiếm.
- Loại bỏ lựa chọn khi người dùng bỏ chọn sinh viên.
- Reset lựa chọn không hợp lệ khi thay đổi Program hoặc Term.
- Hiển thị lỗi rõ ràng nếu một sinh viên không còn đủ điều kiện.

Select All chỉ áp dụng cho danh sách đang hiển thị, không tự động chọn toàn bộ 100.000 sinh viên.

Không tải toàn bộ tập dữ liệu vào trình duyệt.

Cần xử lý việc phản hồi tìm kiếm cũ đến sau phản hồi mới để tránh hiển thị danh sách không phù hợp với bộ lọc hiện hành.

### Tệp liên quan

```text
Controllers/ClassesController.cs
Models/ClassModels.cs
Views/Classes/Form.cshtml
Views/Classes/Details.cshtml
Views/Classes/_StudentPicker.cshtml
wwwroot/js/site.js
```

## 7.5. Hoàn thiện Sidebar

### Cấu trúc điều hướng giữ nguyên

Administrator:

```text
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

Faculty:

```text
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

Student:

```text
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

Giữ nguyên 12 mục nghiệp vụ Administrator, 5 mục Faculty và 6 mục Student.

### Cải thiện trạng thái Sidebar

Trong `_Layout.cshtml`, trạng thái mở/thu gọn được khởi tạo bằng `setExpanded(false)`.

Cần điều chỉnh:

- Desktop mặc định mở khi chưa có lựa chọn được lưu.
- Lưu trạng thái mở hoặc thu gọn khi người dùng chuyển trang.
- Mobile mặc định đóng.
- Hỗ trợ mở và đóng Sidebar bằng bàn phím.
- Escape đóng Sidebar trên màn hình nhỏ.
- Giữ focus phù hợp sau khi đóng.
- Giữ cơ chế khôi phục vị trí cuộn.
- Duy trì chính xác trạng thái Active Navigation.
- Không làm hỏng giao diện nếu trình duyệt không cho phép sử dụng sessionStorage hoặc localStorage.

Trạng thái giao diện có thể lưu theo vai trò trong sessionStorage.

Không cần thêm bảng dữ liệu để lưu tùy chọn Sidebar.

## 7.6. Chuẩn hóa điều hướng theo ngữ cảnh

Các liên kết nghiệp vụ phải giúp người dùng tiếp tục công việc mà không phải lựa chọn lại dữ liệu nhiều lần.

| Trang | Contextual Action |
|---|---|
| Academic Programs | View Courses hoặc View Students. |
| Academic Terms | View Classes. |
| Students | Add to Class. |
| Classes | Manage Class Sections. |
| Class Details | Add Students. |
| Class Details | View Timetable. |
| Class Sections | Create Schedule. |
| Faculty My Classes | Open Academic Results. |
| Student My Class | View My Courses. |

Chỉ triển khai những liên kết hữu ích và phù hợp với vai trò.

Các liên kết đến Timetable có thể truyền Term, Class và Section để điền sẵn biểu mẫu Create Schedule.

Không tạo nhiều implementation cho cùng một nghiệp vụ.

## 7.7. Rà soát tất cả biểu mẫu

Yêu cầu chung:

- Chọn dữ liệu có sẵn bằng Dropdown hoặc Searchable Picker.
- Không yêu cầu nhập mã sinh viên đã tồn tại.
- Không yêu cầu nhập email giảng viên để phân công.
- Không yêu cầu nhập lại mã chương trình đào tạo.
- Không yêu cầu nhập lại mã Term, Class hoặc Section.

Các trường tạo dữ liệu mới như tên, mã mới và nhận xét vẫn được nhập thủ công.

Tất cả biểu mẫu phải có:

- Label.
- Required Field Indicator khi phù hợp.
- Validation Message.
- Save và Cancel.
- Giá trị được giữ lại khi validation thất bại.
- Thông báo thành công hoặc thất bại.
- Kiểm tra quyền truy cập tại backend.

Các Dropdown không thay thế cho server-side validation.

## 7.8. Rà soát Dashboard

Chỉ điều chỉnh khi phát hiện dữ liệu hiển thị sai.

Administrator Dashboard phải phân biệt Class và Class Section.

Faculty Dashboard phải tránh đếm trùng một sinh viên nếu Faculty dạy nhiều môn trong cùng Class.

Student Dashboard phải sử dụng đúng hồ sơ và Class của sinh viên đang đăng nhập.

Không bổ sung biểu đồ hoặc báo cáo nâng cao nếu không phục vụ trực tiếp mục đích hiện tại.

## 7.9. Responsive và Accessibility

Thực hiện kiểm tra các nhóm trang chính trên:

- Desktop.
- Laptop.
- Tablet.
- Mobile.

Yêu cầu:

- Không xuất hiện tràn nội dung toàn trang.
- Data Table có thể cuộn phù hợp trên màn hình nhỏ.
- Các thao tác chính có thể sử dụng bằng bàn phím.
- Focus Indicator hiển thị rõ.
- Các nút icon có Accessible Name.
- Dropdown có label.
- Dialog hỗ trợ focus management.
- Student Picker có trạng thái thông báo phù hợp.
- Không dùng màu sắc làm phương tiện duy nhất thể hiện trạng thái.
- Kiểm tra tương phản theo mục tiêu WCAG 2.2 AA đối với các thành phần thuộc phạm vi.

Không tuyên bố toàn bộ website đạt WCAG 2.2 AA nếu chưa kiểm tra đầy đủ các tiêu chí áp dụng.

## 7.10. Tiêu chí nghiệm thu FR02

| ID | Acceptance Criteria |
|---|---|
| FR02-AC01 | Create Schedule luôn xuất hiện cho Administrator. |
| FR02-AC02 | Administrator tạo lịch mà không cần lọc Section trước. |
| FR02-AC03 | Term, Class và Section được lựa chọn theo quan hệ phụ thuộc. |
| FR02-AC04 | Faculty và Course được xác định từ Section. |
| FR02-AC05 | Backend từ chối dữ liệu Dropdown không hợp lệ. |
| FR02-AC06 | Edit và Delete Schedule tiếp tục hoạt động. |
| FR02-AC07 | Week và Month View không bị hồi quy. |
| FR02-AC08 | Sidebar giữ trạng thái khi chuyển trang trên desktop. |
| FR02-AC09 | Sidebar hoạt động phù hợp trên mobile. |
| FR02-AC10 | Student Picker duy trì lựa chọn khi phân trang. |
| FR02-AC11 | Các biểu mẫu giữ dữ liệu khi validation thất bại. |
| FR02-AC12 | Cấu trúc Sidebar giữ đúng 12/5/6 mục nghiệp vụ. |
| FR02-AC13 | Không có liên kết điều hướng bị hỏng. |
| FR02-AC14 | Các chức năng bị giới hạn quyền vẫn được bảo vệ ở backend. |
| FR02-AC15 | Các vấn đề responsive và accessibility thuộc phạm vi được kiểm tra và xử lý. |

# 8. FR03 – Data Integrity, Security & Performance Verification

## 8.1. Mục tiêu

Đảm bảo tính nhất quán dữ liệu, bảo mật và hiệu năng sau khi tách các thành phần lưu trữ.

Không mở rộng thành một hệ thống giám sát hoặc quản trị cơ sở dữ liệu phức tạp.

## 8.2. CSV Schema được bảo toàn

| Tệp CSV | Phương án |
|---|---|
| programs.csv | Giữ nguyên |
| students.csv | Giữ nguyên |
| courses.csv | Giữ nguyên |
| terms.csv | Giữ nguyên |
| classes.csv | Giữ nguyên |
| class-enrollments.csv | Giữ nguyên |
| sections.csv | Giữ nguyên |
| meetings.csv | Giữ nguyên |
| academic-records.csv | Giữ nguyên |

Không bổ sung bảng CSV mới nếu không cần thiết để sửa lỗi.

Không tái kích hoạt enrollments.csv hoặc section-enrollments.csv làm nguồn dữ liệu nghiệp vụ.

Các tệp legacy và logic migration vẫn được bảo toàn để phục vụ chuyển đổi hoặc phục hồi khi cần.

## 8.3. Xây dựng công cụ kiểm tra toàn vẹn dữ liệu

Đề xuất bổ sung lệnh quản trị kỹ thuật:

```powershell
dotnet run --project .\Sims -- verify-academic-data
```

Đây là lệnh mới cần triển khai, chưa tồn tại trong phiên bản baseline.

Không xây dựng một trang Data Integrity Management riêng trên website.

Lệnh kiểm tra phải sử dụng các đường dẫn AcademicData và SQL Server đang được cấu hình.

### Kiểm tra CSV

- Tệp dữ liệu tồn tại.
- Header đúng schema.
- Các bản ghi có đúng số trường.
- Guid hợp lệ.
- Ngày tháng hợp lệ.
- Kiểu dữ liệu hợp lệ.
- Không trùng khóa chính.
- Không trùng quan hệ ClassEnrollment.
- Không trùng AcademicResult theo Student và Section.

### Kiểm tra quan hệ

| Quan hệ | Điều kiện |
|---|---|
| Student → Program | Program tồn tại. |
| Course → Program | Program tồn tại. |
| Class → Program | Program tồn tại. |
| Class → Term | Term tồn tại. |
| ClassEnrollment → Class | Class tồn tại. |
| ClassEnrollment → Student | Student tồn tại. |
| ClassEnrollment → Program | Student và Class phù hợp chương trình. |
| ClassEnrollment → Term | Một Student không thuộc nhiều Class cùng Term. |
| Section → Class | Class tồn tại. |
| Section → Course | Course tồn tại và phù hợp chương trình. |
| Section → Faculty | Tài khoản Faculty tồn tại và đúng vai trò. |
| Meeting → Section | Section tồn tại. |
| AcademicResult → Student | Student tồn tại. |
| AcademicResult → Section | Section tồn tại. |
| AcademicResult → Class | Student có Class Enrollment phù hợp. |
| Student Account → Student | Hồ sơ Student tồn tại. |

Cần phân biệt dữ liệu sai quan hệ với dữ liệu lịch sử hợp lệ.

Ví dụ, Faculty đã bị vô hiệu hóa nhưng vẫn có Section lịch sử không mặc định là lỗi tham chiếu.

Môn học đã đóng hoặc sinh viên đã Inactive vẫn có thể có lịch sử học tập hợp lệ.

Thông tin UpdatedBy của kết quả học tập có thể được giữ làm lịch sử ngay cả khi tài khoản người cập nhật trước đó không còn hoạt động.

### Kiểm tra lịch học

- Start Time trước End Time.
- Day of Week hợp lệ.
- Không trùng Meeting ID.
- Không trùng lịch của Section.
- Không trùng lịch giữa các Section cùng Class.
- Không trùng lịch Faculty.
- Không trùng phòng học.
- Không trùng lịch sinh viên trong các Term chồng lấn.

Tái sử dụng ScheduleConflictValidator thay vì viết thuật toán kiểm tra riêng có thể dẫn đến kết quả không nhất quán.

### Định dạng báo cáo

Ví dụ:

```text
SIMS ACADEMIC DATA VERIFICATION

Academic CSV files:
Records checked:
Identity connection:
Referential integrity errors:
Duplicate records:
Schedule conflicts:
Warnings:
Status:
```

Khi phát hiện lỗi, báo cáo phải chỉ ra bảng, mã bản ghi và lý do phù hợp.

Không in mật khẩu, token hoặc connection string chứa thông tin bí mật.

### Quy tắc an toàn

- Lệnh mặc định chỉ đọc dữ liệu.
- Không tự động sửa bản ghi sai.
- Không tự động xóa bản ghi orphan.
- Không tự động chạy migration.
- Không tự động tạo dữ liệu demo.
- Trả về exit code khác 0 nếu phát hiện lỗi nghiêm trọng.
- Báo cáo rõ nếu SQL Server không thể truy cập.
- Không đánh dấu PASS cho những kiểm tra không thực hiện được.

Cần tránh việc khởi tạo repository trong chế độ kiểm tra làm tự động thay đổi dữ liệu trước khi đọc.

Đối với kiểm tra cần snapshot nhất quán, sử dụng cơ chế đọc phù hợp hoặc yêu cầu tạm dừng các thao tác ghi trong quá trình kiểm tra.

## 8.4. Xử lý dữ liệu CSV bị hỏng

Hiện tại một số truy vấn sử dụng trực tiếp Dictionary Indexer, chẳng hạn truy xuất Class thông qua ClassId của Section.

Nếu CSV bị chỉnh sửa bên ngoài hệ thống và mất quan hệ tham chiếu, ứng dụng có thể phát sinh exception.

Cần thực hiện:

- Phát hiện tham chiếu không hợp lệ.
- Cung cấp lỗi kỹ thuật có thể chẩn đoán.
- Hiển thị thông báo lỗi an toàn cho người dùng.
- Không hiển thị stack trace hoặc đường dẫn dữ liệu nhạy cảm trong môi trường production.
- Không âm thầm bỏ qua bản ghi lỗi làm mất thông tin trong báo cáo.
- Không tiếp tục ghi dữ liệu khi điều kiện toàn vẹn cần thiết không còn được bảo đảm.

Không cần triển khai cơ chế tự sửa dữ liệu CSV phức tạp.

## 8.5. Rà soát Faculty Assignment và Account Activation

### Vấn đề phát hiện

Trong `Identity/AccountAdministration.cs`, các thao tác phân công Faculty sử dụng cơ chế SQL application lock thông qua WithFacultyAssignmentLockAsync.

Phương thức SetActiveAsync hiện chưa sử dụng cùng cơ chế điều phối.

Có rủi ro cạnh tranh khi một Administrator đang phân công Faculty trong khi Administrator khác vô hiệu hóa cùng tài khoản.

### Yêu cầu hoàn thiện

Đồng bộ các thao tác:

- Assign Faculty.
- Replace Assigned Faculty.
- Deactivate Faculty.
- Activate Faculty.
- Delete Faculty Account.

Tiếp tục sử dụng cơ chế SQL application lock hiện có nếu phù hợp.

Bảo toàn thứ tự khóa giữa SQL Server và CSV.

Các thao tác phân công mới phải kiểm tra Faculty đang hoạt động và có đúng Role tại thời điểm thực hiện.

Nếu Faculty bị vô hiệu hóa sau khi đã được phân công hợp lệ, dữ liệu lịch sử vẫn được giữ nguyên. Tài khoản bị vô hiệu hóa không được sử dụng các chức năng được bảo vệ.

Không tự động xóa Section hoặc Academic Result khi vô hiệu hóa Faculty.

Administrator vẫn có thể phân công lại giảng viên theo quy tắc nghiệp vụ.

### Kiểm thử bắt buộc

- Faculty đang hoạt động được phân công.
- Faculty không hoạt động bị từ chối khi phân công mới.
- Tài khoản Student không được dùng làm Faculty.
- Hai thao tác vô hiệu hóa và phân công đồng thời không tạo kết quả trái với thứ tự thực thi hợp lệ.
- Không deadlock.
- Không làm mất tham chiếu lịch sử.
- Session của tài khoản bị vô hiệu hóa không tiếp tục truy cập chức năng nghiệp vụ.

## 8.6. Bảo toàn Security Baseline

Không làm suy yếu các biện pháp bảo mật hiện có:

- Password Hashing.
- Password Policy.
- Login Lockout.
- Anti-forgery Protection.
- HTTPS.
- Secure Cookie.
- Local Redirect Validation.
- Role-Based Authorization.
- Object-Level Authorization.
- Account Activation Status.
- Security Stamp Validation.
- Session Revocation.
- First Login Password Change.

Cần kiểm thử lại truy cập trực tiếp bằng URL và HTTP Request.

Không chỉ kiểm tra việc Sidebar đã ẩn các mục không phù hợp.

## 8.7. Rà soát Demo Dataset

Bộ dữ liệu demo đã tồn tại và không cần xây dựng lại nếu còn hợp lệ.

Quy mô baseline:

| Entity | Records |
|---|---:|
| Academic Programs | 3 |
| Students | 60 |
| Courses | 9 |
| Academic Terms | 2 |
| Classes | 3 |
| Class Enrollments | 60 |
| Class Sections | 9 |
| Class Meetings | 18 |
| Academic Results | 60 |

Theo tài liệu verification, môi trường demo đã tạo:

- Một Administrator Account.
- Sáu Faculty Accounts.
- Sáu Student Accounts.

Không bắt buộc cấp tài khoản cho toàn bộ 60 hồ sơ sinh viên chỉ để trình diễn.

### Yêu cầu

- DemoDataSeeder hoạt động với kiến trúc mới.
- Không tạo dữ liệu trùng khi chạy lại.
- Không ghi đè mật khẩu hoặc dữ liệu demo hiện có ngoài dự kiến.
- Không ghi đè dữ liệu vận hành.
- Faculty ID trong CSV liên kết đúng SQL Server.
- Student Accounts liên kết đúng hồ sơ.
- Dữ liệu không có xung đột lịch.
- Có ít nhất một Class học ba môn.
- Có dữ liệu Academic Results hợp lệ.

Tiếp tục sử dụng môi trường demo riêng theo `docs/refactor-operations.md`.

Không sao chép trực tiếp bộ CSV evidence sang một database SQL Server khác mà chưa xử lý các ID tài khoản liên quan.

## 8.8. Large Dataset Performance Verification

Tiếp tục sử dụng ba quy mô dữ liệu:

- 1.000 sinh viên.
- 10.000 sinh viên.
- 100.000 sinh viên.

### Baseline hiệu năng trước Final Refinement

Đơn vị: millisecond.

| Students | Validate | Import | Search/Filter | Pagination | Picker | Export | Duplicates |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1.000 | 67 | 23 | 41 | 15 | 31 | 23 | 36 |
| 10.000 | 180 | 48 | 71 | 46 | 52 | 83 | 172 |
| 100.000 | 1.401 | 129 | 388 | 375 | 373 | 611 | 1.821 |

Các số liệu được lấy từ docs/verification.md.

Đây là một lượt đo tuần tự trong môi trường local trước Final Refinement.

### Phương pháp đo mới

Đối với mỗi quy mô dữ liệu:

- Thực hiện warm-up nếu phù hợp.
- Chạy mỗi thao tác ít nhất năm lượt đo.
- Ghi Minimum.
- Ghi Average.
- Ghi Median.
- Ghi Maximum.
- Ghi số bản ghi thực sự được xử lý.
- Xác minh thao tác thành công trước khi sử dụng số liệu.

Đối với Import, mỗi lượt đo phải sử dụng dữ liệu hoặc trạng thái lưu trữ tương đương.

Không sử dụng kết quả nhập lại các bản ghi đã tồn tại để so sánh với kết quả nhập dữ liệu mới.

Phân biệt rõ thời gian xử lý một tập dữ liệu lớn với thời gian nhập một số bản ghi vào kho dữ liệu đã chứa nhiều sinh viên.

### Mục tiêu hiệu năng

Duy trì mục tiêu local hiện tại dưới 5 giây cho mỗi thao tác được đo trong cùng điều kiện.

Nếu kết quả vượt ngưỡng, cần phân tích nguyên nhân và xử lý trước khi nghiệm thu.

Nếu phương pháp đo thay đổi đáng kể, phải giải thích trong báo cáo thay vì so sánh trực tiếp các số liệu không tương đương.

Không tuyên bố đáp ứng production load chỉ dựa trên kiểm thử tuần tự local.

## 8.9. Tiêu chí nghiệm thu FR03

| ID | Acceptance Criteria |
|---|---|
| FR03-AC01 | Chín tệp CSV nghiệp vụ giữ đúng schema. |
| FR03-AC02 | Không có bản ghi trùng khóa hoặc tham chiếu không hợp lệ trong dữ liệu được nghiệm thu. |
| FR03-AC03 | Có công cụ kiểm tra tính toàn vẹn CSV và Identity. |
| FR03-AC04 | Công cụ kiểm tra không tự động sửa dữ liệu. |
| FR03-AC05 | Phát hiện và báo cáo được CSV có quan hệ sai. |
| FR03-AC06 | Cơ chế điều phối Faculty Assignment được hoàn thiện. |
| FR03-AC07 | Không làm mất dữ liệu lịch sử khi vô hiệu hóa tài khoản. |
| FR03-AC08 | Authentication và Authorization không bị hồi quy. |
| FR03-AC09 | Demo Seeder tiếp tục hoạt động và có khả năng chạy lại an toàn. |
| FR03-AC10 | Demo CSV liên kết đúng với Identity Database. |
| FR03-AC11 | Có kết quả hiệu năng mới trên ba quy mô dữ liệu. |
| FR03-AC12 | Các phép đo sử dụng phương pháp được mô tả rõ ràng. |
| FR03-AC13 | Các test hồi quy và test mới đạt yêu cầu. |

# 9. FR04 – Final Testing, Acceptance & Delivery

## 9.1. Mục tiêu

Hoàn thành nghiệm thu phiên bản SIMS sau Final Refinement.

FR04 không phải giai đoạn phát triển thêm chức năng.

Chỉ thực hiện sửa lỗi phát hiện trong quá trình kiểm thử, cập nhật tài liệu và chuẩn bị bản bàn giao.

## 9.2. Automated Testing

Giữ lại các test hiện tại trong:

```text
Sims.Tests/
    CsvAcademicRecordsTests.cs
    CsvSchedulingRecordsTests.cs
    ClassMigrationTests.cs
    WebFlowTests.cs
```

Có thể tổ chức lại các tệp test theo kiến trúc mới.

Không xóa test chỉ vì tên lớp hoặc phương thức đã thay đổi.

Nếu test cũ phụ thuộc implementation được thay thế, cập nhật test để kiểm tra hành vi nghiệp vụ tương đương.

Cần bổ sung các tình huống kiểm thử cho những thay đổi mới.

## 9.3. Test Cases trọng tâm

| ID | Test Case |
|---|---|
| FIN-TC01 | Academic Repository hoạt động đúng sau phân tách. |
| FIN-TC02 | Term Repository hoạt động đúng. |
| FIN-TC03 | Class Repository bảo toàn membership. |
| FIN-TC04 | Section Repository bảo toàn quan hệ Class–Course–Faculty. |
| FIN-TC05 | Schedule Repository bảo toàn lịch học. |
| FIN-TC06 | Academic Results hoạt động với dependency mới. |
| FIN-TC07 | Shared Write Lock điều phối nhiều store instance. |
| FIN-TC08 | Thao tác ghi đồng thời không tạo bản ghi trùng. |
| FIN-TC09 | Migration bảo toàn ID và lịch sử. |
| FIN-TC10 | Migration hoặc thao tác nhiều tệp có thể phục hồi khi bị gián đoạn. |
| FIN-TC11 | Administrator truy cập trực tiếp Create Schedule. |
| FIN-TC12 | Tạo lịch bằng Term, Class và Section hợp lệ. |
| FIN-TC13 | Từ chối Section không thuộc Class đã chọn. |
| FIN-TC14 | Từ chối Class không thuộc Term đã chọn. |
| FIN-TC15 | Từ chối Room không hợp lệ. |
| FIN-TC16 | Từ chối Start Time không trước End Time. |
| FIN-TC17 | Phát hiện xung đột giữa các Section cùng Class. |
| FIN-TC18 | Phát hiện xung đột Faculty, Room và Student. |
| FIN-TC19 | Cho phép hai buổi học liền nhau. |
| FIN-TC20 | Chỉnh sửa Meeting không xung đột với chính nó. |
| FIN-TC21 | Faculty không tạo hoặc xóa lịch. |
| FIN-TC22 | Student không tạo hoặc xóa lịch. |
| FIN-TC23 | Student Picker trả về đúng sinh viên đủ điều kiện. |
| FIN-TC24 | Từ chối sinh viên đã thuộc Class khác trong cùng Term. |
| FIN-TC25 | Dữ liệu Dropdown bị sửa trái phép bị từ chối. |
| FIN-TC26 | Faculty không hoạt động bị từ chối khi phân công. |
| FIN-TC27 | Faculty Assignment và Deactivation đồng thời được điều phối đúng. |
| FIN-TC28 | Account Deactivation thu hồi quyền truy cập của phiên cũ. |
| FIN-TC29 | Faculty chỉ được cập nhật kết quả Section được phân công. |
| FIN-TC30 | Student không xem được kết quả của người khác. |
| FIN-TC31 | Data Integrity Verification phát hiện khóa trùng. |
| FIN-TC32 | Data Integrity Verification phát hiện Section thiếu Class. |
| FIN-TC33 | Data Integrity Verification phát hiện Faculty ID không tồn tại. |
| FIN-TC34 | Data Integrity Verification phát hiện AcademicResult sai quan hệ. |
| FIN-TC35 | Data Integrity Verification không thay đổi dữ liệu. |
| FIN-TC36 | Demo Seeder không tạo bản ghi trùng khi chạy lại. |
| FIN-TC37 | CSV Import không bị hồi quy. |
| FIN-TC38 | CSV Export và CSV Formula Injection Protection không bị hồi quy. |
| FIN-TC39 | Tìm kiếm và phân trang trên 100.000 sinh viên. |
| FIN-TC40 | Performance Verification đáp ứng mục tiêu đã xác định. |

Đây là danh sách tình huống kiểm thử trọng tâm, không phải yêu cầu tạo thêm đúng 40 phương thức test.

Các test hiện có đã bao phủ một số tình huống trong bảng và có thể được tái sử dụng.

Không đặt mục tiêu số lượng test một cách tùy ý. Ưu tiên chất lượng, độ bao phủ quy tắc nghiệp vụ và khả năng phát hiện lỗi.

## 9.4. Manual UAT – Administrator

| ID | Nội dung |
|---|---|
| ADM-UAT01 | Đăng nhập và Dashboard. |
| ADM-UAT02 | Sidebar và điều hướng 12 mục nghiệp vụ. |
| ADM-UAT03 | Student Registration. |
| ADM-UAT04 | Search, Filter và Edit Student. |
| ADM-UAT05 | User Account Management. |
| ADM-UAT06 | Bulk Account Creation. |
| ADM-UAT07 | Reset Password và Account Status. |
| ADM-UAT08 | Academic Program Management. |
| ADM-UAT09 | Course Management. |
| ADM-UAT10 | Academic Term Management. |
| ADM-UAT11 | Tạo Class. |
| ADM-UAT12 | Thêm nhiều sinh viên bằng Student Picker. |
| ADM-UAT13 | Loại sinh viên khỏi Class hợp lệ. |
| ADM-UAT14 | Tạo nhiều Class Sections. |
| ADM-UAT15 | Phân công và thay đổi Faculty. |
| ADM-UAT16 | Create Schedule trực tiếp từ Timetable. |
| ADM-UAT17 | Schedule Conflict Validation. |
| ADM-UAT18 | Edit và Delete Schedule. |
| ADM-UAT19 | Week và Month View. |
| ADM-UAT20 | Academic Records. |
| ADM-UAT21 | Import Data. |
| ADM-UAT22 | Export Data. |
| ADM-UAT23 | Account Settings và Logout. |

## 9.5. Manual UAT – Faculty

| ID | Nội dung |
|---|---|
| FAC-UAT01 | Faculty Login. |
| FAC-UAT02 | Dashboard. |
| FAC-UAT03 | Sidebar năm mục nghiệp vụ. |
| FAC-UAT04 | My Classes. |
| FAC-UAT05 | Assigned Sections. |
| FAC-UAT06 | My Students. |
| FAC-UAT07 | My Timetable. |
| FAC-UAT08 | Academic Results. |
| FAC-UAT09 | Cập nhật Pass/Fail và Remarks. |
| FAC-UAT10 | Student nhìn thấy kết quả đã lưu. |
| FAC-UAT11 | Từ chối truy cập Section không được phân công. |
| FAC-UAT12 | Từ chối chức năng quản trị. |
| FAC-UAT13 | Account Settings và Logout. |

## 9.6. Manual UAT – Student

| ID | Nội dung |
|---|---|
| STU-UAT01 | Student Login. |
| STU-UAT02 | Dashboard. |
| STU-UAT03 | Sidebar sáu mục nghiệp vụ. |
| STU-UAT04 | My Class. |
| STU-UAT05 | My Courses. |
| STU-UAT06 | My Timetable. |
| STU-UAT07 | Academic Records. |
| STU-UAT08 | My Profile. |
| STU-UAT09 | Không truy cập được dữ liệu sinh viên khác. |
| STU-UAT10 | Không chỉnh sửa được kết quả học tập. |
| STU-UAT11 | Không truy cập được chức năng quản trị hoặc Faculty. |
| STU-UAT12 | Account Settings và Logout. |

## 9.7. UI/UX và Accessibility UAT

| ID | Nội dung |
|---|---|
| UI-UAT01 | Desktop Layout. |
| UI-UAT02 | Mobile Layout. |
| UI-UAT03 | Sidebar Expand/Collapse. |
| UI-UAT04 | Sidebar State Persistence. |
| UI-UAT05 | Active Navigation. |
| UI-UAT06 | Breadcrumb và Back Navigation. |
| UI-UAT07 | Dropdown Dependencies. |
| UI-UAT08 | Student Picker Search. |
| UI-UAT09 | Student Picker Multi-select. |
| UI-UAT10 | Form Validation. |
| UI-UAT11 | Error và Success Messages. |
| UI-UAT12 | Empty States. |
| UI-UAT13 | Confirmation Dialog. |
| UI-UAT14 | Keyboard Navigation. |
| UI-UAT15 | Visible Focus. |
| UI-UAT16 | Accessible Labels và Names. |
| UI-UAT17 | Color Contrast. |
| UI-UAT18 | Screen Reader Review. |

Có thể sử dụng công cụ tự động hỗ trợ accessibility, kết hợp kiểm thử thủ công.

Không thay thế toàn bộ Manual UAT bằng kết quả quét tự động.

## 9.8. Báo cáo kết quả kiểm thử

Mỗi Test Case phải ghi nhận:

| Thuộc tính | Nội dung |
|---|---|
| Test ID | Mã kiểm thử. |
| Requirement | Yêu cầu liên quan. |
| Preconditions | Điều kiện trước khi kiểm thử. |
| Test Steps | Các bước thực hiện. |
| Expected Result | Kết quả mong đợi. |
| Actual Result | Kết quả thực tế. |
| Status | PASS, FAIL, BLOCKED hoặc NOT RUN. |
| Evidence | Log hoặc Screenshot. |
| Notes | Giới hạn hoặc vấn đề phát hiện. |

Không đánh dấu PASS nếu chưa thực hiện kiểm thử.

Các test bị chặn do thiếu môi trường phải được ghi nhận là BLOCKED hoặc NOT RUN.

## 9.9. Final Build

Thực hiện:

```powershell
dotnet restore Sims.slnx

dotnet build Sims.slnx -c Debug
dotnet build Sims.slnx -c Release

dotnet test Sims.slnx -c Release --logger 'trx;LogFileName=sims-final-acceptance.trx'
```

Phải cấu hình `SIMS_TEST_SQL_CONNECTION` trước khi thực hiện lệnh test cuối để chạy đầy đủ SQL-backed Integration Tests.

Không chấp nhận kết quả thiếu Integration Tests mà không ghi nhận rõ nguyên nhân.

## 9.10. Security and Dependency Review

Thực hiện:

```powershell
dotnet list Sims.slnx package --vulnerable --include-transitive
```

Rà soát:

- Package vulnerabilities.
- Configuration secrets.
- SQL Server connection settings.
- CSV exposure.
- Authentication.
- Authorization.
- Session management.
- Error handling.

Không tự động nâng cấp toàn bộ thư viện chỉ vì có phiên bản mới.

Chỉ cập nhật khi có lý do tương thích hoặc bảo mật phù hợp.

Nếu phát hiện vấn đề bảo mật chưa thể xử lý, phải ghi rõ mức độ ảnh hưởng và không tuyên bố đã nghiệm thu an toàn toàn diện.

## 9.11. Publish và Smoke Test

Ví dụ:

```powershell
dotnet publish .\Sims\Sims.csproj -c Release -o .\publish\Sims
```

Kiểm tra ứng dụng đã publish với cấu hình và bộ dữ liệu demo độc lập.

Smoke Test phải bao gồm:

- Website khởi động.
- Login Page hiển thị.
- Administrator đăng nhập thành công.
- Faculty đăng nhập thành công.
- Student đăng nhập thành công.
- Sidebar phù hợp vai trò.
- Class có nhiều môn.
- Timetable hoạt động.
- Faculty Results hoạt động.
- Student Academic Records hoạt động.
- Logout hoạt động.
- Các trang được bảo vệ từ chối truy cập trái quyền.

Xác minh dữ liệu CSV vận hành không bị đưa vào thư mục publish ngoài dự kiến.

# 10. Cập nhật tài liệu và báo cáo Assignment

## 10.1. Tài liệu kỹ thuật

Cập nhật:

```text
README.md
docs/design.md
docs/scope-baseline.md
docs/refactor-phases.md
docs/refactor-operations.md
docs/verification.md
docs/assignment-part-1.md
docs/assignment-part-2.md
```

Có thể bổ sung:

```text
docs/final-refinement-specification.md
docs/final-refinement-phases.md
docs/final-acceptance.md
```

Không tạo nhiều báo cáo chứa các kết quả kiểm thử mâu thuẫn.

Nên sử dụng docs/verification.md làm nguồn tổng hợp kết quả kiểm thử hiện hành.

Các báo cáo baseline cũ được giữ làm lịch sử và phải có ngày thực hiện.

## 10.2. Cập nhật UML

Các sơ đồ cần nhất quán với mã nguồn sau FR01–FR04:

- Use Case Diagram.
- Class Diagram.
- Package Diagram.
- Logical Architecture Diagram.
- CSV Data Relationship Diagram.

Có thể bổ sung Sequence Diagram cho các quy trình quan trọng nếu hữu ích:

- Create Class.
- Create Multiple Class Sections.
- Create Schedule.
- Update Academic Result.

Sequence Diagram bổ sung không phải điều kiện bắt buộc của Assignment Brief.

Không tạo các lớp hoặc quan hệ trong sơ đồ nếu không tồn tại trong thiết kế thực tế.

## 10.3. Liên hệ Learning Outcomes

| Learning Outcome | Bằng chứng |
|---|---|
| LO1 | OOP, Class Relationships, SOLID và Clean Code. |
| LO2 | Kiến trúc, Domain Model, CSV Schema, Design Patterns và Test Plan. |
| LO3 | Ứng dụng được xây dựng theo thiết kế và cải tiến sau góp ý. |
| LO4 | Automated Tests, Integration Tests, Performance Evidence và đánh giá phương pháp kiểm thử. |

## 10.4. Phân tích trước và sau refactor

Đây là nội dung có giá trị đối với M3 và D1.

Cần trình bày:

| Before Refactoring | After Final Refinement |
|---|---|
| Một implementation chứa nhiều nhóm nghiệp vụ. | Các trách nhiệm được phân tách phù hợp. |
| Class và scheduling storage phụ thuộc chung implementation lớn. | Sử dụng các thành phần nghiệp vụ và lưu trữ chuyên biệt. |
| Interface có phạm vi rộng. | Interface phù hợp nhu cầu client. |
| Academic Results phụ thuộc trực tiếp CsvAcademicRecords. | Giảm coupling với implementation tập trung. |
| Create Schedule phụ thuộc bộ lọc trước đó. | Luồng tạo lịch độc lập, dễ sử dụng. |
| Chưa kiểm tra toàn vẹn toàn bộ dữ liệu. | Có công cụ kiểm tra và báo cáo lỗi quan hệ. |
| Hiệu năng đo một lượt. | Đo nhiều lượt với phương pháp rõ ràng. |
| Manual Acceptance chưa đầy đủ. | Có bằng chứng UAT và Accessibility. |

Chỉ ghi nhận cột After là kết quả đạt được khi mã nguồn và bằng chứng kiểm thử thực tế xác nhận.

Phân tích cả lợi ích và chi phí của refactoring, chẳng hạn:

- Khả năng bảo trì.
- Khả năng đọc hiểu.
- Khả năng kiểm thử.
- Coupling.
- Cohesion.
- Độ phức tạp của dependency.
- Chi phí phối hợp dữ liệu giữa các Repository.

Không kết luận refactoring luôn cải thiện mọi khía cạnh hoặc chắc chắn làm tăng hiệu năng.

# 11. Đóng gói mã nguồn bàn giao

## 11.1. Cấu trúc bàn giao đề xuất

```text
SIMS/
    Sims/
    Sims.Tests/
    docs/
    demo-data/
    test-data/
    Sims.slnx
    README.md
    .gitignore
```

Giữ lại các tệp cấu hình, dữ liệu mẫu và tài liệu cần thiết.

Không đổi cấu trúc thư mục chỉ để phù hợp hoàn toàn với ví dụ trên nếu cấu trúc hiện tại đã hợp lý.

## 11.2. Loại khỏi ZIP bàn giao

- .vs/.
- bin/.
- obj/.
- Các thư mục cache.
- Các thư mục publish không cần thiết.
- .refactor-backup/.
- Các bản sao lưu vận hành không cần thiết.
- Dữ liệu cá nhân thật.
- Mật khẩu.
- API Key.
- Token.
- Thông tin kết nối chứa thông tin xác thực bí mật.

Giữ bản backup tại máy phát triển hoặc nơi lưu trữ phù hợp.

Không xóa backup chỉ để giảm dung lượng bản ZIP.

Các bằng chứng TRX, tài liệu kiểm thử và dữ liệu giả lập cần thiết vẫn được đưa vào bản bàn giao.

## 11.3. Configuration Portability

Không yêu cầu giảng viên sử dụng tên máy SQL Server giống máy Developer.

README phải hướng dẫn:

- Cài .NET SDK phù hợp.
- Cài đặt hoặc kết nối SQL Server.
- Thiết lập ConnectionStrings:Identity.
- Thiết lập AcademicData:Path.
- Khởi tạo Identity Database.
- Tạo tài khoản Administrator.
- Khởi tạo môi trường demo.
- Chạy ứng dụng.
- Chạy Automated Tests.

Sử dụng cấu hình ví dụ hoặc biến môi trường phù hợp.

Không ghi cứng mật khẩu SQL Server hoặc mật khẩu demo.

## 11.4. Kiểm tra bản ZIP cuối cùng

Sau khi đóng gói:

1. Giải nén bản ZIP vào thư mục mới.
2. Kiểm tra các tệp cần thiết.
3. Restore dependencies.
4. Build từ source.
5. Cấu hình SQL Server test hoặc demo riêng.
6. Seed dữ liệu demo.
7. Chạy kiểm thử.
8. Thực hiện smoke test.

Không chỉ kiểm tra bản project đang mở trong Visual Studio.

Bản bàn giao phải có khả năng tái thiết lập theo tài liệu hướng dẫn.

# 12. Definition of Done

Hệ thống chỉ được chốt Final Acceptance khi đáp ứng các điều kiện:

| ID | Acceptance Requirement |
|---|---|
| DONE01 | FR01 hoàn thành và được kiểm thử. |
| DONE02 | FR02 hoàn thành và được kiểm thử. |
| DONE03 | FR03 hoàn thành và được kiểm thử. |
| DONE04 | FR04 hoàn thành. |
| DONE05 | Tám góp ý của giảng viên được đối chiếu bằng bằng chứng phù hợp. |
| DONE06 | Giữ nguyên sáu module nghiệp vụ. |
| DONE07 | Giữ nguyên ba vai trò. |
| DONE08 | Mô hình Class-centric hoạt động đúng. |
| DONE09 | CSV Schema được bảo toàn. |
| DONE10 | Kiến trúc có trách nhiệm rõ ràng và không có coupling không cần thiết. |
| DONE11 | Create Schedule hoạt động độc lập. |
| DONE12 | Sidebar và Student Picker đạt yêu cầu. |
| DONE13 | Không có dữ liệu lỗi tham chiếu trong bộ dữ liệu được nghiệm thu. |
| DONE14 | Authentication và Authorization đạt kiểm thử. |
| DONE15 | Automated Tests bắt buộc đạt yêu cầu, không có lỗi chưa xử lý. |
| DONE16 | Manual UAT của ba vai trò được thực hiện đầy đủ. |
| DONE17 | Accessibility và Responsive Review được ghi nhận. |
| DONE18 | Có kết quả kiểm thử hiệu năng mới. |
| DONE19 | Debug và Release Build thành công. |
| DONE20 | Publish và Smoke Test thành công. |
| DONE21 | Demo Dataset và Identity Accounts liên kết hợp lệ. |
| DONE22 | Tài liệu và UML nhất quán với mã nguồn. |
| DONE23 | Bản ZIP bàn giao không chứa thông tin bí mật hoặc dữ liệu vận hành không cần thiết. |
| DONE24 | Hướng dẫn chạy trên môi trường mới được xác minh. |

Các tiêu chí không đạt phải được xử lý hoặc ghi nhận rõ giới hạn.

Chỉ sử dụng trạng thái ACCEPTED khi các tiêu chí nghiệm thu bắt buộc đã được đáp ứng.

# 13. Các chức năng ngoài phạm vi

Không bổ sung:

- Department Management.
- Standalone Faculty Management.
- Attendance Management.
- Standalone Room Management.
- Automatic Timetable Generation.
- Complex Course Registration.
- Cross-class Course Enrollment.
- Tuition and Payment Management.
- Scholarship Management.
- Notification Center.
- Announcements.
- GPA Calculation.
- Advanced Grade Approval.
- Graduation Management.
- Transcript PDF.
- Excel Import/Export.
- Advanced Reporting.
- Business Intelligence.
- Social Login.
- Email Verification.
- Email Password Recovery.
- Multi-Factor Authentication.
- Mobile Application.
- AI Integration.
- Learning Management System.
- Online Examination.
- Dedicated Audit Log Portal.
- Backup and Restore Portal.

Không bổ sung module chỉ để làm đẹp Sidebar hoặc tăng số lượng chức năng trong báo cáo.

# 14. Quy trình thực hiện dành cho Developer hoặc Coding Agent

## 14.1. Nguyên tắc bắt buộc

1. Chỉ sử dụng SIMS.0(2).zip làm baseline.
2. Kiểm tra mã nguồn thực tế trước khi thay đổi.
3. Không sử dụng hệ thống SIMS cũ.
4. Không viết lại toàn bộ hệ thống.
5. Không thay đổi Technology Stack.
6. Không thay đổi Domain Model đã chốt.
7. Không thay đổi CSV Schema ngoài trường hợp bắt buộc sửa lỗi và có kế hoạch chuyển đổi.
8. Không bỏ qua bước tạo checkpoint.
9. Không làm mất dữ liệu.
10. Không vô hiệu hóa bảo mật.
11. Không xóa hoặc skip test để đạt PASS.
12. Không refactor quá mức.
13. Không bổ sung module ngoài phạm vi.
14. Không ghi cứng dữ liệu giả vào giao diện.
15. Không hard-code mật khẩu.
16. Không thay đổi SQL Server database đang sử dụng khi thực hiện test.
17. Không triển khai các cơ chế migration tự động không được kiểm soát.
18. Phải giữ ứng dụng ở trạng thái có thể build tại các checkpoint tích hợp.
19. Phải báo cáo các lỗi và giới hạn thực tế.
20. Không tuyên bố nghiệm thu khi chưa có bằng chứng.

## 14.2. Thứ tự triển khai

```text
FR00 – Preparation
        |
FR01 – Complete SOLID & SRP
        |
FR02 – Final Workflow & UI/UX
        |
FR03 – Data Integrity & Verification
        |
FR04 – Final Acceptance & Delivery
        |
FINAL ACCEPTANCE
        |
CODE FREEZE
        |
ASSIGNMENT REPORT COMPLETION
```

Không yêu cầu Coding Agent thực hiện toàn bộ công việc trong một thay đổi lớn.

Mỗi giai đoạn phải có checkpoint và báo cáo xác minh riêng.

## 14.3. Báo cáo sau từng giai đoạn

Sử dụng cấu trúc:

```text
SIMS FINAL REFINEMENT REPORT

Phase:
Baseline:
Status:

1. Objectives
2. Existing Problems
3. Implementation Summary
4. Architecture Changes
5. Files Added
6. Files Modified
7. Files Removed
8. Data and Schema Changes
9. Security Impact
10. Build Results
11. Automated Test Results
12. Manual Verification Results
13. Acceptance Criteria
14. Known Issues
15. Rollback Instructions
16. Next Phase
```

Các trạng thái hợp lệ:

- NOT STARTED.
- IMPLEMENTED.
- VERIFIED.
- PARTIALLY VERIFIED.
- ACCEPTED.
- BLOCKED.

IMPLEMENTED không đồng nghĩa VERIFIED.

VERIFIED không đồng nghĩa toàn bộ hệ thống đã được ACCEPTED.

# 15. Quản lý rủi ro

| Risk | Biện pháp xử lý |
|---|---|
| Refactor làm mất dữ liệu | Tạo checkpoint và giữ schema ổn định. |
| Tách Repository gây mất Shared Lock | Sử dụng hạ tầng khóa dùng chung. |
| Dependency Injection không đúng lifetime | Rà soát đăng ký và kiểm thử khởi động. |
| Circular Dependency | Phân chia rõ hướng phụ thuộc. |
| Dữ liệu lịch sử bị mất | Giữ nguyên ID và kiểm tra quy tắc xóa. |
| Faculty Assignment bị race condition | Điều phối SQL lock và CSV write lock. |
| Dropdown bị sửa trái phép | Server-side validation. |
| Student Picker xử lý quá nhiều dữ liệu | Server-side search và pagination. |
| Tạo lịch bị trùng | Dùng chung ScheduleConflictValidator. |
| Hiệu năng giảm sau refactor | Đo lại với ba quy mô dữ liệu. |
| Demo CSV không khớp SQL Server | Sử dụng DemoDataSeeder cho từng môi trường. |
| Thiếu bằng chứng nghiệm thu | Thực hiện đầy đủ UAT và lưu kết quả. |
| ZIP chứa thông tin nhạy cảm | Rà soát và kiểm tra bản đóng gói. |
| Phạm vi phát triển tăng | Tuân thủ Scope Baseline và Out of Scope. |

# 16. Sản phẩm bàn giao cuối cùng

| ID | Deliverable |
|---|---|
| FIN-DEL01 | Final Refined Source Code. |
| FIN-DEL02 | Clean Source Code ZIP. |
| FIN-DEL03 | Final Refinement Specification. |
| FIN-DEL04 | Updated System Architecture. |
| FIN-DEL05 | Updated Use Case Diagram. |
| FIN-DEL06 | Updated Class Diagram. |
| FIN-DEL07 | Updated Package Diagram. |
| FIN-DEL08 | CSV Schema Documentation. |
| FIN-DEL09 | Data Integrity Verification Results. |
| FIN-DEL10 | Demo CSV Dataset. |
| FIN-DEL11 | Demo Installation Instructions. |
| FIN-DEL12 | Automated Test Source Code. |
| FIN-DEL13 | Final Automated Test Results. |
| FIN-DEL14 | Performance Verification Results. |
| FIN-DEL15 | Manual UAT Evidence. |
| FIN-DEL16 | Accessibility Verification. |
| FIN-DEL17 | Security Review Results. |
| FIN-DEL18 | Build and Publish Evidence. |
| FIN-DEL19 | Final Acceptance Report. |
| FIN-DEL20 | Updated README. |

Có thể gộp nhiều nội dung bằng chứng vào cùng một tài liệu verification để tránh tạo quá nhiều tài liệu trùng lặp.

# 17. Code Freeze

Sau khi Final Acceptance được xác nhận:

- Đóng băng phạm vi nghiệp vụ.
- Tạo checkpoint phiên bản cuối.
- Lưu bản mã nguồn đã nghiệm thu.
- Lưu báo cáo kiểm thử tương ứng.
- Không thay đổi giao diện hoặc kiến trúc nếu không phát hiện lỗi quan trọng.
- Không tiếp tục mở rộng chức năng.
- Sử dụng đúng phiên bản đã nghiệm thu để chụp ảnh và viết báo cáo Assignment.
- Đảm bảo báo cáo Part 1 và Part 2 sử dụng mô hình, thiết kế và kết quả thực tế nhất quán.

Nếu phát hiện lỗi sau Code Freeze, chỉ thực hiện bản sửa lỗi có kiểm soát và cập nhật bằng chứng kiểm thử liên quan.

# 18. Kết luận

Final Refinement Specification 3.0 tập trung hoàn thiện hệ thống SIMS.0(2) sau đợt refactor RF01–RF06.

Hệ thống không cần phát triển thêm module nghiệp vụ hoặc thay đổi lại mô hình dữ liệu.

Các nội dung cần hoàn thiện chủ yếu là phân tách trách nhiệm theo SOLID và SRP, giảm coupling giữa các thành phần, hoàn thiện luồng tạo lịch học, cải thiện giao diện sử dụng, kiểm tra tính toàn vẹn dữ liệu và hoàn thành nghiệm thu.

Đợt chỉnh sửa được giới hạn trong bốn giai đoạn FR01–FR04, với bước FR00 chuẩn bị trước khi triển khai.

Sau khi các tiêu chí nghiệm thu được đáp ứng bằng bằng chứng thực tế, hệ thống được đóng băng mã nguồn và sử dụng làm sản phẩm chính thức phục vụ Unit 20 – Applied Programming and Design Principles.

Mục tiêu cuối cùng không phải tạo ra hệ thống có nhiều chức năng hơn, mà là hoàn thiện một ứng dụng có phạm vi phù hợp, nghiệp vụ rõ ràng, kiến trúc có khả năng bảo trì, xử lý tập dữ liệu lớn hiệu quả và có đầy đủ bằng chứng kiểm thử.