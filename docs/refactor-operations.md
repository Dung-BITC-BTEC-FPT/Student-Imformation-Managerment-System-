# SIMS refactoring operations

## Upgrade an existing environment to SIMS 5.0

1. Stop the web application. Confirm which directory and SQL database its environment uses.
2. Copy the full academic directory, including private documents, and take a verified SQL backup.
3. Restore both stores into an isolated rehearsal environment. Use the commands below on that pair and verify its row counts, faculty links and retained IDs.
4. Repeat the commands with the working environment settings once the rehearsal passes. Start SIMS after the final integrity check.

```powershell
Set-Location 'D:\SIMS.0'
dotnet run --project .\Sims -- init-identity
dotnet run --project .\Sims -- migrate-academic-data
dotnet run --project .\Sims -- verify-academic-data
dotnet run --project .\Sims
```

The migration adds the unique FacultyId reference in SQL and maps existing Faculty accounts to separate CSV profiles. It preserves the account IDs and section IDs and records the mapping in `academic-lifecycle-backup/faculty-account-map.csv`. Student and faculty profiles with no recorded gender use **Not Specified**. Existing semester dates are preserved. A legacy semester without an approved teaching end date stays in compatibility mode. New semesters have a season and default to a ten-day break.

The `seed-campus-2026` command writes the 2026 timetable and profile data to an empty, explicitly configured `Campus2026Data` staging folder in Development. It validates all classes, student rosters, course coverage, teacher allocation and weekly schedule before reporting success. It does not create sign-in accounts. Include `attendance.csv` in academic backups once the application has initialized the store.

The command stops for duplicate persistent class codes, conflicting membership ranges and unmapped references. Resolve those records on a copy before retrying. If recovery is required, stop the application and restore matching source, academic directory and SQL checkpoints. The Windows workspace checkpoint is `.refactor-backup/AL00-v5`. The SQL verification report and rehearsal evidence are under `.refactor-backup/AL07-v5`.

### Assessment storage

The academic root stores assessment CSV and the private `assessment-files` subdirectory. The application validates uploaded PDF and DOCX files and uses object permissions for downloads. Format checks and checksums provide file validation and integrity. This installation has no dedicated malware scanner. Keep uploaded documents and the CSV metadata in the same backup and review integrity on the restored copy.

### Review demo

Use a separate development database with a `SimsIdentity_Demo_` prefix and a dedicated folder named `SimsDemoData`. Run `seed-demo` and use the supplied demo password with `admin@sims-demo.example.test`, `faculty01@sims-demo.example.test` or `seedit01@sims-demo.example.test`. The demo includes three academic programs, persistent classes used across two semesters, PDF briefs, submitted work and an example grade with feedback.

Open **Classes** as Administrator and change the working semester in a workspace. Open **Submissions** as Faculty and compare pending work and graded work. Open **My Grades** as Student and select **Programming Portfolio** to see personal feedback. Run `verify-academic-data` with the same demo settings afterward.

## Historical operations notes

## Final Refinement verification

Pause SIMS writers and set the Identity connection and CSV directory for the same environment. Run `dotnet run --project Sims -- verify-academic-data` from the source checkout or `dotnet Sims.dll verify-academic-data` from the published directory. Compare the file counts, Identity status and exit code. The verifier reads nine business files and checks historical references, including assignments to inactive Faculty. It reports supported legacy program and student headers as warnings and keeps their rows in the relationship checks. It acquires the existing CSV file lock where available. A matching SQL backup and CSV copy are required for a consistent recovery point.

The FR00 source and CSV checkpoint is `.refactor-backup/FR00-20261204`. It contains a checksum manifest and SQL schema, row counts and the path to the validated COPY_ONLY SQL backup. The FR02 source checkpoint is `.refactor-backup/FR02-20261204`. Stop the application before restoring an earlier source checkpoint. The Final Refinement uses the same business schema, so select CSV and SQL backups based on whether data has to be restored. Restore a SQL backup into a separate recovery database for review before replacing any live configuration.

## Migrate an existing store

1. Stop the application and confirm the active AcademicData and Identity settings.
2. Back up the full academic directory and SQL Identity database. Verify the SQL backup. Use the matching CSV and Identity snapshots for rollback.
3. Run the command on a copy of the academic directory first. The command resolves legacy Faculty IDs in the configured Identity database before conversion.
4. Review the tables, retained IDs and migration reports. Run the same command for the actual data path once the preview is satisfactory.

```powershell
Set-Location 'D:\SIMS.0'
dotnet run --project .\Sims -- migrate-academic-data
dotnet run --project .\Sims
```

A legacy section becomes one class by default, with its original section GUID and roster intact. The routine stops if a student would belong to two classes in the same term, if required legacy links are missing or if other checked relationships fail. No automatic cohort merge is performed. Review `legacy-section-schema/migration-errors.txt` and explicitly resolve the mapping before retry. Course assignments without a corresponding legacy roster entry appear in `unmapped-course-assignments.txt`. Review this report before deciding how to assign these students. Meetings and academic results retain their original identifiers and files.

The old sections header serves as a commit marker. The class and enrollment files are written before the sections header is replaced. If the write stops before replacement, the original header and source backups allow a retry. The archived roster and course assignment files are compared against their originals before removing the retired inputs.

On this machine, the checkpoint is `.refactor-backup/RF01-baseline`. It contains the nine pre-migration CSV files and a source snapshot. The verified SQL backup is `D:\Downloads\MSSQL15.SQLEXPRESS\MSSQL\Backup\SimsIdentity_RF01_20261203_154653.585.bak`. To roll back, stop SIMS, preserve a snapshot of any later data, restore the checkpoint source and CSV together, then confirm configuration before launch. Restore SQL to a separate recovery database first if the Identity state also needs recovery. This refactor applied no SQL Identity schema change to the working database.

## Run an isolated demo

Use a fresh CSV folder named `SimsDemoData` and a fresh database named `SimsIdentity_Demo` or `SimsIdentity_Demo_<suffix>`. The seeder requires Development and checks that the first run starts in a dedicated empty environment. Use a separate PowerShell window so the demo configuration stays scoped to that window.

```powershell
Set-Location 'D:\SIMS.0'
$env:ConnectionStrings__Identity = 'Server=.\SQLEXPRESS;Database=SimsIdentity_Demo;Integrated Security=True;TrustServerCertificate=True'
$env:AcademicData__Path = 'D:\SIMS.0\demo-local\SimsDemoData'
dotnet run --project .\Sims -- seed-demo
dotnet run --project .\Sims
```

Enter a strong demonstration password at the prompt. This password is used for the first creation of the demo accounts. A rerun retains the existing credentials and data. Use `admin@sims-demo.example.test`, `faculty01@sims-demo.example.test` or `seedit01@sims-demo.example.test` for the three roles. The prepared [CSV evidence](../demo-data/refactored/SimsDemoData) contains the complete generated example from the verification database. Run the seeder for a fresh environment to build faculty references against its own Identity IDs.

Demo route: open IT2601, show its 20 students and three sections, show the weekly calendar, then open the assigned section in Faculty Academic Results and view the recorded result from the Student account.
