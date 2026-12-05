# SIMS refactoring verification

## Campus 2026 · 4 December 2026

The release built and published successfully. All 37 automated tests passed, including attendance permissions, rejection of out-of-roster submissions, stale-edit handling and separate Faculty IDs. [Test results](../Sims.Tests/TestResults/sims-campus2026-verified.trx)

The browser preview verified the dashboards as Admin, Faculty and Student. Class creation and roster assignment have separate sidebar links. The assignment screen opened an existing class with ten students. The Faculty table showed F01 first and all twelve faculty profiles. It fit its desktop region at 1440 px. At 390 px, horizontal scrolling stayed inside the table.

The working reset preserved the single Admin account and its existing credential and removed 16 old non-admin accounts. The active academic directory now has 100 student profiles, 12 faculty profiles, 5 programs, 90 courses, 10 classes, 100 roster memberships, 3 semesters and 90 weekly lessons. The new student and faculty profiles are available for account provisioning. SQL and the academic directory passed the final integrity check with zero errors and zero warnings. [Data integrity output](../.refactor-backup/Campus2026-Live-20261204_210507_199/live-verification.txt) · [Login smoke](../.refactor-backup/Campus2026-Live-20261204_210507_199/login-smoke.txt)

| Semester | Dates | Break |
|---|---|---|
| Spring 2026 | 1 January – 30 April | 21–30 April |
| Summer 2026 | 1 May – 31 August | 22–31 August |
| Fall 2026 | 1 September – 31 December | 22–31 December |

Each class has three subjects per semester. The two classes in each program cover all 18 subjects across the year. Weekly lessons are balanced between 07:15–09:15 and 09:25–11:25, with 45 lessons in each slot across the three semesters. The audit found no room, faculty or class conflicts. [Timetable audit](../.refactor-backup/Campus2026-Live-20261204_210507_199/schedule-audit.txt)

The pre-reset SQL backup passed `RESTORE VERIFYONLY`. The previous App_Data directory and checksum manifest are in the same checkpoint. [Backup verification](../.refactor-backup/Campus2026-Live-20261204_210507_199/sql-backup.txt)

## SIMS 5.0 academic lifecycle · 4 December 2026

| Area | Evidence |
|---|---|
| Baseline and backups | The source checkpoint in `.refactor-backup/AL00-v5` matched 145 source files in the available `SIMS.0.zip` by SHA-256. All nine working CSV files matched the checkpoint after development. SQL Server validated the COPY_ONLY backup. |
| Migration rehearsal | Restored the matching SQL backup to `SimsIdentity_Migration_AL5` and used a separate academic directory. Two migration runs retained 13 students, 4 classes, 9 memberships and 3 teaching assignments, and linked 4 faculty profiles. Integrity reported zero errors and one compatibility warning for the original programs header. |
| Persistent roster and timetable | Automated coverage verifies semester reuse, transfer boundaries, retained roster history, duplicate teaching assignment rejection, conflicting lessons, semester validation and protection of referenced semesters. |
| Coursework and permissions | Automated tests cover draft visibility, teaching scope, student ownership, HTTPS downloads, wrong file content, PDF and DOCX acceptance, invalid archive entry paths, deadline and replacement rules, stale grade edits, grade history and linked profile deactivation. |
| Demo | The isolated release fixture contains 60 students, 6 faculty profiles, 12 teaching assignments across 2 semesters, 3 assignments, 2 submissions and 1 grade. Its verifier reported zero errors and warnings across all 15 CSV tables and SQL Server. |
| Browser checks | Administrator switched an existing class to its next semester and saw 20 retained students and one subject for that semester. Faculty saw assigned submissions. Student saw the personal score and feedback. The 390 px grade table kept horizontal scrolling in its own frame, with filters collapsed by default. Escape closed the mobile navigation and restored focus to its toggle. |
| Working environment | After the user approved the upgrade, SQL Server validated a new COPY_ONLY backup and SIMS verified the backup of all 31 files in App_Data. The upgrade preserved the 17 accounts, their sign-in identifiers and password hashes, and the row counts of all existing CSV tables apart from the new faculty profiles. It linked four Faculty accounts. Integrity reported zero errors and one warning for the supported programs header. [Live checkpoint](../.refactor-backup/AL07-live-20261204_143044_576) |
| Login after live upgrade | The published release rendered the sign-in form over local HTTPS. A synthetic unregistered address reached the Identity query in `SimsIdentity` and received the ordinary form validation message. Two SQL-backed tests passed with separate test accounts, covering successful login and access from a linked Faculty account. [Login smoke output](../.refactor-backup/AL07-live-20261204_143044_576/login-smoke.txt) · [Integration tests](../Sims.Tests/TestResults/sims-al5-live-auth-regression.trx) |

All 35 tests passed in the full run, including the SQL Server and HTTPS tests. The local benchmark covered 1,000, 10,000 and 100,000 students with five measured sequential runs per operation. At 100,000 records, the highest measured operation was duplicate detection at 1,720.9 ms, below the five-second local target. Dashboard work peaked at 1,073.8 ms. [Regression test and benchmark output](../Sims.Tests/TestResults/sims-al5-release-verification.trx)

**Acceptance status** is partial. A complete user acceptance walkthrough, usability sessions with representative users, and screen-reader validation remain pending. File checks validate expected formats, authorization and integrity. No dedicated malware scanner was evaluated. The release was published to a separate directory for smoke testing.

## SIMS 4.0 · 4 December 2026

| Phase | Status | Evidence |
|---|---|---|
| UX00 Baseline | VERIFIED | The 139 source and asset files in the checkpoint matched the current root of `D:\SIMS.0.zip` by SHA-256. Its Faculty Directory TRX also matched. The archive was named differently from the specification. Working CSV, source and verified SQL COPY_ONLY backup were recorded in `.refactor-backup/UX00-v4`. [31/31 SQL tests](../Sims.Tests/TestResults/sims-ux00-baseline.trx) |
| UX01 Navigation | VERIFIED | Administrator navigation reorganized, Administration disclosure added, Classes highlights for teaching assignments, and Import / Export uses a shared navigation partial. [31/31 SQL tests](../Sims.Tests/TestResults/sims-ux01.trx) |
| UX02–UX03 Guided setup and workspace | VERIFIED | Source checkpoint under `.refactor-backup/UX02-UX03-v4`. The guided workflow test covers save exit, class and roster validation, explicit selection, duplicate rejection, schedule return, direct access and read-only progress. Browser smoke confirmed the full workflow. |
| UX04 Dashboard and portals | VERIFIED for checks run | Term-scoped Needs Attention, contextual links, Faculty and Student pages, and scoped pending results. Source checkpoint under `.refactor-backup/UX04-v4`. The regression suite validates result scope and role permissions. |
| UX05 Release verification | PARTIALLY VERIFIED | Debug and Release built with zero warnings and errors. All 32 tests passed with SQL Server and HTTPS. Publish from a separate clean source directory passed and omitted operational CSV files. Old acceptance evidence remains below for reference. [Final TRX](../Sims.Tests/TestResults/sims-ux05-final.trx) |

### Browser checks

| Scenario | Actual result | Status |
|---|---|---|
| Create, exit and resume | Created and exited after Class Information in the isolated demo. Continue Setup opened Add Students. Selected two eligible students and saved them. | PASS |
| Subject and schedule setup | Selected three subjects and assigned teachers using the separate dropdowns. Created one lesson per subject using the prefilled form. Each save returned to Arrange Timetable. Workspace showed 2 students, 3 subjects, 3 teachers, 3 scheduled subjects and Setup complete. | PASS |
| Navigation and role scope | Administration opened on Import / Export, and its active state remained on Export Data. Faculty opened Student Results for assigned work. Student opened personal course schedules and their own result. | PASS |
| Responsive and keyboard checks | Workspace was inspected at 1440, 1024, 768 and 390 px. Workspace tabs initially overflowed at 390 px, then wrapped after the CSS fix. The final 390 px Overview and Timetable fit the viewport. Escape returned mobile sidebar focus to Toggle navigation. | PASS for checked pages |
| Formal UAT and external usability | A complete FR04 manual rerun, screen-reader walkthrough and sessions with 3–5 new users remain pending. The browser smoke and automated suite provide separate evidence. | NOT RUN as complete acceptance scenarios |

### Data and security

The seeded demo had 3 programs, 60 students, 9 courses, 2 terms, 3 classes, 60 memberships, 9 assignments, 18 meetings and 60 results before the browser scenario. Its integrity check reported zero errors and warnings. The extra browser class was created in the separate UX 4.0 test environment. Verification of the working CSV and Identity pairing reported zero errors and one warning for the supported `programs.csv` legacy header. All nine working CSV checksums matched UX00.

The SQL-backed tests cover object and role scope, tampered setup inputs, rejected return contexts, anti-forgery, account status and session revocation. The NuGet audit reported no vulnerable direct or transitive dependencies from its configured sources.

### Performance on local HTTPS and SQL Server

One warm-up and five measured sequential runs per dataset. The new queries used one test class with an empty roster and the stated volume of student profiles. At 100,000 profiles, the highest observed time across all measured operations was 1,282.2 ms for duplicate detection. Full measurements are in the [final TRX](../Sims.Tests/TestResults/sims-ux05-final.trx).

| Student profiles | Query | Min ms | Avg ms | Median ms | Max ms |
|---:|---|---:|---:|---:|---:|
| 1,000 | Dashboard work | 22.6 | 26.2 | 25.8 | 29.1 |
| 1,000 | Class directory | 5.3 | 7.5 | 7.3 | 9.7 |
| 10,000 | Dashboard work | 76.5 | 87.7 | 82.9 | 107.3 |
| 10,000 | Class directory | 4.9 | 5.7 | 5.2 | 7.8 |
| 100,000 | Dashboard work | 642.3 | 713.7 | 715.0 | 778.3 |
| 100,000 | Class directory | 3.8 | 4.1 | 4.1 | 4.5 |
| 100,000 | Student Picker | 302.3 | 360.6 | 356.8 | 417.9 |

### Acceptance status

**PARTIALLY VERIFIED.** Build, publish, regression tests, integrity, local performance and the core browser workflow are verified. Formal UAT, screen-reader evaluation and the novice-user study are required before Final Acceptance and code freeze.

## Final Refinement 3.0 · 4 December 2026

| Check | Actual result | Status and evidence |
|---|---|---|
| FR00 baseline | Restore and Debug/Release builds succeeded. All 26 tests ran with the dedicated SQL Server Express test database. Source and nine CSV files were copied and checksummed. SQL validated its COPY_ONLY backup and recorded the Identity schema and counts. | PASS · [TRX](../Sims.Tests/TestResults/sims-final-refinement-baseline.trx) |
| FR01 regression | 26 passed, none skipped. The suite exercises the shared lock across store instances and preserves the legacy migration ID and retry assertions. | PASS · [TRX](../Sims.Tests/TestResults/sims-fr01.trx) |
| Final build and automated tests | Debug and Release each finished with zero warnings and errors. 30 passed, zero failed and zero skipped, including SQL/HTTPS, Faculty assignment concurrency, form tampering and read-only integrity checks. | PASS · [TRX](../Sims.Tests/TestResults/sims-final-acceptance.trx) |
| Clean source and publish | Restored and built from a separate source directory, published without operating CSV files and reran the SQL-backed suite against the isolated test database. The publish verified against the isolated demo. | PASS · 30 passed, zero failed or skipped. [TRX](../Sims.Tests/TestResults/sims-clean-source-verification.trx) |
| Working data | Verified nine CSV files and SQL Identity. Zero errors and one warning for the supported `Code,Name` program header. All nine CSV SHA-256 hashes matched their FR00 values. | PASS with compatibility warning |
| Isolated demo | Seeded the demo twice. The CSV hashes matched after both runs. Verification reported 3 programs, 60 students, 9 courses, 2 terms, 3 classes, 60 memberships, 9 sections, 18 meetings, 60 results and zero errors or warnings. | PASS · published `seed-demo` and `verify-academic-data` logs |
| Security | NuGet reported no vulnerable direct or transitive packages from the configured sources. The full suite exercised HTTPS, anti-forgery, lockout, invalid redirects, role and object-level authorization, activation and session revocation. The publish output excluded the operating CSV directory. | PASS for checks run |

### Performance

One warm-up and five measured sequential requests per operation and dataset size. Import starts with the same empty student file each time. The duplicate preview deliberately runs against a populated store. Requests use loopback HTTPS, SQL Server Express and .NET 10.0.403. The worst measured request at 100,000 students was duplicate detection at 1,631 ms, below the 5-second local target. The historical single-run results below use a different sampling method. The measurement covers local data processing and does not measure concurrent production traffic.

| Students | Operation | Min ms | Avg ms | Median ms | Max ms |
|---:|---|---:|---:|---:|---:|
| 1,000 | Validate | 25.8 | 28.4 | 27.0 | 35.9 |
| 1,000 | Import | 10.8 | 11.4 | 11.3 | 11.9 |
| 1,000 | Search and filter | 18.9 | 30.2 | 32.9 | 33.5 |
| 1,000 | Pagination | 10.3 | 11.3 | 11.5 | 11.8 |
| 1,000 | Picker | 9.3 | 10.5 | 10.4 | 12.2 |
| 1,000 | Export | 9.9 | 10.8 | 10.7 | 12.2 |
| 1,000 | Duplicates | 32.3 | 36.0 | 34.7 | 41.0 |
| 10,000 | Validate | 138.4 | 146.7 | 144.8 | 157.4 |
| 10,000 | Import | 20.2 | 21.7 | 21.8 | 22.9 |
| 10,000 | Search and filter | 59.1 | 70.7 | 61.1 | 100.4 |
| 10,000 | Pagination | 43.1 | 46.2 | 45.3 | 50.1 |
| 10,000 | Picker | 40.0 | 43.0 | 41.4 | 48.9 |
| 10,000 | Export | 53.2 | 56.4 | 55.1 | 60.9 |
| 10,000 | Duplicates | 198.0 | 210.5 | 216.4 | 219.6 |
| 100,000 | Validate | 751.9 | 857.4 | 793.7 | 1,065.2 |
| 100,000 | Import | 100.6 | 116.5 | 104.8 | 162.9 |
| 100,000 | Search and filter | 361.0 | 393.7 | 400.5 | 414.9 |
| 100,000 | Pagination | 342.6 | 372.2 | 371.9 | 413.5 |
| 100,000 | Picker | 353.0 | 383.0 | 376.5 | 419.8 |
| 100,000 | Export | 481.8 | 518.7 | 506.5 | 564.5 |
| 100,000 | Duplicates | 1,318.5 | 1,404.8 | 1,352.3 | 1,631.0 |

### Published browser smoke and manual acceptance

The precondition for these checks was the seeded, isolated SQL/CSV demo with the Release publish over trusted localhost HTTPS. The automated evidence uses the dedicated test database and synthetic temporary CSV directories.

| Test IDs | Steps and expected result | Actual result and evidence | Status |
|---|---|---|---|
| ADM-UAT01–02, FAC-UAT01–03, STU-UAT01–03 | Sign in as each role and inspect dashboard and menu. | Browser showed the corresponding role and 12, 5 and 6 business links. Administrator links opened their intended pages and updated the active item. | PASS |
| ADM-UAT16–17, ADM-UAT19 | Open Create Schedule independently, choose the demo term, class and section, try an overlapping slot, then review Week/Month. | Browser showed three course choices, populated Programming and Demo Faculty 01, rejected the overlap, kept 08:00 and displayed the month view. SQL integration verified successful creation. | PASS for checks performed |
| ADM-UAT11–12, UI-UAT08–09 | Open the class form, search for eligible students and try multi-selection. | Browser selected the 20 visible IT students for the next term and cleared all 20. Creation and large-picker behavior are in the automated suite. | PASS for selection and clearing |
| FAC-UAT04–08, STU-UAT04–08, STU-UAT11 | Open the role's class, student or course, timetable, academic record and profile pages. Request Create Schedule as Student. | Browser opened each corresponding page, showed the assigned Faculty result section and the student's own Pass result, and denied the Create Schedule request. | PASS for pages checked |
| ADM-UAT23, FAC-UAT13, STU-UAT12 | Sign out between roles and check the sign-in screen. | Returned to Sign in for role switches and at the end. Account Settings state changes are covered by the automated suite. | PASS for logout |
| UI-UAT01–05, UI-UAT07, UI-UAT10, UI-UAT14–16 | Resize the Create Schedule form, switch desktop sidebar state by keyboard and dismiss mobile navigation with Escape. | Create Schedule fit at 1440, 1024, 768 and 390 px. Desktop state survived reload. Escape returned focus to Toggle navigation with a solid outline. Browser exposed labels and live validation. | PASS for pages and controls checked |
| UI-UAT13 | Open the Remove Meeting confirmation and cancel using Enter. | Focus landed on Cancel and returned to Remove. | PASS |
| UI-UAT17 | Measure selected navigation and form text against its background. | The page description measured 4.48:1, then 5.12:1 after correcting the muted text color. Sampled form and navigation text measured between 7.78:1 and 16.27:1. [W3C WCAG 2.2 SC 1.4.3](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html) | PASS for sampled text |
| ADM-UAT03–10, ADM-UAT13–15, ADM-UAT18, ADM-UAT20–22, FAC-UAT09–12, STU-UAT09–10, UI-UAT06, UI-UAT11–12 | Exercise the complete mutation, data-scope and navigation scenario matrix in the browser. | Automated and historical coverage exist. These checks still need a dedicated manual run for formal acceptance. | NOT RUN as complete manual scenarios |
| UI-UAT18 | Walk through key workflows with a screen reader. | Visible focus and accessible names were inspected in the browser. The screen reader walkthrough remains open. | NOT RUN |

The release evidence supports the implementation, automated tests and browser smoke. **Formal Final Acceptance and code freeze remain pending the outstanding manual UAT and accessibility scenarios.**

## Historical RF01–RF06 evidence

## Scope and test plan

The baseline was run before source edits in the checked-out project. The available source archive is named `SIMS.0.zip`. Its scheduling model, CSV repository, sections controller and web test source matched the workspace by SHA-256 at the checkpoint. The specification names the reference archive `SIMS.0(1).zip`. The 12 student records found in the working data were treated as the migration source.

Run the SQL-backed integration suite against `SimsIdentity_Test` using the [README](../README.md#automated-tests). The suite initializes test roles and uses generated accounts, temporary CSV stores, and a loopback HTTPS host. Do not point the tests at the working database. Run the published application against the [isolated demo environment](refactor-operations.md#run-an-isolated-demo) for browser UAT. Assess keyboard use, accessible names, contrast and responsive behavior separately.

| Evidence | Observed result |
|---|---|
| Baseline | 21 passed, 0 failed, 0 skipped. [TRX](../Sims.Tests/TestResults/sims-refactor-baseline.trx) |
| Refactor | 26 passed, 0 failed, 0 skipped. [TRX](../Sims.Tests/TestResults/sims-refactor-final.trx) |
| Builds and publish | Debug and Release built. Release publish completed and the working data directory was absent from the published output. |
| Working CSV migration | Twelve students, two terms, one course, one section, one student membership and one meeting remain available. Section ID was retained. Student, meeting and result files matched their checkpoint SHA-256 hashes. No unmatched course assignments were reported for these inputs. |
| Migration regressions | Tests cover preserving historical Section, Meeting and Result IDs, rejecting ambiguous rosters, and retrying an interrupted migration. |
| Core workflow | Tests cover class eligibility, protected deletion, subject matching, same-class and across-term conflicts, role scope, protected results, secure session handling and CSV import/export. |
| Demo | Seeder completed twice against `SimsIdentity_Demo_RF06`. The generated dataset contains 3 programs, 60 students, 9 courses, 2 terms, 3 classes, 60 memberships, 9 sections, 18 meetings and 60 results. Read-only SQL checks matched all faculty and student references and confirmed 1 Administrator, 6 Faculty and 6 Student accounts. |

## Performance evidence

Windows build 26200, Intel Core i7-12700H, 20 logical processors, .NET SDK 10.0.403, local SQL Server Express and sequential loopback HTTPS requests. Results are wall-clock milliseconds. POST measurements include form-token retrieval. Search and pagination include program and status filters. Picker search is included in the current run. The local target is under 5 seconds per operation. This is one sequential run per dataset size.

| Students | Validate | Import | Search and filter | Pagination | Picker search | Export | Detect duplicates |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1,000 | 67 | 23 | 41 | 15 | 31 | 23 | 36 |
| 10,000 | 180 | 48 | 71 | 46 | 52 | 83 | 172 |
| 100,000 | 1,401 | 129 | 388 | 375 | 373 | 611 | 1,821 |

## Browser evidence and remaining acceptance

| Requested UAT area | Evidence observed |
|---|---|
| UAT01, UAT02, UAT16 | Signed in as Administrator, Faculty and Student on the published build. Counted 12, 5 and 6 business links respectively. Signed out between roles. |
| UAT07, UAT08, UAT17 | Opened IT2601, verified its three distinct course sections, then used the keyboard to select SEEDIT01 in the creation picker for a different term. Creation and dependency checks were exercised by HTTP integration tests. |
| UAT10, UAT11, UAT12, UAT13, UAT15 | Verified the Faculty results directory exposed the assigned IT section only, the assigned roster contained SEEDIT01, and the Student class and result pages displayed personal data without the roster of other students. HTTP tests cover direct requests outside the user's scope and personal timetable entries. |
| UAT03–UAT06, UAT09, UAT14 | Covered by integration or repository tests. The entire manual checklist has yet to be rerun. |
| UAT18 | Keyboard operation of the picker was checked. A full screen-reader, contrast and responsive review is pending. |
| UAT19, UAT20 | Seeder ran twice in the isolated demo database. Browser smoke exercised a published build with a separate synthetic dataset. The final publish was also verified to exclude operational CSV data. |

At the RF01–RF06 checkpoint, manual UAT, comprehensive accessibility testing and separation of the shared CSV implementation were still pending. See the Final Refinement results above for the current status.

