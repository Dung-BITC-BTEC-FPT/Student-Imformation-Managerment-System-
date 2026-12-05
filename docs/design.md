# SIMS refactoring design

## SIMS 5.0 academic lifecycle and assessment

A class belongs to an academic program and has a starting semester. Roster membership has a starting semester and an optional exclusive ending semester. A teaching assignment is unique for a class, semester and subject. It references a faculty profile. Its students come from the class roster during the corresponding semester.

```mermaid
classDiagram
    AcademicProgram "1" --> "*" StudentClass
    AcademicProgram "1" --> "*" Student
    AcademicProgram "1" --> "*" Course
    StudentClass "1" --> "*" ClassEnrollment
    Student "1" --> "*" ClassEnrollment
    Term "1" --> "*" Section
    StudentClass "1" --> "*" Section
    Course "1" --> "*" Section
    FacultyProfile "1" --> "*" Section
    Section "1" --> "*" ClassMeeting
    Section "1" --> "*" Assignment
    Assignment "1" --> "*" Submission
    Student "1" --> "*" Submission
    Submission "1" --> "0..1" Grade
    Grade "1" --> "*" GradeChange
    Assignment "1" --> "0..1" PrivateFile
    Submission "1" --> "1" PrivateFile
```

```mermaid
flowchart LR
    Admin[Administrator] --> People[Maintain profiles and linked accounts]
    Admin --> Semester[Set up a semester and timetable]
    Admin --> Review[Review grades and export CSV]
    Faculty --> Teach[Publish assignments for assigned subjects]
    Faculty --> Grade[Review submissions and grade]
    Student --> Submit[Submit or replace a document]
    Student --> Feedback[View personal scores and feedback]
```

```mermaid
flowchart LR
    Razor["Razor Views"] --> MVC["MVC Controllers"]
    MVC --> Queries["Workspace and dashboard queries"]
    MVC --> Records["Academic and assessment repositories"]
    MVC --> Accounts["AccountAdministration"]
    Accounts --> Identity["ASP.NET Core Identity / EF Core"]
    Identity --> SQL[("SQL Server")]
    Records --> Gate["Shared CSV write coordination"]
    Gate --> Csv[("Academic and assessment CSV")]
    Records --> Files["Private document storage"]
    Files --> Blobs[("App_Data / assessment-files")]
```

SQL stores sign-in accounts, role membership and unique links to profile IDs. The CSV reference chain is `terms.csv` and `classes.csv` to `sections.csv`, then `assignments.csv` to `submissions.csv`, `grades.csv` and `grade-history.csv`. `files.csv` maps an opaque storage key and hash to the authorized parent assignment or submission. The file download action resolves that parent again before opening the private document.

Grade writes coordinate the current score and history using a pending record and idempotent recovery. A replacement submission first persists the new private blob and metadata, then replaces the submission row. Cleanup removes the old blob after the reference changes. The verifier detects invalid references, version history and file size or checksum differences.

## Previous implementation

The following diagrams describe the pre-5.0 baseline.

## SIMS 4.0 task-oriented workspace

The presentation calls a section a **Class Subject**. Guided Class Setup routes writes through `ClassesController`, `SectionsController` and `TimetableController`. Schedule returns use a server allowlist. Class setup progress comes from the existing academic and Identity records.

```mermaid
flowchart LR
    Home["HomeController"] --> Work["DashboardWorkQuery"]
    Classes["ClassesController"] --> Read["ClassWorkspaceQuery"]
    Sections["SectionsController"] --> Read
    Work --> Read
    Read --> Catalog["Academic and term contracts"]
    Read --> Teaching["Class, section and schedule contracts"]
    Read --> Accounts["AccountAdministration"]
    Teaching -. implemented by .-> Repositories["Specialized CSV repositories"]
    Repositories --> Store["Shared CSV storage and write coordination"]
```

The workspace query batches roster counts, subjects and lessons for a set of classes. The dashboard query applies the selected term and uses the same setup rules. The class diagram and CSV relationships below describe the same persisted domain. [Sitemap and business workflow](workspace-guide.md)

## Use cases

```mermaid
flowchart LR
    A[Administrator] --> U[Manage students and accounts]
    A --> C[Manage programs, courses and terms]
    A --> G[Run Guided Class Setup and manage Class Workspace]
    A --> S[Organize sections and assign faculty]
    A --> T[Create, edit and remove scheduled meetings]
    A --> R[Review results]
    A --> D[Import and export CSV]
    F[Faculty] --> M[View assigned classes and students]
    F --> V[View own timetable]
    F --> W[Enter results for assigned sections]
    L[Student] --> P[View own class, courses, timetable and results]
    A --> I[Sign in and manage own password]
    F --> I
    L --> I
```

## Class relationships

```mermaid
classDiagram
    AcademicProgram "1" -- "*" Student
    AcademicProgram "1" -- "*" Course
    AcademicProgram "1" -- "*" StudentClass
    Term "1" -- "*" StudentClass
    StudentClass "1" -- "*" ClassEnrollment
    Student "1" -- "*" ClassEnrollment
    StudentClass "1" -- "*" Section
    Course "1" -- "*" Section
    SimsUser "1" -- "*" Section : Faculty
    Section "1" -- "*" ClassMeeting
    Section "1" -- "*" AcademicResult
    Student "1" -- "*" AcademicResult
    Student "1" -- "0..1" SimsUser : Student account
```

A student can belong to one class per term. Every section reads its roster from that class. A class offers a course at most once. Each student/section pair can have one structured Pass or Fail result. A student without a result has a pending result.

## Packages

```mermaid
flowchart LR
    P["Controllers, Razor Views and Models"] --> A["Academics domain and contracts"]
    P --> I["Identity"]
    R["Infrastructure"] --> A
    R --> I
    App["Program.cs"] --> R
    App --> I
    I --> A
```

## Logical architecture

```mermaid
flowchart LR
    MVC["MVC use cases"] --> Contracts["Academic, term, class, section, schedule and result contracts"]
    Repositories["Six focused CSV repositories"] -. implement .-> Contracts
    Repositories --> Queries["CsvAcademicQueries"]
    Repositories --> Store["CsvAcademicStore"]
    Queries --> Store
    Repositories --> Rules["ScheduleConflictValidator"]
    Store --> Lock["CsvWriteCoordinator"]
    Store --> Tables["CSV tables"]
    Store --> Recovery["CsvMigrationService and CsvClassJournal"]
    CLI["verify-academic-data"] --> Verifier["AcademicDataVerifier"]
    Verifier --> Store
    Verifier --> Rules
    Verifier --> DB["IdentityDatabase"]
    Tables --> Files[("Academic CSV")]
    DB --> SQL[("SQL Server Identity")]
```

The catalog, terms, class roster, section, schedule and result repositories own their respective rules. Shared queries resolve cross-file lookups. The shared store defines schemas, initializes files and supports migration and recovery. The split reduces the set of methods each controller receives. Use cases spanning several CSV relationships still need coordinated reads.

Transaction-owned SQL application locks coordinate Student provisioning with profile deletion, and Faculty assignment with activation, deactivation and account deletion. Operations taking both locks acquire SQL before the CSV lock. Atomic replacement protects individual files. Class creation with initial memberships uses a journal to recover orphaned roster entries after interruption. CSV and SQL have separate persistence and recovery boundaries.

## CSV and Identity relationships

```mermaid
erDiagram
    PROGRAMS ||--o{ STUDENTS : program
    PROGRAMS ||--o{ COURSES : program
    PROGRAMS ||--o{ CLASSES : program
    TERMS ||--o{ CLASSES : term
    CLASSES ||--o{ CLASS_ENROLLMENTS : roster
    STUDENTS ||--o{ CLASS_ENROLLMENTS : membership
    CLASSES ||--o{ SECTIONS : offers
    COURSES ||--o{ SECTIONS : course
    ASP_NET_USERS ||--o{ SECTIONS : faculty
    SECTIONS ||--o{ MEETINGS : calendar
    SECTIONS ||--o{ ACADEMIC_RECORDS : results
    STUDENTS ||--o{ ACADEMIC_RECORDS : receives
    STUDENTS o|--o| ASP_NET_USERS : student_link
```

## CSV schema

| File | Columns |
|---|---|
| programs.csv | Code, Name, IsActive |
| students.csv | Id, Name, Email, BirthDate, ProgramCode, AcademicRecord, IsActive |
| courses.csv | Code, Title, ProgramCode, IsActive |
| terms.csv | Code, Name, StartDate, EndDate |
| classes.csv | Id, Code, Name, ProgramCode, TermCode |
| class-enrollments.csv | ClassId, StudentId |
| sections.csv | Id, Code, ClassId, CourseCode, FacultyId |
| meetings.csv | Id, SectionId, Day, Start, End, Room |
| academic-records.csv | Id, StudentId, SectionId, Result, Remarks, UpdatedBy, UpdatedAtUtc |

Program code and student ID comparisons are case insensitive. Term is derived from the class. Faculty ID resolves to a SQL Identity account. Legacy headers for programs and students remain readable. See the [migration and demo guide](refactor-operations.md) for deployment steps and the [verification report](verification.md) for coverage.
