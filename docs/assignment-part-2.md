# Assignment Part 2 working report

> Historical baseline. The RF01–RF06 refactored workflow uses a Class roster for multiple sections, separate scheduling screens, and independent faculty and student views. Use the [refactoring specification](refactoring-specification.md), [updated design](design.md), and [current test evidence](verification.md) for the current system.

## Implementation

The SIMS web application uses C#, ASP.NET Core MVC, Razor Views, SQL Server and CSV. Administrators manage student registrations and profiles, academic programs and course offerings, term dates and section rosters, account creation and account state, and CSV batches. Users sign in through Identity. Faculty access their own timetable and assigned class roster and may save the current Pass or Fail result for an enrolled student. A student retrieves their own profile, assignments, timetable, and published results from the linked SQL Identity account. The interface follows the established English Midnight Amber design.

The system preserves historical course and class references. A change of academic program can invalidate existing assignments, so this change is checked by the repository. A student with a saved result cannot be removed from the corresponding section. The timetable supports weekly meetings, excludes room, teacher, and student conflicts on overlapping dates, and allows adjacent slots. The public sign-in page has a password visibility control. Operators can provision and reset Student or Faculty credentials without putting temporary passwords in logs or database plaintext.

## Test methods

Repository tests isolate the file directory and exercise business rules independently of the web application. They are useful for identifying the first failing invariant and give fast coverage for backward-compatible CSV schemas and schedule conflicts. Mocking the filesystem would avoid I/O, but would miss CSV escaping and file replacement behavior. The suite therefore uses generated temporary data and the actual parser and writer.

Integration tests start the application through Kestrel over HTTPS and use a dedicated SQL Server database. They exercise role checks, model binding, antiforgery, cookies, password changes, the file repository, and both import steps. These tests catch discrepancies between the browser-facing route and the underlying service. They take longer than repository tests and require SQL Server configuration. A dedicated schema and fixture-managed synthetic users reduce cross-test contamination. Microsoft describes integration tests as verification of multiple application components together (Microsoft, n.d.).

Access-control tests submit direct URLs and HTTP requests. Changing a client-supplied student identifier does not change which account-owned dataset is shown. The faculty result route checks ownership of the section and enrollment before writing. Account tests verify that a temporary password gates business pages and that a previous session is rejected after an administrative reset or deactivation. Import tests check preview and confirmation, invalid rows, duplicate records, safe spreadsheet export, and restrictions on data exports. The export treats formula-like fields as text to mitigate spreadsheet formula execution (OWASP, n.d.).

## Developer and vendor test tools

Developer-written tests describe expected workflows and project-specific invariants. xUnit, the .NET test runner, Kestrel, and the SQL provider supply the execution environment. They discover tests, execute assertions, host HTTP requests and record TRX evidence. The tooling cannot infer the university's rules about student assignments, room overlap or faculty visibility. The project code supplies those rules and the assertions. In return, using established tools avoids writing custom TLS, execution, assertion, and reporting infrastructure. Tool-provided results are still tied to the fixture and the cases the project defines.

## Evaluation

The separation between contracts, repositories and controllers made it practical to add results independently of course editing. The same repository lock protects course, enrollment and result invariants during updates. Account provisioning and CSV imports share the preview and validation pattern, while choosing storage-specific commit behavior. Clean naming and consistent validation messages help identify implementation responsibilities and test scenarios. A drawback is that CSV scans can remain linear and the in-memory preview is restricted to the current process. The SQL portion uses actual Identity rather than duplicating password management, at the cost of a database dependency for full integration tests.

Automation gives repeatable evidence for specified conditions, including CSV processing at 1,000, 10,000 and 100,000 records. Machine and runtime details and the measured operation times are listed in [verification.md](verification.md). Manual UAT additionally checks whether a user can understand navigation, trust labels and recover from a mistake. A performance run is a local measurement and does not establish concurrency capacity or production service levels.

## References

- Microsoft (n.d.), *Integration tests in ASP.NET Core*. [Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?pivots=xunit&view=aspnetcore-10.0)
- OWASP Foundation (n.d.), *CSV injection*. [OWASP](https://community.owasp.org/attacks/CSV_Injection)


## Refactoring evidence for Unit 20

Final Refinement gives administrators a direct Create Schedule path and checks the Term–Class–Section relationship on the server. The integrity command verifies CSV and SQL references in a read-only run. The tests exercise duplicate records, orphan references and timetable conflicts. The performance suite checks counts and output before recording minimum, average, median and maximum. The [verification report](verification.md) records browser checks separately from automated tests.

The updated suite keeps baseline account, CSV and authorization tests while exercising the Class-based workflow through HTTPS and SQL Server. Repository and migration tests verify a historical record retains its IDs, an ambiguous migration stops before activation, and interrupted writes can be retried. Web tests verify a shared roster, Faculty scope and Student isolation. The [verification report](verification.md) compares the new local measurements at 1,000, 10,000 and 100,000 records and describes the remaining manual UAT.
