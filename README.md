# SIMS

SIMS is a student information management system for the Unit 20 assignment. The refactored web application uses C#, ASP.NET Core MVC, and Razor Views on .NET 10. ASP.NET Core Identity uses SQL Server through EF Core. Academic data is read from and written to CSV files.

## Run locally

Install the .NET 10 SDK and use a SQL Server instance with an appropriately permissioned Windows or SQL login. The default Development profile uses local SQL Server Express (`.\SQLEXPRESS`) with Windows Authentication. Set `ConnectionStrings__Identity` to use a different server or database. For deployment, configure SQL Server with a trusted certificate and grant the application account only the permissions it needs.

Run these commands in PowerShell from the project root.

```powershell
$env:ConnectionStrings__Identity = 'Server=.\SQLEXPRESS;Database=SimsIdentity;Integrated Security=True;TrustServerCertificate=True'
$env:AcademicData__Path = Join-Path $PWD 'Sims\App_Data'
dotnet restore Sims.slnx
dotnet dev-certs https --trust
dotnet run --project Sims -- init-identity
dotnet run --project Sims -- create-user Administrator admin@example.com
dotnet run --project Sims
```

The account command prompts for a password. Use at least 12 characters, including an uppercase letter, a lowercase letter, a digit, and a special character. Sign in with the new account at **https://localhost:7135**.

Run the first Administrator bootstrap from a terminal with the .NET CLI. Afterwards, the administrator can open **User accounts** to issue Student and Faculty accounts individually or in batches. The CLI also supports provisioning from a terminal.

After registering a student in the web application, provision their linked account. Replace `SV001` with the registered student ID.

```powershell
dotnet run --project Sims -- create-user Student sv001@example.com SV001
dotnet run --project Sims -- create-user Faculty faculty@example.com
```

`init-identity` applies EF Core migrations and creates the three roles. Run it as part of deployment before starting the web application. `create-user` creates one account and assigns its role in the same SQL transaction. Student and Faculty accounts must change the initial password. A Student account requires an existing, unlinked student ID in the active CSV store.

For an existing store, back up its CSV and private documents together with SQL Server. Run `init-identity`, `migrate-academic-data` and `verify-academic-data` in that order during a maintenance window. [Migration and demo guide](docs/refactor-operations.md)

## Features and permissions

| Requirement | Workflow |
|---|---|
| Students | Administrators register and edit profiles, set status, search and filter, and review class membership, linked account and courses. Class management owns roster changes. |
| Faculty | Administrators maintain faculty profiles, import and export records, create linked accounts, and view teaching history. Profile and account status have separate controls. |
| Courses and programs | Administrators manage, search and filter courses, and add, edit or deactivate programs. The repository checks program changes against existing class sections. |
| User accounts | Administrators issue, reset, deactivate or permanently delete Student and Faculty sign-in accounts. Faculty class sections must be reassigned before deletion. Student profiles and academic records are retained. Account removal releases the profile for another account. Resets, deactivation and deletion revoke existing sessions. |
| Academic records | Faculty see their assigned classes and enrolled students and enter a Pass or Fail result with remarks. Administrators review results and students see their own. |
| Classes and semesters | A persistent class has one starting semester and reuses its roster in subsequent semesters. A transfer ends one membership and starts another in the effective semester. Each teaching assignment belongs to one class, semester and subject. |
| Timetables | Administrators manage recurring meetings and view the term timetable. Students see their own enrolled sections, and faculty see the sections they teach. |
| Assignments and submissions | Faculty draft and publish assignments in assigned subjects. Students upload or replace PDF or DOCX submissions before the server deadline, until graded. |
| Assignment grades | Faculty and administrators grade authorized submissions. Grade changes require a reason and retain version history. Students see their own scores and feedback. |
| CSV exchange | Student and faculty imports have preview and confirmation. Exports cover students, faculty, programs, courses, classes and assignment grades. Account import remains in User Accounts. |

Student records and user accounts are created in separate steps. Closing a course prevents new assignments and preserves existing ones. On the credential screen, hand the temporary password securely to its account owner. Administrators can issue a new temporary password if the generated credential is lost.

### Guided Class Setup

1. Open **Dashboard → Create Class** or **Academic Terms → Create Class in This Term**. Save the class information.
2. In **Add Students**, search and select eligible students for the class. Use **Add Later** to continue without a roster.
3. In **Subjects & Teachers**, check the subjects to assign and choose an active teacher for each.
4. In **Arrange Timetable**, open **Add Schedule** for each subject. The form supplies the saved term, class, subject and teacher. After saving, it returns to the schedule step.
5. Open **Class Workspace** to review progress and manage students, assignments and lessons. **Continue Setup** resumes the first outstanding task.

Each successful step saves its data. To prepare a later semester, open the same Class Workspace and choose its **Working semester**. The global **Timetable → Create Schedule** route supports selection of semester, class and subject. Faculty record Pass or Fail from **My Classes → Course Results**. Students see those outcomes under **Course Results** and see numeric assignment scores under **My Grades**. [Workspace guide and sitemap](docs/workspace-guide.md)

SIMS checks for conflicts involving the room, faculty member, section, or enrolled students. Meetings in overlapping terms are checked only when the same weekday occurs in both terms. Adjacent time slots can be booked.

### Delete records

Administrators can delete student profiles, Faculty accounts, courses, academic programs, terms and class sections after reviewing the confirmation page. Open **Faculty → Manage faculty accounts** to manage Faculty sign-in accounts. SIMS protects academic history and blocks deletion while records are linked. Remove a student's sign-in account and class memberships before deleting the student's profile. Reassign a Faculty member's classes before deleting their account. A section must have no meetings or results. A class must have no members or sections. A term must have no classes. A course must have no sections. A program must have no courses, students or classes.

## Architecture and data

```mermaid
flowchart LR
    Browser["Browser"] --> Web["ASP.NET Core MVC and Razor"]
    Web --> Identity["ASP.NET Core Identity"]
    Identity --> EF["EF Core"]
    EF --> SQL[("SQL Server")]
    Web --> Records["Academic, term, class, section, schedule and result contracts"]
    Records --> Repo["Focused CSV repositories"]
    Repo --> Storage["CsvAcademicStore and CsvWriteCoordinator"]
    Storage --> CSV[("CSV")]
```

Controllers receive the academic contracts they need through dependency injection. Each CSV repository validates and writes its own area using the shared `CsvAcademicStore` and per-directory `CsvWriteCoordinator`. `CsvTable<T>` maps each record to its CSV fields. `AccountAdministration` provisions accounts through Identity.

| Data | Store | Relationship |
|---|---|---|
| Accounts and roles | SQL Server, default database `SimsIdentity` | Optional, individually unique `StudentId` and `FacultyId` link accounts to CSV profiles. |
| Academic programs | `programs.csv` | A program can have many students and courses. SIMS seeds sample programs when it initializes a new data directory. |
| Student records | `students.csv` | Each student ID is unique, and each student belongs to one program. |
| Courses | `courses.csv` | Each course code is unique, and each course belongs to one program. |
| Faculty profiles | `faculty.csv` | A faculty ID can be linked to one account and many teaching assignments. |
| Classes | `classes.csv` | Each class belongs to one program and has a starting semester. |
| Academic semesters | `terms.csv` | Spring, Summer and Fall carry teaching dates and an end date that includes the semester break. |
| Teaching assignments | `sections.csv` | A section belongs to a class, semester and course and references a faculty profile. |
| Weekly meetings | `meetings.csv` | Multiple recurring meetings can belong to a section. |
| Class rosters | `class-enrollments.csv` | Each record links a student to a class through an effective semester range. |
| Academic results | `academic-records.csv` | Each enrolled student has at most one result per class section. |
| Assessments | `assignments.csv`, `submissions.csv`, `grades.csv`, `grade-history.csv`, `files.csv` | Assignments belong to a section. A student has one current versioned submission per assignment. A grade applies to the submitted version. Grade changes retain an audit history. |

The default data directory is `Sims/App_Data`. Set `AcademicData__Path` to change it. Private documents are stored in its `assessment-files` subdirectory, with a 20 MB limit by default. Set `Assessment__MaxUploadBytes` to change the limit. Keep the data directory outside the web root and back it up alongside the Identity database. When restoring, use matching backups of the CSV files, private documents and SQL Server.

Pause writes and run `dotnet run --project Sims -- verify-academic-data` to check references, roster ranges, grade history, file checksums and SQL linkage. The command reports issues by record and returns a nonzero exit code if verification fails. [Design and schema](docs/design.md) · [Migration and demo guide](docs/refactor-operations.md) · [Verification report](docs/verification.md)

## Non-functional requirements and verification

| Requirement | Design and verification |
|---|---|
| Scalability and performance | CSV files are read sequentially, and list pages show up to 25 rows. An automated test covers 100,000 student records. Searches scan the file and writes replace it. Peak-hour response times require a representative load test. |
| Security and integrity | HTTPS, secure cookies, CSRF protection, lockout after repeated sign-in failures, and server-side role checks. Identity hashes passwords. |
| Usability and accessibility | English interface, responsive layout, form labels, keyboard navigation, a skip link, and validation messages. Formal accessibility conformance has yet to be assessed. |
| Reliability | A write completes in a temporary file in the same directory before replacing the destination. A write lock serializes changes. Verify shared filesystem locking and replacement semantics before running multiple hosts. |

## Automated tests

```powershell
dotnet test Sims.slnx
$env:SIMS_TEST_SQL_CONNECTION = 'Server=.\SQLEXPRESS;Database=SimsIdentity_Test;Integrated Security=True;TrustServerCertificate=True'
dotnet test Sims.slnx --logger 'trx;LogFileName=sims-tests.trx'
Remove-Item Env:SIMS_TEST_SQL_CONNECTION
```

The first command runs the standalone CSV tests. With the SQL connection configured, integration tests start the application over HTTPS and use temporary CSV files and the dedicated `SimsIdentity_Test` database. See the [verification results](docs/verification.md) for the suite and measured dataset sizes. The TRX report is written to `Sims.Tests/TestResults`.

