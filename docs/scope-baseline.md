# PROJECT SCOPE SPECIFICATION

> Historical baseline. The current system has the same six modules and three roles. Class owns the roster for several course sections. Final Refinement adds direct schedule creation and technical data verification within the existing scope. [Final Refinement specification](final-refinement-specification.md) · [Updated design](design.md) · [Current evidence](verification.md)
## STUDENT INFORMATION MANAGEMENT SYSTEM – SIMS.0

| Thông tin | Nội dung |
|---|---|
| Tên dự án | Student Information Management System |
| Tên viết tắt | SIMS |
| Phiên bản tài liệu | 1.0 |
| Môn học | Unit 20 – Applied Programming and Design Principles |
| Loại ứng dụng | Web Application |
| Nền tảng phát triển | ASP.NET Core MVC |
| Ngôn ngữ lập trình | C# |
| Phương thức lưu trữ | CSV kết hợp SQL Server |
| Đối tượng sử dụng | Administrator, Faculty, Student |
| Trạng thái tài liệu | Scope Baseline |

# 1. Giới thiệu dự án (Project Introduction)

Student Information Management System (SIMS) là một ứng dụng web được xây dựng nhằm hỗ trợ quản lý thông tin sinh viên, môn học, chương trình đào tạo, lớp học, thời khóa biểu, tài khoản người dùng và hồ sơ kết quả học tập trong môi trường giáo dục.

Hệ thống hướng đến việc thay thế các phương thức quản lý thông tin thủ công, giảm thiểu sai sót trong quá trình xử lý dữ liệu, nâng cao hiệu quả quản lý và đảm bảo người dùng có thể truy cập thông tin phù hợp với quyền hạn được cấp.

Dự án được phát triển dựa trên yêu cầu của Unit 20 – Applied Programming and Design Principles, tập trung vào việc thiết kế và xây dựng một ứng dụng có khả năng xử lý tập dữ liệu lớn, áp dụng các nguyên tắc lập trình hướng đối tượng, SOLID, kỹ thuật Clean Code, Design Patterns và kiểm thử tự động.

SIMS không hướng đến việc trở thành một hệ thống quản trị toàn bộ hoạt động của trường đại học. Phạm vi dự án được giới hạn ở những nghiệp vụ quản lý thông tin sinh viên và học vụ cơ bản, đảm bảo tính khả thi, khả năng bảo trì và phù hợp với yêu cầu học thuật.

# 2. Mục tiêu dự án (Project Objectives)

## 2.1. Mục tiêu nghiệp vụ

Hệ thống được xây dựng nhằm đạt được các mục tiêu sau:

- Số hóa quá trình đăng ký, lưu trữ và quản lý thông tin sinh viên.
- Hỗ trợ quản lý danh sách môn học và chương trình đào tạo.
- Đảm bảo sinh viên được gán môn học phù hợp với chương trình đào tạo.
- Hỗ trợ Administrator tổ chức lớp học và phân công giảng viên.
- Hỗ trợ quản lý thời khóa biểu và phát hiện các xung đột lịch học.
- Cho phép giảng viên quản lý kết quả học tập của sinh viên thuộc lớp được phân công.
- Cho phép sinh viên tra cứu thông tin cá nhân và dữ liệu học tập.
- Hỗ trợ quản lý và cấp tài khoản người dùng, bao gồm cấp tài khoản hàng loạt.
- Giảm khối lượng công việc thủ công thông qua chức năng nhập và xuất dữ liệu CSV.
- Bảo vệ thông tin người dùng thông qua cơ chế xác thực và phân quyền.

## 2.2. Mục tiêu kỹ thuật

- Áp dụng Object-Oriented Programming trong quá trình thiết kế và phát triển.
- Áp dụng năm nguyên tắc SOLID.
- Sử dụng Clean Code để nâng cao khả năng đọc hiểu và bảo trì mã nguồn.
- Áp dụng các Design Patterns phù hợp với từng vấn đề thực tế.
- Xây dựng kiến trúc có sự phân tách trách nhiệm rõ ràng.
- Xử lý hiệu quả tập dữ liệu sinh viên có kích thước lớn.
- Kết hợp CSV và SQL Server theo mục đích lưu trữ phù hợp.
- Xây dựng hệ thống có khả năng kiểm thử tự động.
- Đảm bảo tính bảo mật, toàn vẹn dữ liệu, khả năng mở rộng và độ tin cậy.

## 2.3. Mục tiêu học thuật

Dự án hướng đến việc đáp ứng bốn Learning Outcomes của Unit 20:

| Learning Outcome | Mục tiêu |
|---|---|
| LO1 | Nghiên cứu tác động của SOLID đối với lập trình hướng đối tượng. |
| LO2 | Thiết kế ứng dụng xử lý tập dữ liệu lớn bằng SOLID và Clean Code. |
| LO3 | Xây dựng ứng dụng dựa trên thiết kế đã phát triển. |
| LO4 | Thực hiện kiểm thử tự động đối với ứng dụng xử lý dữ liệu. |

Dự án hướng đến đáp ứng các tiêu chí Pass, Merit và Distinction thông qua chất lượng thiết kế, triển khai, kiểm thử và phân tích hệ thống, thay vì mở rộng số lượng chức năng không cần thiết.

# 3. Đối tượng sử dụng hệ thống (System Actors)

Hệ thống bao gồm ba vai trò người dùng chính.

## 3.1. Administrator

Administrator là người chịu trách nhiệm quản lý và vận hành hệ thống.

Administrator có quyền quản lý thông tin sinh viên, chương trình đào tạo, môn học, lớp học, thời khóa biểu, tài khoản người dùng và dữ liệu học vụ.

Administrator cũng chịu trách nhiệm cấp tài khoản cho giảng viên và sinh viên, quản lý trạng thái tài khoản, đặt lại mật khẩu và thực hiện nhập hoặc xuất dữ liệu.

## 3.2. Faculty

Faculty là giảng viên được Administrator cấp tài khoản và phân công giảng dạy.

Faculty có quyền truy cập danh sách lớp được phân công, xem thông tin sinh viên thuộc những lớp đó, xem lịch giảng dạy và cập nhật kết quả học tập.

Faculty không được quản lý tài khoản người dùng, thay đổi thông tin hành chính của sinh viên hoặc truy cập dữ liệu học vụ nằm ngoài phạm vi được phân công.

## 3.3. Student

Student là sinh viên đã được đăng ký hồ sơ và cấp tài khoản trong hệ thống.

Student có quyền xem thông tin cá nhân, môn học được gán, thời khóa biểu và kết quả học tập của bản thân.

Student không được chỉnh sửa dữ liệu học vụ hoặc truy cập thông tin của sinh viên khác.

# 4. Phạm vi chức năng (Functional Scope)

Hệ thống được giới hạn trong sáu module chức năng chính:

1. Student Management.
2. Course Management.
3. Academic Scheduling.
4. Account Management.
5. Academic Records.
6. Data Processing.

Dashboard, điều hướng và các thành phần giao diện là những chức năng hỗ trợ chung cho các module trên, không được xem là module nghiệp vụ độc lập.

## 4.1. Student Management – Quản lý sinh viên

Module Student Management hỗ trợ Administrator quản lý hồ sơ sinh viên trong suốt quá trình sử dụng hệ thống.

### 4.1.1. Yêu cầu chức năng

| ID | Chức năng | Mô tả |
|---|---|---|
| ST01 | Register Student | Đăng ký hồ sơ sinh viên mới. |
| ST02 | View Students | Hiển thị danh sách sinh viên. |
| ST03 | View Student Details | Xem thông tin chi tiết của sinh viên. |
| ST04 | Edit Student | Chỉnh sửa thông tin hồ sơ sinh viên. |
| ST05 | Manage Student Status | Thay đổi trạng thái sinh viên. |
| ST06 | Search Students | Tìm kiếm sinh viên theo mã, tên hoặc email. |
| ST07 | Filter Students | Lọc sinh viên theo chương trình đào tạo và trạng thái. |
| ST08 | Student Pagination | Phân trang danh sách sinh viên. |
| ST09 | Assign Courses | Gán môn học phù hợp cho sinh viên. |
| ST10 | Remove Course Assignment | Hủy gán môn học khi đáp ứng điều kiện nghiệp vụ. |

### 4.1.2. Dữ liệu sinh viên

Hồ sơ sinh viên bao gồm các thông tin thiết yếu:

| Thuộc tính | Mô tả |
|---|---|
| Student ID | Mã định danh duy nhất của sinh viên. |
| Full Name | Họ và tên sinh viên. |
| Email | Địa chỉ email của sinh viên. |
| Birth Date | Ngày sinh. |
| Academic Program | Chương trình đào tạo. |
| Status | Trạng thái hồ sơ sinh viên. |
| Academic Records | Thông tin và kết quả học tập liên kết với sinh viên. |

Trạng thái sinh viên được giới hạn ở hai trạng thái cơ bản:

- Active: Sinh viên đang hoạt động.
- Inactive: Sinh viên không còn hoạt động trong phạm vi quản lý hiện tại.

### 4.1.3. Quy tắc nghiệp vụ

- Mã sinh viên phải duy nhất.
- Thông tin bắt buộc phải được nhập đầy đủ.
- Email và ngày sinh phải hợp lệ.
- Chương trình đào tạo phải tồn tại trong hệ thống.
- Sinh viên chỉ được gán môn học phù hợp với chương trình đào tạo.
- Không được gán trùng một môn học cho cùng một sinh viên.
- Không được hủy gán môn học nếu thao tác làm mất tính toàn vẹn của dữ liệu lớp học hoặc kết quả học tập.
- Không xóa vĩnh viễn hồ sơ sinh viên đã có dữ liệu học tập liên quan.
- Việc thay đổi trạng thái sinh viên không được làm mất lịch sử học tập.
- Danh sách sinh viên phải hỗ trợ tìm kiếm, lọc và phân trang để phục vụ tập dữ liệu lớn.

### 4.1.4. Phạm vi giới hạn

Module không quản lý thông tin phụ huynh, căn cước công dân, hồ sơ y tế, học phí, học bổng hoặc các thông tin cá nhân không cần thiết đối với mục tiêu dự án.

## 4.2. Course Management – Quản lý môn học

Module Course Management hỗ trợ Administrator quản lý chương trình đào tạo và các môn học được cung cấp trong hệ thống.

### 4.2.1. Yêu cầu chức năng

| ID | Chức năng | Mô tả |
|---|---|---|
| CO01 | Create Course | Thêm môn học mới. |
| CO02 | View Courses | Hiển thị danh sách môn học. |
| CO03 | View Course Details | Xem thông tin chi tiết môn học. |
| CO04 | Edit Course | Chỉnh sửa thông tin môn học. |
| CO05 | Manage Course Status | Đóng hoặc mở môn học. |
| CO06 | Search and Filter Courses | Tìm kiếm và lọc danh sách môn học. |
| CO07 | Manage Academic Programs | Thêm, xem, chỉnh sửa và quản lý trạng thái chương trình đào tạo. |
| CO08 | Validate Course Assignment | Kiểm tra điều kiện gán môn học dựa trên chương trình đào tạo. |

### 4.2.2. Dữ liệu chương trình đào tạo

| Thuộc tính | Mô tả |
|---|---|
| Program Code | Mã chương trình đào tạo duy nhất. |
| Program Name | Tên chương trình đào tạo. |
| Status | Trạng thái hoạt động. |

### 4.2.3. Dữ liệu môn học

| Thuộc tính | Mô tả |
|---|---|
| Course Code | Mã môn học duy nhất. |
| Course Name | Tên môn học. |
| Program Code | Chương trình đào tạo liên quan. |
| Status | Trạng thái mở hoặc đóng của môn học. |

### 4.2.4. Quy tắc nghiệp vụ

- Mã môn học và mã chương trình đào tạo phải duy nhất.
- Mỗi môn học phải liên kết với một chương trình đào tạo hợp lệ theo mô hình dữ liệu hiện tại.
- Sinh viên không được gán môn học nằm ngoài chương trình đào tạo của mình.
- Môn học đã đóng không được sử dụng cho các lượt gán môn mới.
- Việc đóng môn học không được làm mất dữ liệu học tập đã tồn tại.
- Không xóa môn học hoặc chương trình đào tạo đang có dữ liệu liên quan.
- Việc thay đổi chương trình đào tạo của môn học hoặc sinh viên phải được kiểm tra để không tạo ra các lượt gán môn không hợp lệ.

### 4.2.5. Phạm vi giới hạn

Module không bao gồm quản lý khoa chuyên môn, giáo trình, tài liệu giảng dạy, môn học tiên quyết hoặc hệ thống tín chỉ phức tạp.

## 4.3. Academic Scheduling – Quản lý lớp học và thời khóa biểu

Module Academic Scheduling hỗ trợ Administrator tổ chức các lớp học phần, phân công giảng viên, phân lớp sinh viên và xây dựng thời khóa biểu.

Module này là phần mở rộng có giới hạn của yêu cầu Assignment, được giữ lại vì hệ thống SIMS.0 đã có nền tảng triển khai.

### 4.3.1. Yêu cầu chức năng

| ID | Chức năng | Mô tả |
|---|---|---|
| SC01 | Manage Academic Terms | Tạo, xem và chỉnh sửa thông tin kỳ học cơ bản. |
| SC02 | Manage Class Sections | Tạo, xem và chỉnh sửa lớp học phần. |
| SC03 | Assign Faculty | Phân công giảng viên phụ trách lớp học. |
| SC04 | Manage Class Enrollment | Thêm hoặc loại sinh viên khỏi lớp học. |
| SC05 | Manage Timetable | Tạo, chỉnh sửa và loại bỏ lịch học khi phù hợp. |
| SC06 | Detect Schedule Conflicts | Phát hiện xung đột thời khóa biểu. |
| SC07 | View Timetable | Hiển thị thời khóa biểu theo quyền hạn người dùng. |

### 4.3.2. Dữ liệu kỳ học

| Thuộc tính | Mô tả |
|---|---|
| Term Code | Mã kỳ học. |
| Term Name | Tên kỳ học. |
| Start Date | Ngày bắt đầu. |
| End Date | Ngày kết thúc. |

### 4.3.3. Dữ liệu lớp học phần

| Thuộc tính | Mô tả |
|---|---|
| Section ID | Mã lớp học phần. |
| Course Code | Môn học được tổ chức. |
| Term Code | Kỳ học liên quan. |
| Faculty Account ID | Tài khoản giảng viên được phân công. |
| Enrolled Students | Danh sách sinh viên thuộc lớp. |

### 4.3.4. Dữ liệu thời khóa biểu

| Thuộc tính | Mô tả |
|---|---|
| Meeting ID | Mã lịch học. |
| Section ID | Lớp học phần liên quan. |
| Day of Week | Ngày học trong tuần. |
| Start Time | Thời gian bắt đầu. |
| End Time | Thời gian kết thúc. |
| Room | Phòng học. |

### 4.3.5. Quy tắc nghiệp vụ

- Ngày bắt đầu kỳ học phải trước hoặc bằng ngày kết thúc.
- Lớp học phần phải thuộc môn học và kỳ học hợp lệ.
- Giảng viên được phân công phải có vai trò Faculty và đáp ứng điều kiện hoạt động của tài khoản.
- Sinh viên phải được gán môn học phù hợp trước khi được thêm vào lớp.
- Không được thêm trùng sinh viên vào cùng một lớp học phần.
- Thời gian bắt đầu buổi học phải trước thời gian kết thúc.
- Không cho phép trùng thời gian sử dụng cùng một phòng học.
- Không cho phép giảng viên có hai lịch giảng dạy trùng nhau.
- Không cho phép sinh viên có hai lịch học trùng nhau.
- Không cho phép các lịch học của cùng một lớp bị chồng lấn.
- Hai buổi học liên tiếp, trong đó thời gian kết thúc của buổi trước bằng thời gian bắt đầu của buổi sau, được xem là hợp lệ.
- Việc thay đổi giảng viên, danh sách sinh viên hoặc lịch học phải kiểm tra lại các xung đột liên quan.
- Administrator được xem toàn bộ thời khóa biểu.
- Faculty chỉ được xem lịch giảng dạy của bản thân.
- Student chỉ được xem lịch học của bản thân.

### 4.3.6. Phạm vi giới hạn

Module không bao gồm thuật toán tự động tạo toàn bộ thời khóa biểu, quản lý phòng học độc lập, lịch nghỉ lễ, lịch học bù, điểm danh hoặc quản lý cơ sở vật chất.

## 4.4. Account Management – Quản lý tài khoản và phân quyền

Module Account Management chịu trách nhiệm xác thực người dùng, cấp tài khoản và kiểm soát quyền truy cập vào hệ thống.

### 4.4.1. Yêu cầu chức năng

| ID | Chức năng | Mô tả |
|---|---|---|
| AC01 | Login | Đăng nhập bằng thông tin tài khoản hợp lệ. |
| AC02 | Logout | Đăng xuất và kết thúc phiên đăng nhập hiện tại. |
| AC03 | Role-Based Authorization | Kiểm soát quyền truy cập theo vai trò. |
| AC04 | Create User Account | Administrator tạo tài khoản Student hoặc Faculty. |
| AC05 | Bulk Account Creation | Tạo tài khoản hàng loạt từ CSV. |
| AC06 | Link Student Account | Liên kết tài khoản Student với hồ sơ sinh viên. |
| AC07 | Change Password | Người dùng thay đổi mật khẩu cá nhân. |
| AC08 | Reset Password | Administrator đặt lại mật khẩu người dùng. |
| AC09 | First Login Password Change | Yêu cầu đổi mật khẩu tạm thời trước khi sử dụng hệ thống. |
| AC10 | Manage Account Status | Kích hoạt hoặc vô hiệu hóa tài khoản. |

Trang User Accounts phải hỗ trợ hiển thị, tìm kiếm, lọc danh sách tài khoản và quản lý các thao tác nêu trên.

### 4.4.2. Dữ liệu tài khoản

| Thuộc tính | Mô tả |
|---|---|
| User ID | Mã định danh tài khoản. |
| Full Name | Tên người dùng. |
| Email / Username | Thông tin dùng để đăng nhập. |
| Password Hash | Mật khẩu đã được xử lý bởi ASP.NET Core Identity. |
| Role | Administrator, Faculty hoặc Student. |
| Student ID | Mã sinh viên liên kết đối với tài khoản Student. |
| Is Active | Trạng thái hoạt động của tài khoản. |
| Must Change Password | Trạng thái yêu cầu thay đổi mật khẩu tạm thời. |

Thông tin cơ bản của giảng viên được quản lý trực tiếp thông qua tài khoản Faculty. Không xây dựng một module hồ sơ giảng viên độc lập.

### 4.4.3. Quy trình cấp tài khoản riêng lẻ

1. Administrator truy cập User Accounts.
2. Administrator nhập thông tin người dùng.
3. Administrator lựa chọn vai trò Student hoặc Faculty.
4. Nếu là Student, Administrator lựa chọn hồ sơ sinh viên chưa được liên kết tài khoản.
5. Hệ thống kiểm tra tính hợp lệ và phát hiện dữ liệu trùng lặp.
6. Hệ thống tạo tài khoản và mật khẩu tạm thời.
7. Thông tin đăng nhập được bàn giao cho người dùng bằng phương thức phù hợp.
8. Người dùng đăng nhập và thay đổi mật khẩu tạm thời trước khi truy cập các chức năng nghiệp vụ.

### 4.4.4. Quy trình cấp tài khoản hàng loạt

1. Administrator chuẩn bị danh sách người dùng theo mẫu CSV.
2. Administrator tải tệp CSV lên hệ thống.
3. Hệ thống đọc và kiểm tra từng bản ghi.
4. Hệ thống phát hiện email, username hoặc liên kết sinh viên bị trùng.
5. Hệ thống xác định các bản ghi hợp lệ và không hợp lệ.
6. Administrator xác nhận thực hiện cấp tài khoản.
7. Hệ thống tạo tài khoản cho các bản ghi hợp lệ.
8. Hệ thống tạo mật khẩu tạm thời riêng cho từng tài khoản.
9. Hệ thống hiển thị kết quả xử lý, bao gồm số tài khoản tạo thành công và số tài khoản thất bại.
10. Administrator bàn giao thông tin đăng nhập qua phương thức an toàn.

Mật khẩu tạm thời không được lưu dưới dạng văn bản thuần trong cơ sở dữ liệu hoặc nhật ký xử lý. Nếu cần hiển thị để bàn giao, thông tin này chỉ được cung cấp trong phạm vi thao tác cấp tài khoản được bảo vệ.

### 4.4.5. Quy tắc nghiệp vụ

- Không cho phép người dùng tự đăng ký tài khoản.
- Tài khoản Student phải được liên kết với một hồ sơ sinh viên hợp lệ.
- Một hồ sơ sinh viên chỉ được liên kết với một tài khoản Student.
- Tài khoản Faculty được sử dụng để xác định giảng viên phụ trách lớp.
- Người dùng không được tự thay đổi vai trò của mình.
- Administrator thông thường chỉ cấp tài khoản Student và Faculty thông qua chức năng quản lý tài khoản.
- Mật khẩu phải đáp ứng chính sách bảo mật của hệ thống.
- Mật khẩu phải được xử lý và lưu trữ bằng ASP.NET Core Identity.
- Tài khoản bị vô hiệu hóa không được phép đăng nhập hoặc tiếp tục truy cập chức năng nghiệp vụ bằng phiên cũ.
- Việc vô hiệu hóa tài khoản hoặc đặt lại mật khẩu phải có cơ chế thu hồi hoặc xác minh lại phiên đăng nhập liên quan.
- Người dùng chỉ được truy cập các chức năng thuộc quyền hạn của mình.
- Các hành động không được cấp quyền phải bị từ chối tại backend.

### 4.4.6. Phạm vi giới hạn

Module không bao gồm đăng nhập bằng Google hoặc Microsoft, xác thực hai yếu tố, xác minh email, khôi phục mật khẩu qua email hoặc hệ thống Single Sign-On.

## 4.5. Academic Records – Quản lý hồ sơ kết quả học tập

Module Academic Records hỗ trợ lưu trữ và tra cứu kết quả học tập cơ bản của sinh viên.

Module được giới hạn ở nghiệp vụ cập nhật và xem kết quả môn học, không phát triển thành một hệ thống quản lý đánh giá học thuật phức tạp.

### 4.5.1. Yêu cầu chức năng

| ID | Chức năng | Mô tả |
|---|---|---|
| AR01 | View Academic Records | Xem hồ sơ kết quả học tập của sinh viên. |
| AR02 | Update Academic Results | Faculty nhập hoặc cập nhật kết quả học tập thuộc lớp được phân công. |
| AR03 | Administrator Academic Review | Administrator xem kết quả học tập của sinh viên. |
| AR04 | View Personal Results | Student xem kết quả học tập cá nhân. |

### 4.5.2. Dữ liệu kết quả học tập

| Thuộc tính | Mô tả |
|---|---|
| Record ID | Mã định danh kết quả học tập. |
| Student ID | Sinh viên liên quan. |
| Section ID | Lớp học phần hoặc lượt học liên quan. |
| Result | Kết quả học tập. |
| Remarks | Nhận xét của giảng viên. |
| Updated By | Tài khoản giảng viên cập nhật kết quả. |
| Updated At | Thời điểm cập nhật gần nhất. |

Kết quả học tập sử dụng một thang đánh giá đơn giản được thống nhất trong quá trình thiết kế chi tiết. Không mặc định sử dụng GPA hoặc áp dụng một quy chế đánh giá học thuật chưa được xác nhận.

### 4.5.3. Quy tắc nghiệp vụ

- Kết quả học tập phải liên kết với sinh viên và lớp học phần hợp lệ.
- Một sinh viên chỉ có một kết quả hiện hành trong mỗi lượt học phần.
- Giảng viên chỉ được nhập hoặc cập nhật kết quả của sinh viên thuộc lớp mình phụ trách.
- Sinh viên không được tự chỉnh sửa kết quả học tập.
- Sinh viên không được truy cập kết quả của sinh viên khác.
- Administrator có quyền xem toàn bộ kết quả học tập nhưng không trực tiếp thay thế vai trò nhập kết quả của giảng viên.
- Không được xóa hoặc thay đổi dữ liệu liên quan theo cách làm mất kết quả học tập đã lưu.
- Kết quả hợp lệ được hiển thị cho sinh viên sau khi giảng viên lưu thành công.

### 4.5.4. Phạm vi giới hạn

Module không bao gồm:

- Tính GPA.
- Quản lý điểm thành phần phức tạp.
- Phê duyệt điểm nhiều cấp.
- Quản lý phúc khảo.
- Xét tốt nghiệp.
- Xếp hạng sinh viên.
- Xuất bảng điểm chính thức dưới dạng PDF.

## 4.6. Data Processing – Xử lý tập dữ liệu lớn

Data Processing là module trọng tâm về mặt kỹ thuật của dự án, nhằm đáp ứng yêu cầu Large Dataset Processing của Assignment.

### 4.6.1. Yêu cầu chức năng

| ID | Chức năng | Mô tả |
|---|---|---|
| DP01 | CSV Data Processing | Đọc, phân tích và ghi dữ liệu CSV. |
| DP02 | Bulk Student Import | Nhập danh sách sinh viên hàng loạt. |
| DP03 | Student Export | Xuất danh sách sinh viên thành CSV. |
| DP04 | Course Export | Xuất danh sách môn học thành CSV. |
| DP05 | Data Validation | Kiểm tra tính hợp lệ của dữ liệu. |
| DP06 | Duplicate Detection | Phát hiện bản ghi trùng lặp. |
| DP07 | Import Result Reporting | Hiển thị kết quả và thông tin bản ghi nhập thất bại. |
| DP08 | Large Dataset Searching and Pagination | Tìm kiếm, lọc và phân trang tập dữ liệu lớn. |

### 4.6.2. Quy trình nhập sinh viên hàng loạt

1. Administrator truy cập trang Import / Export.
2. Administrator tải xuống tệp CSV mẫu.
3. Administrator chuẩn bị dữ liệu sinh viên theo cấu trúc quy định.
4. Administrator tải tệp lên hệ thống.
5. Hệ thống kiểm tra định dạng và các cột dữ liệu.
6. Hệ thống kiểm tra từng bản ghi.
7. Hệ thống phát hiện dữ liệu không hợp lệ hoặc bị trùng.
8. Administrator xem kết quả kiểm tra và xác nhận nhập dữ liệu.
9. Hệ thống lưu những bản ghi hợp lệ.
10. Hệ thống hiển thị số lượng bản ghi thành công và thất bại.

Việc nhập hồ sơ sinh viên và cấp tài khoản hàng loạt là hai thao tác riêng biệt nhằm đơn giản hóa quy trình xử lý và kiểm soát tính toàn vẹn giữa CSV và SQL Server.

### 4.6.3. Quy tắc xử lý dữ liệu

- Tệp nhập phải đúng định dạng CSV được hỗ trợ.
- Hệ thống phải hỗ trợ dữ liệu Unicode.
- Kiểm tra cấu trúc tệp trước khi ghi dữ liệu.
- Kiểm tra các trường bắt buộc.
- Phát hiện bản ghi trùng trong tệp nhập và trong dữ liệu hiện tại.
- Dữ liệu không hợp lệ không được ghi vào hệ thống.
- Khi một bản ghi thất bại, hệ thống phải cung cấp lý do phù hợp.
- Việc nhập lại cùng một danh sách không được tạo ra dữ liệu trùng lặp.
- Việc ghi dữ liệu phải hạn chế nguy cơ mất dữ liệu hoặc ghi đè do truy cập đồng thời.
- Dữ liệu xuất CSV phải được xử lý an toàn để giảm nguy cơ CSV Formula Injection.
- Tệp dữ liệu nội bộ không được truy cập trực tiếp thông qua địa chỉ công khai của website.

### 4.6.4. Phạm vi giới hạn

Module chỉ hỗ trợ CSV, không bao gồm nhập và xuất Excel, PDF, công cụ xây dựng báo cáo tùy chỉnh hoặc Business Intelligence Dashboard.

# 5. Phạm vi giao diện (User Interface Scope)

Hệ thống sử dụng giao diện web thống nhất, được phân chia theo quyền hạn của từng vai trò.

## 5.1. Các trang dùng chung

| Trang | Chức năng |
|---|---|
| Login | Đăng nhập hệ thống. |
| Account Settings | Xem thông tin tài khoản và đổi mật khẩu. |
| Change Temporary Password | Đổi mật khẩu tạm thời trước khi truy cập hệ thống. |
| Access Denied | Thông báo khi người dùng không có quyền truy cập. |
| Error Page | Hiển thị thông báo lỗi phù hợp. |

## 5.2. Administrator Portal

Administrator Portal bao gồm tám mục điều hướng nghiệp vụ chính.

| STT | Trang | Chức năng |
|---|---|---|
| 1 | Dashboard | Hiển thị thống kê tổng quan. |
| 2 | Students | Quản lý hồ sơ sinh viên, gán môn và xem hồ sơ học tập. |
| 3 | Courses | Quản lý môn học. |
| 4 | Academic Programs | Quản lý chương trình đào tạo. |
| 5 | User Accounts | Quản lý tài khoản Student và Faculty. |
| 6 | Classes & Terms | Quản lý kỳ học, lớp học, giảng viên và sinh viên thuộc lớp. |
| 7 | Timetable | Quản lý và xem thời khóa biểu toàn hệ thống. |
| 8 | Import / Export | Nhập và xuất dữ liệu CSV. |

Các trang con như Create, Edit và Details được tích hợp trong từng module tương ứng, không tạo thêm mục điều hướng độc lập.

Administrator Dashboard chỉ cần hiển thị các thông tin tổng quan như tổng số sinh viên, môn học, giảng viên, lớp học và tài khoản.

## 5.3. Faculty Portal

Faculty Portal bao gồm ba mục điều hướng nghiệp vụ chính.

| STT | Trang | Chức năng |
|---|---|---|
| 1 | Dashboard | Hiển thị tổng quan công việc giảng dạy. |
| 2 | My Classes | Xem lớp phụ trách, danh sách sinh viên và cập nhật kết quả học tập. |
| 3 | My Timetable | Xem lịch giảng dạy cá nhân. |

Các chức năng My Students và Grade Management được tích hợp trong trang Class Details.

Faculty Dashboard chỉ cần hiển thị số lớp được phân công, số sinh viên thuộc các lớp và lịch giảng dạy sắp tới.

## 5.4. Student Portal

Student Portal bao gồm năm mục điều hướng nghiệp vụ chính.

| STT | Trang | Chức năng |
|---|---|---|
| 1 | Dashboard | Hiển thị tổng quan thông tin học tập. |
| 2 | My Courses | Xem danh sách môn học được gán. |
| 3 | My Timetable | Xem thời khóa biểu cá nhân. |
| 4 | Academic Records | Xem kết quả học tập cá nhân. |
| 5 | My Profile | Xem thông tin hồ sơ cá nhân. |

Student Dashboard chỉ cần hiển thị thông tin chương trình đào tạo, số môn học được gán, số lớp đang tham gia và lịch học sắp tới.

## 5.5. Yêu cầu giao diện chung

- Thiết kế giao diện thống nhất giữa các trang.
- Sử dụng Sidebar để điều hướng chức năng.
- Hiển thị các chức năng phù hợp với vai trò hiện tại.
- Hỗ trợ giao diện trên máy tính và thiết bị có kích thước màn hình nhỏ.
- Cung cấp thông báo thành công hoặc thất bại sau các thao tác.
- Hiển thị thông báo xác nhận trước các thao tác quan trọng.
- Cung cấp biểu mẫu rõ ràng và thông báo lỗi tại các trường nhập liệu.
- Hỗ trợ phân trang đối với danh sách dữ liệu lớn.
- Cung cấp trạng thái danh sách trống khi chưa có dữ liệu.
- Hỗ trợ điều hướng bằng bàn phím và các yêu cầu accessibility cơ bản.
- Sử dụng tiếng Anh làm ngôn ngữ giao diện theo định hướng của dự án.

Không bắt buộc xây dựng Dark Mode, animation phức tạp, Notification Center hoặc dashboard phân tích nâng cao.

# 6. Ma trận phân quyền (Role-Based Access Control Matrix)

| Chức năng | Administrator | Faculty | Student |
|---|---|---|---|
| Đăng nhập | Có | Có | Có |
| Đăng xuất | Có | Có | Có |
| Đổi mật khẩu cá nhân | Có | Có | Có |
| Quản lý sinh viên | Có | Không | Không |
| Xem hồ sơ sinh viên | Toàn bộ | Lớp phụ trách | Cá nhân |
| Quản lý chương trình đào tạo | Có | Không | Không |
| Quản lý môn học | Có | Không | Không |
| Xem môn học | Toàn bộ | Được phân công | Được gán |
| Gán môn học | Có | Không | Không |
| Quản lý kỳ học | Có | Không | Không |
| Quản lý lớp học | Có | Không | Không |
| Phân công giảng viên | Có | Không | Không |
| Phân lớp sinh viên | Có | Không | Không |
| Xem lớp học | Toàn bộ | Lớp phụ trách | Lớp cá nhân |
| Quản lý thời khóa biểu | Có | Không | Không |
| Xem thời khóa biểu | Toàn bộ | Cá nhân | Cá nhân |
| Nhập và cập nhật kết quả học tập | Không | Lớp phụ trách | Không |
| Xem kết quả học tập | Toàn bộ | Lớp phụ trách | Cá nhân |
| Quản lý tài khoản | Có | Không | Không |
| Cấp tài khoản hàng loạt | Có | Không | Không |
| Đặt lại mật khẩu người dùng khác | Có | Không | Không |
| Nhập dữ liệu CSV | Có | Không | Không |
| Xuất dữ liệu CSV | Có | Không | Không |

Mọi quyền hạn phải được kiểm tra tại backend. Việc ẩn nút hoặc mục điều hướng trên giao diện không được xem là biện pháp bảo mật đầy đủ.

# 7. Yêu cầu phi chức năng (Non-Functional Requirements)

## 7.1. Scalability – Khả năng mở rộng

| ID | Yêu cầu |
|---|---|
| NFR01 | Hệ thống hỗ trợ sự gia tăng số lượng sinh viên và môn học. |
| NFR02 | Các danh sách dữ liệu lớn phải hỗ trợ tìm kiếm và phân trang. |
| NFR03 | Hệ thống sử dụng cấu trúc dữ liệu và thuật toán phù hợp để giảm chi phí xử lý. |
| NFR04 | Các thành phần nghiệp vụ và lưu trữ được phân tách để thuận tiện mở rộng. |

## 7.2. Performance – Hiệu năng

| ID | Yêu cầu |
|---|---|
| NFR05 | Các thao tác thông thường phải có thời gian phản hồi phù hợp. |
| NFR06 | Không hiển thị toàn bộ tập dữ liệu lớn trên một trang. |
| NFR07 | Quá trình nhập và xuất dữ liệu phải được kiểm thử trên các tập dữ liệu có kích thước khác nhau. |
| NFR08 | Hệ thống phải hạn chế các thao tác đọc, ghi và xử lý dữ liệu lặp lại không cần thiết. |

## 7.3. Security – Bảo mật

| ID | Yêu cầu |
|---|---|
| NFR09 | Sử dụng ASP.NET Core Identity cho xác thực và quản lý mật khẩu. |
| NFR10 | Áp dụng Role-Based Access Control. |
| NFR11 | Kiểm tra quyền truy cập đến từng đối tượng dữ liệu. |
| NFR12 | Kiểm tra và xác thực dữ liệu đầu vào. |
| NFR13 | Bảo vệ các biểu mẫu thay đổi dữ liệu khỏi CSRF. |
| NFR14 | Sử dụng HTTPS và cấu hình cookie phù hợp khi triển khai. |
| NFR15 | Hỗ trợ khóa đăng nhập khi có nhiều lần xác thực thất bại. |
| NFR16 | Không lưu mật khẩu dạng văn bản thuần. |
| NFR17 | Không công khai dữ liệu CSV, thông tin kết nối hoặc thông tin bí mật. |
| NFR18 | Kiểm soát phiên đăng nhập khi tài khoản bị vô hiệu hóa hoặc thay đổi thông tin xác thực. |

## 7.4. Usability – Khả năng sử dụng

| ID | Yêu cầu |
|---|---|
| NFR19 | Giao diện dễ hiểu và thống nhất. |
| NFR20 | Người dùng có thể tìm kiếm và truy cập chức năng thuận tiện. |
| NFR21 | Biểu mẫu phải cung cấp hướng dẫn và thông báo lỗi phù hợp. |
| NFR22 | Hệ thống cung cấp phản hồi sau khi thực hiện thao tác. |

## 7.5. Accessibility – Khả năng tiếp cận

| ID | Yêu cầu |
|---|---|
| NFR23 | Các trường nhập liệu phải có nhãn rõ ràng. |
| NFR24 | Các chức năng chính có thể được sử dụng bằng bàn phím. |
| NFR25 | Màu sắc và văn bản có độ tương phản phù hợp. |
| NFR26 | Không sử dụng màu sắc làm phương tiện duy nhất để truyền đạt trạng thái. |
| NFR27 | Giao diện sử dụng cấu trúc HTML có ngữ nghĩa phù hợp. |

## 7.6. Reliability – Độ tin cậy

| ID | Yêu cầu |
|---|---|
| NFR28 | Hệ thống kiểm tra tính hợp lệ của dữ liệu trước khi lưu. |
| NFR29 | Hệ thống phải hạn chế nguy cơ mất dữ liệu khi xảy ra lỗi ghi tệp. |
| NFR30 | Các quan hệ giữa dữ liệu CSV và SQL Server phải được kiểm tra. |
| NFR31 | Hệ thống xử lý lỗi mà không công khai thông tin nội bộ nhạy cảm. |
| NFR32 | Các chức năng quan trọng phải được kiểm thử tự động. |
| NFR33 | Việc cập nhật hệ thống không được gây mất dữ liệu ngoài dự kiến. |

## 7.7. Maintainability – Khả năng bảo trì

Đây là yêu cầu kỹ thuật bổ sung nhằm phục vụ trọng tâm học thuật của Unit 20.

| ID | Yêu cầu |
|---|---|
| NFR34 | Áp dụng các nguyên tắc SOLID. |
| NFR35 | Sử dụng tên lớp, phương thức và biến có ý nghĩa. |
| NFR36 | Hạn chế trùng lặp mã nguồn. |
| NFR37 | Phân tách giao diện, nghiệp vụ và lưu trữ dữ liệu. |
| NFR38 | Sử dụng Dependency Injection cho các thành phần phù hợp. |
| NFR39 | Áp dụng Design Patterns dựa trên nhu cầu thực tế. |
| NFR40 | Duy trì tài liệu thiết kế và kiểm thử nhất quán với mã nguồn. |

# 8. Công nghệ sử dụng (Technology Stack)

| Thành phần | Công nghệ |
|---|---|
| Programming Language | C# |
| Runtime | .NET 10 |
| Web Framework | ASP.NET Core MVC |
| View Engine | Razor Views |
| Frontend | HTML, CSS, JavaScript |
| Academic Data Storage | CSV |
| Account Database | Microsoft SQL Server |
| Authentication | ASP.NET Core Identity |
| Authorization | Role-Based Authorization |
| Object-Relational Mapping | Entity Framework Core |
| Dependency Management | Dependency Injection |
| Development Environment | Visual Studio |
| Automated Testing | xUnit |
| Source Control | Git |

Công nghệ hiện tại của SIMS.0 được giữ lại. Không thực hiện xây dựng lại toàn bộ hệ thống hoặc chuyển đổi sang một framework khác nếu không có yêu cầu kỹ thuật bắt buộc.

# 9. Kiến trúc hệ thống (System Architecture)

Hệ thống sử dụng kiến trúc ASP.NET Core MVC kết hợp với sự phân tách trách nhiệm theo các nhóm thành phần.

## 9.1. Presentation Layer

Chịu trách nhiệm tiếp nhận yêu cầu từ người dùng và hiển thị giao diện.

Các thành phần bao gồm:

- Controllers.
- Razor Views.
- ViewModels.
- HTML, CSS và JavaScript.

## 9.2. Application Layer

Chịu trách nhiệm điều phối các quy trình nghiệp vụ.

Các thành phần có thể bao gồm:

- Student Services.
- Course Services.
- Scheduling Services.
- Account Services.
- Academic Record Services.
- Data Import and Export Services.

## 9.3. Domain Layer

Chứa các đối tượng nghiệp vụ, quy tắc và abstraction cần thiết cho hệ thống.

Các thành phần bao gồm:

- Student.
- Course.
- Academic Program.
- Academic Term.
- Class Section.
- Enrollment.
- Class Meeting.
- Academic Record.
- Repository Interfaces.

## 9.4. Infrastructure Layer

Chịu trách nhiệm triển khai các phương thức truy cập và lưu trữ dữ liệu.

Các thành phần bao gồm:

- CSV Repositories.
- CSV Reader and Writer.
- ASP.NET Core Identity.
- Entity Framework Core.
- SQL Server Database Context.

Các lớp trên là sự phân chia trách nhiệm về mặt logic. Không bắt buộc phải chuyển đổi thành nhiều Visual Studio Project nếu cấu trúc mã nguồn hiện tại đã đáp ứng được yêu cầu.

# 10. Phạm vi lưu trữ dữ liệu (Data Storage Scope)

## 10.1. CSV Academic Data

CSV được sử dụng làm phương thức lưu trữ chính đối với dữ liệu nghiệp vụ học vụ.

| Tệp dữ liệu dự kiến | Nội dung |
|---|---|
| programs.csv | Chương trình đào tạo. |
| students.csv | Hồ sơ sinh viên. |
| courses.csv | Danh sách môn học. |
| enrollments.csv | Quan hệ gán môn học cho sinh viên. |
| terms.csv | Kỳ học. |
| sections.csv | Lớp học phần. |
| meetings.csv | Thời khóa biểu. |
| section-enrollments.csv | Danh sách sinh viên thuộc lớp học. |
| academic-records.csv | Kết quả học tập có cấu trúc. |

Tám tệp dữ liệu hiện có được tiếp tục sử dụng. Tệp academic-records.csv là phần bổ sung dự kiến để hỗ trợ lưu trữ kết quả học tập theo từng lớp học phần.

Tên tệp và cấu trúc cột chi tiết sẽ được chuẩn hóa trong giai đoạn thiết kế dữ liệu.

## 10.2. SQL Server Identity Database

SQL Server được sử dụng để quản lý dữ liệu xác thực và phân quyền.

Dữ liệu bao gồm:

- Tài khoản người dùng.
- Vai trò người dùng.
- Quan hệ giữa người dùng và vai trò.
- Password Hash.
- Trạng thái tài khoản.
- Thông tin xác thực và bảo mật.
- Liên kết tài khoản với hồ sơ sinh viên.
- Trạng thái yêu cầu đổi mật khẩu tạm thời.

Không lưu mật khẩu người dùng trong các tệp CSV nghiệp vụ.

## 10.3. Data Integrity

Do hệ thống sử dụng hai phương thức lưu trữ, cần đảm bảo:

- Tài khoản Student được liên kết với hồ sơ sinh viên tồn tại.
- Tài khoản Faculty được sử dụng trong phân công giảng dạy phải tồn tại.
- Các thao tác cập nhật không tạo ra dữ liệu tham chiếu không hợp lệ.
- Các bản ghi có liên quan được bảo toàn khi thay đổi trạng thái dữ liệu.
- Các thao tác thất bại phải được xử lý và thông báo rõ ràng.
- Quá trình xử lý lại không tạo bản ghi trùng lặp.

Không giả định rằng CSV và SQL Server có thể sử dụng chung một database transaction. Các thao tác liên quan đến hai phương thức lưu trữ phải có cơ chế kiểm tra, xử lý thất bại và đối soát phù hợp.

# 11. Áp dụng nguyên tắc thiết kế (Software Design Principles)

## 11.1. Object-Oriented Programming

Hệ thống áp dụng các đặc điểm chính của lập trình hướng đối tượng:

- Encapsulation.
- Abstraction.
- Inheritance.
- Polymorphism.

Các mối quan hệ Association, Aggregation và Composition được phân tích và sử dụng phù hợp với mô hình nghiệp vụ.

Không tạo quan hệ kế thừa hoặc composition một cách gượng ép nếu không phù hợp với vòng đời và trách nhiệm của đối tượng.

## 11.2. SOLID Principles

| Nguyên tắc | Định hướng áp dụng |
|---|---|
| Single Responsibility Principle | Mỗi lớp chịu trách nhiệm cho một nhóm công việc rõ ràng. |
| Open/Closed Principle | Thiết kế cho phép mở rộng hành vi mà hạn chế sửa đổi thành phần ổn định. |
| Liskov Substitution Principle | Các implementation phải tuân thủ hợp đồng của abstraction. |
| Interface Segregation Principle | Interface được giới hạn theo nhu cầu sử dụng của client. |
| Dependency Inversion Principle | Thành phần nghiệp vụ phụ thuộc vào abstraction thay vì phụ thuộc trực tiếp vào chi tiết lưu trữ. |

## 11.3. Clean Code

Hệ thống áp dụng các kỹ thuật:

- Meaningful Naming.
- Small and Focused Methods.
- Separation of Concerns.
- Consistent Coding Conventions.
- Input Validation.
- Error Handling.
- Avoiding Unnecessary Duplication.
- Appropriate Comments.
- Readable Data Structures and Algorithms.

## 11.4. Design Patterns

Các pattern được xem xét trong phạm vi hệ thống:

| Pattern | Mục đích |
|---|---|
| MVC | Phân tách Model, View và Controller. |
| Repository | Trừu tượng hóa phương thức truy cập dữ liệu. |
| Factory | Hỗ trợ khởi tạo các đối tượng hoặc thành phần xử lý có biến thể khi cần thiết. |
| Strategy | Tách các thuật toán hoặc quy tắc xử lý có thể thay đổi. |
| Adapter | Kết nối thành phần nghiệp vụ với thư viện hoặc cơ chế lưu trữ khi có nhu cầu chuyển đổi interface. |

Dependency Injection được sử dụng để hỗ trợ quản lý sự phụ thuộc giữa các thành phần.

Các pattern chỉ được triển khai khi thực sự giải quyết một vấn đề thiết kế. Việc báo cáo pattern đã áp dụng phải dựa trên mã nguồn thực tế, không chỉ dựa vào tên lớp hoặc nội dung đặc tả.

# 12. Phạm vi kiểm thử (Testing Scope)

## 12.1. Unit Testing

Kiểm thử các thành phần nghiệp vụ độc lập, bao gồm:

- Kiểm tra dữ liệu sinh viên.
- Kiểm tra mã định danh trùng lặp.
- Kiểm tra dữ liệu môn học.
- Kiểm tra điều kiện gán môn.
- Kiểm tra dữ liệu nhập CSV.
- Kiểm tra xung đột thời khóa biểu.
- Kiểm tra tính hợp lệ của kết quả học tập.

## 12.2. Integration Testing

Kiểm thử sự tương tác giữa các thành phần:

- CSV Repository và tệp dữ liệu.
- Controller và Service.
- ASP.NET Core Identity và SQL Server.
- Tạo tài khoản và liên kết hồ sơ.
- Gán môn học và phân lớp.
- Nhập dữ liệu hàng loạt.
- Cập nhật và truy xuất kết quả học tập.
- Kiểm tra tính toàn vẹn giữa các tệp dữ liệu.

## 12.3. Authorization Testing

Kiểm thử quyền hạn của từng vai trò:

- Administrator truy cập các chức năng quản trị.
- Faculty truy cập lớp được phân công.
- Faculty bị từ chối khi truy cập lớp không được phân công.
- Student xem được hồ sơ của bản thân.
- Student không truy cập được hồ sơ của người khác.
- Người dùng chưa đăng nhập không truy cập được trang được bảo vệ.
- Người dùng không thể thực hiện thao tác trái quyền thông qua URL trực tiếp hoặc HTTP request.
- Tài khoản bị vô hiệu hóa không thể tiếp tục sử dụng chức năng nghiệp vụ.

## 12.4. Large Dataset and Performance Testing

Hệ thống được kiểm thử với ba quy mô dữ liệu đề xuất:

| Dataset | Số lượng sinh viên |
|---|---:|
| Small Dataset | 1.000 |
| Medium Dataset | 10.000 |
| Large Dataset | 100.000 |

Các thao tác được đánh giá gồm:

- Đọc dữ liệu.
- Tìm kiếm sinh viên.
- Lọc dữ liệu.
- Phân trang.
- Phát hiện dữ liệu trùng lặp.
- Nhập dữ liệu CSV.
- Xuất dữ liệu CSV.

Kết quả hiệu năng phải được đo lường trong môi trường kiểm thử thực tế và ghi nhận cấu hình thiết bị, kích thước dữ liệu, phương pháp đo và thời gian thực hiện.

Các ngưỡng hiệu năng cụ thể sẽ được xác định trong Test Plan. Không công bố kết quả hiệu năng nếu chưa có bằng chứng đo lường.

## 12.5. Manual User Acceptance Testing

Thực hiện kiểm thử thủ công theo các quy trình sử dụng chính của ba vai trò.

| UAT | Phạm vi |
|---|---|
| UAT01 | Login, Logout và Account Settings. |
| UAT02 | Student Management. |
| UAT03 | Course and Academic Program Management. |
| UAT04 | User Account Management và Bulk Account Creation. |
| UAT05 | Academic Terms và Class Sections. |
| UAT06 | Timetable và Schedule Conflict Detection. |
| UAT07 | Faculty Portal. |
| UAT08 | Student Portal. |
| UAT09 | Academic Records. |
| UAT10 | CSV Import and Export. |
| UAT11 | Authorization, Usability và Accessibility. |

## 12.6. Testing Evidence

Bằng chứng kiểm thử bao gồm:

- Test Plan.
- Test Cases.
- Automated Test Source Code.
- Test Execution Results.
- Passed, Failed và Skipped Test Statistics.
- Performance Measurement Results.
- Manual UAT Checklist.
- Screenshots của các chức năng và kết quả kiểm thử.

# 13. Các chức năng ngoài phạm vi (Out of Scope)

Những chức năng sau không được triển khai trong phiên bản hiện tại:

| STT | Chức năng ngoài phạm vi |
|---|---|
| 1 | Department Management – Quản lý khoa. |
| 2 | Standalone Faculty Management – Module hồ sơ giảng viên độc lập. |
| 3 | Attendance Management – Điểm danh. |
| 4 | Standalone Room Management – Quản lý phòng học độc lập. |
| 5 | Automatic Timetable Generation – Tự động tạo toàn bộ thời khóa biểu. |
| 6 | Announcements – Thông báo nội bộ. |
| 7 | Notification Center – Trung tâm thông báo. |
| 8 | Tuition and Payment Management – Quản lý học phí. |
| 9 | Scholarship Management – Quản lý học bổng. |
| 10 | GPA Calculation – Tính điểm trung bình GPA. |
| 11 | Graduation Management – Xét tốt nghiệp. |
| 12 | Advanced Grade Approval – Phê duyệt điểm nhiều cấp. |
| 13 | Official Transcript PDF – Xuất bảng điểm chính thức dạng PDF. |
| 14 | Advanced Analytics – Báo cáo và phân tích chuyên sâu. |
| 15 | Excel Import and Export – Nhập và xuất Excel. |
| 16 | Email Verification – Xác minh email. |
| 17 | Email Password Recovery – Khôi phục mật khẩu qua email. |
| 18 | Multi-Factor Authentication – Xác thực đa yếu tố. |
| 19 | Social Login – Đăng nhập bằng tài khoản bên ngoài. |
| 20 | Backup and Restore Portal – Trang sao lưu và khôi phục dữ liệu. |
| 21 | Dedicated Audit Log Portal – Trang nhật ký nghiệp vụ chuyên biệt. |
| 22 | Artificial Intelligence Integration – Tích hợp AI. |
| 23 | Learning Management System – Hệ thống quản lý bài giảng và bài tập. |
| 24 | Online Examination – Thi trực tuyến. |
| 25 | Mobile Application – Ứng dụng di động riêng. |
| 26 | Advanced UI Customization – Tùy chỉnh giao diện nâng cao. |
| 27 | Self-service Course Registration – Sinh viên tự đăng ký học phần. |

Các chức năng ngoài phạm vi có thể được đề cập trong phần Limitations and Future Development của báo cáo nhưng không phải là điều kiện nghiệm thu phiên bản hiện tại.

# 14. Lộ trình phát triển (Development Roadmap)

## Milestone 01 – Core Management

Mục tiêu: Hoàn thiện nghiệp vụ quản lý sinh viên, môn học và chương trình đào tạo.

Nội dung thực hiện:

- Rà soát mã nguồn hiện tại.
- Hoàn thiện Student Management.
- Hoàn thiện Course Management.
- Xây dựng Academic Program Management cơ bản.
- Hoàn thiện tìm kiếm, lọc và phân trang.
- Kiểm tra quy tắc gán môn học.
- Bổ sung kiểm thử liên quan.

Điều kiện hoàn thành: Các chức năng quản lý hồ sơ và môn học hoạt động đúng, dữ liệu được lưu trữ hợp lệ và các bài kiểm thử liên quan đạt yêu cầu.

## Milestone 02 – Account and Security

Mục tiêu: Hoàn thiện hệ thống xác thực, phân quyền và quản lý tài khoản.

Nội dung thực hiện:

- Xây dựng User Accounts.
- Cấp tài khoản Student và Faculty.
- Liên kết tài khoản với hồ sơ sinh viên.
- Cấp tài khoản hàng loạt.
- Thay đổi và đặt lại mật khẩu.
- Bắt buộc thay đổi mật khẩu tạm thời.
- Kích hoạt và vô hiệu hóa tài khoản.
- Kiểm soát phiên đăng nhập.
- Kiểm thử bảo mật và phân quyền.

Điều kiện hoàn thành: Administrator quản lý được tài khoản trên website và các vai trò chỉ truy cập được dữ liệu trong phạm vi cho phép.

## Milestone 03 – Academic Operations

Mục tiêu: Hoàn thiện các nghiệp vụ tổ chức học tập và tra cứu dữ liệu.

Nội dung thực hiện:

- Hoàn thiện Academic Terms.
- Hoàn thiện Class Sections.
- Phân công giảng viên.
- Phân lớp sinh viên.
- Hoàn thiện Timetable hiện có.
- Kiểm tra xung đột lịch.
- Hoàn thiện Faculty Portal.
- Hoàn thiện Student Portal.
- Xây dựng Academic Records cơ bản.
- Kiểm thử các quy trình học vụ.

Điều kiện hoàn thành: Administrator tổ chức được lớp học và lịch học; Faculty quản lý lớp phụ trách; Student tra cứu được thông tin và kết quả học tập cá nhân.

## Milestone 04 – Large Dataset Processing

Mục tiêu: Hoàn thiện và kiểm chứng khả năng xử lý tập dữ liệu lớn.

Nội dung thực hiện:

- Xây dựng CSV Student Import.
- Xây dựng Student Export.
- Xây dựng Course Export.
- Kiểm tra cấu trúc dữ liệu.
- Phát hiện dữ liệu trùng lặp.
- Báo cáo kết quả nhập dữ liệu.
- Kiểm tra tính toàn vẹn của CSV.
- Tối ưu tìm kiếm và phân trang.
- Thực hiện kiểm thử với các tập dữ liệu lớn.
- Ghi nhận kết quả hiệu năng.

Điều kiện hoàn thành: Hệ thống xử lý được các tập dữ liệu kiểm thử đã xác định và có bằng chứng về tính chính xác, tính toàn vẹn và hiệu năng.

## Milestone 05 – Final Verification and Acceptance

Mục tiêu: Hoàn thiện chất lượng hệ thống và chuẩn bị bàn giao.

Nội dung thực hiện:

- Rà soát SOLID Principles.
- Rà soát Clean Code.
- Đánh giá Design Patterns thực tế.
- Hoàn thiện giao diện và điều hướng.
- Thực hiện Automated Testing.
- Thực hiện Integration Testing.
- Thực hiện Authorization Testing.
- Thực hiện Performance Testing.
- Thực hiện Manual UAT.
- Rà soát Usability và Accessibility.
- Kiểm tra quá trình build và publish.
- Chuẩn bị tài liệu và bằng chứng nghiệm thu.

Điều kiện hoàn thành: Tất cả yêu cầu thuộc phạm vi dự án được xác minh, các lỗi ảnh hưởng đến chức năng hoặc bảo mật được xử lý và tài liệu phù hợp với hệ thống thực tế.

# 15. Sản phẩm bàn giao (Project Deliverables)

| ID | Sản phẩm bàn giao |
|---|---|
| DEL01 | Project Scope Specification. |
| DEL02 | Functional and Non-Functional Requirements. |
| DEL03 | Use Case Diagram. |
| DEL04 | Class Diagram. |
| DEL05 | Package Diagram. |
| DEL06 | Data Structure and Storage Design. |
| DEL07 | Test Plan and Test Cases. |
| DEL08 | Complete Application Source Code. |
| DEL09 | SQL Server Database Configuration and Migrations. |
| DEL10 | CSV Data Templates and Test Datasets. |
| DEL11 | Automated Test Source Code. |
| DEL12 | Automated Test Results. |
| DEL13 | Performance Testing Results. |
| DEL14 | Manual UAT Results. |
| DEL15 | Installation and User Instructions. |
| DEL16 | Assignment Part 1 Report. |
| DEL17 | Assignment Part 2 Report. |

Mã nguồn bàn giao phải loại trừ những thư mục build và dữ liệu môi trường phát triển không cần thiết, đồng thời không chứa mật khẩu, thông tin bí mật hoặc dữ liệu cá nhân thực tế dùng ngoài mục đích kiểm thử được phép.

# 16. Tiêu chí nghiệm thu (Acceptance Criteria)

Hệ thống được xem là hoàn thành trong phạm vi dự án khi đáp ứng các điều kiện sau:

| ID | Tiêu chí nghiệm thu |
|---|---|
| AT01 | Administrator đăng ký, xem và chỉnh sửa được hồ sơ sinh viên. |
| AT02 | Administrator quản lý được chương trình đào tạo và môn học. |
| AT03 | Hệ thống kiểm tra đúng điều kiện gán môn học. |
| AT04 | Ba vai trò có thể đăng nhập và đăng xuất. |
| AT05 | Administrator cấp được tài khoản riêng lẻ và hàng loạt. |
| AT06 | Các chức năng đổi mật khẩu, reset mật khẩu và trạng thái tài khoản hoạt động đúng. |
| AT07 | Administrator quản lý được kỳ học và lớp học. |
| AT08 | Administrator phân công được giảng viên và phân lớp sinh viên. |
| AT09 | Hệ thống phát hiện được các xung đột thời khóa biểu trong phạm vi đã quy định. |
| AT10 | Faculty chỉ truy cập được các lớp và sinh viên thuộc phạm vi được phân công. |
| AT11 | Faculty cập nhật được kết quả học tập hợp lệ. |
| AT12 | Student chỉ xem được thông tin và dữ liệu học tập của bản thân. |
| AT13 | Hệ thống nhập và xuất được dữ liệu CSV theo phạm vi đã xác định. |
| AT14 | Hệ thống phát hiện được dữ liệu không hợp lệ và dữ liệu trùng lặp. |
| AT15 | Hệ thống có bằng chứng kiểm thử trên các tập dữ liệu lớn. |
| AT16 | Giao diện dễ sử dụng và đáp ứng các kiểm tra accessibility đã xác định. |
| AT17 | Mã nguồn thể hiện các nguyên tắc SOLID, Clean Code và Design Patterns phù hợp. |
| AT18 | Các bài kiểm thử tự động bắt buộc đạt yêu cầu, không còn test thất bại chưa được xử lý. |
| AT19 | Không còn lỗi bảo mật nghiêm trọng đã biết hoặc lỗi chức năng cản trở các quy trình nghiệp vụ chính. |
| AT20 | Mã nguồn có thể build và triển khai thành công trong môi trường mục tiêu. |
| AT21 | Tài liệu thiết kế, mã nguồn và bằng chứng kiểm thử nhất quán với nhau. |

Việc nghiệm thu phải dựa trên kết quả kiểm thử thực tế. Các chức năng chỉ được xem là hoàn thành khi có bằng chứng xác minh phù hợp.

# 17. Quản lý phạm vi dự án (Scope Control)

Phạm vi được xác định trong tài liệu này là cơ sở để quản lý quá trình thiết kế, phát triển và nghiệm thu hệ thống SIMS.0.

Trong quá trình phát triển:

- Ưu tiên hoàn thiện các chức năng thuộc phạm vi đã xác định.
- Không bổ sung module mới nếu không có yêu cầu cần thiết.
- Không thay đổi kiến trúc hoặc công nghệ chỉ vì mục đích mở rộng hệ thống.
- Các thay đổi phải được đánh giá về tác động đối với mã nguồn, dữ liệu, kiểm thử và tiến độ.
- Việc sửa lỗi, cải thiện bảo mật và tối ưu hiệu năng trong phạm vi hiện tại không được xem là mở rộng nghiệp vụ.
- Những yêu cầu mới không cần thiết cho mục tiêu dự án được đưa vào danh sách Future Development.
- Tài liệu thiết kế phải được cập nhật nếu có thay đổi đã được phê duyệt.

# 18. Kết luận (Conclusion)

Student Information Management System được xây dựng với phạm vi tập trung vào quản lý thông tin sinh viên, quản lý môn học, tổ chức lớp học, thời khóa biểu, xác thực, phân quyền, kết quả học tập và xử lý tập dữ liệu lớn.

Hệ thống bao gồm ba vai trò người dùng, sáu module chức năng chính và năm milestone phát triển. Kiến trúc ASP.NET Core MVC kết hợp CSV và SQL Server được duy trì để đáp ứng yêu cầu nghiệp vụ cũng như mục tiêu học thuật của Unit 20.

Dự án ưu tiên chất lượng thiết kế, khả năng bảo trì, hiệu năng, bảo mật, tính toàn vẹn dữ liệu và kiểm thử tự động thay vì số lượng chức năng.

Phạm vi này là cơ sở thống nhất cho quá trình tiếp tục phát triển, xây dựng tài liệu thiết kế, kiểm thử và nghiệm thu hệ thống SIMS.0.
