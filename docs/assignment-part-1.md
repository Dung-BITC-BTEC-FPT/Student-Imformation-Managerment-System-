# Assignment Part 1 working report

> Historical baseline. The RF01–RF06 refactored workflow uses a Class roster for multiple sections, separate scheduling screens, and independent faculty and student views. Use the [refactoring specification](refactoring-specification.md), [updated design](design.md), and [current test evidence](verification.md) for the current system.

## Design objectives

SIMS combines administrative management of students and courses with restricted academic views for faculty and students. The application stores academic data in CSV and authenticates users through SQL Server Identity. The agreed boundary places academic programs, courses, timetable, accounts, academic records, and CSV exchange into six modules. Traceability, the actor use cases, the class diagram, the package diagram, and the schema are in [design.md](design.md).

## Object-oriented and SOLID design

Encapsulation groups storage details in `CsvTable<T>` and guards changes through the repository so callers cannot create an assignment directly by editing a list. Abstraction appears in the academic interfaces for records, scheduling, and results. Polymorphism allows the presentation layer to depend on those contracts while dependency injection selects the CSV implementation. Identity uses inheritance to extend the framework user object with application-specific fields. The persisted domain uses associations between records. A meeting's dependence on its section supports a composition relationship. Programs, students, and courses retain their own identity when assignments change.

The single responsibility principle separates MVC routing and presentation, file encoding, academic rules, and account provisioning. The open/closed principle is supported by small contracts and table mappings, so a new table can use the existing encoding behavior. Several administrative workflows still pass through one CSV repository implementation to keep mutations under the same lock. Splitting it into multiple writers without a shared locking contract would undermine consistency. Implementations of the academic interfaces must preserve uniqueness, filtering, and error behavior for substitutability. Interface segregation gives a result-entry controller a result contract without exposing CSV-import operations to its result dependency. Dependency inversion lets controllers use those contracts and leaves storage selection at the composition root. The MVC layering follows the framework separation between views, models, and controllers (Microsoft, n.d.-a).

Meaningful identifiers such as `RemoveCourseAssignment` identify the business operation. The repository rejects removal when a dependent section or result requires the link. Shared pagination exposes bounded pages to the interface. Large CSV imports build sets for existing student IDs and active programs. Each incoming row can then check those sets directly, so validation does not re-scan the complete source for every row. Comparing normalized IDs case-insensitively gives imports and interactive registration consistent duplicate behavior. Streaming exports read rows sequentially and encode cells as they are written.

## Design patterns

MVC provides the presentation structure and the Repository pattern provides a storage boundary. Dependency injection creates controller dependencies and selects the repository implementation. The CSV exchange adapter converts framework upload and response streams into input records and portable CSV data. The table constructor receives decoding and encoding functions appropriate for each record type. These delegated conversions are small strategies. A general-purpose factory or broader inheritance hierarchy would add complexity to the existing composition root. A factory is useful when the system must choose among interchangeable constructions at runtime. A structural adapter is useful when an existing interface must be integrated without spreading its conventions into callers. A behavioral strategy is useful when a selectable business or encoding algorithm should evolve independently.

## Testing design

Repository tests should cover validation, decoding legacy headers, uniqueness, atomic writes under collaboration, timetable conflicts, and preservation of existing links. HTTPS integration tests should run SQL Identity and CSV together with synthetic users. Role tests should use direct requests as well as navigation and should cover scope by object ID. Key account scenarios include first-login password change, an administrator reset, invalidation of an old session, and deactivation. Import tests should cover invalid rows, duplicates, retries, and a preview that belongs to another user. The performance test should measure preview validation, confirmation, search, filtered pagination, and streamed export against three dataset sizes. Detailed scenarios and separation of automated verification from user acceptance testing are in [verification.md](verification.md).

## Evaluation

CSV is useful for portable coursework and makes file formats inspectable. A single write lock and replacement file reduce interrupted-write risk, but a write rewrites the destination and deep pages can scan preceding rows. SQL Server provides unique identity indexes and transactions for account management. There is no shared transaction across CSV and SQL. One operating host, backup coordination, and explicit verification of linked identifiers are appropriate for this design. The design trade-off supports educational clarity and measured local performance while keeping the storage boundaries available for future work.

## References

- Microsoft (n.d.-a), *Overview of ASP.NET Core MVC*. [Microsoft Learn](https://learn.microsoft.com/en-gb/aspnet/core/mvc/overview?view=aspnetcore-10.0)
- Microsoft (n.d.-b), *Common web application architectures*. [Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/standard/modern-web-apps-azure-architecture/common-web-application-architectures)


## Refactoring evidence for Unit 20

Final Refinement separates the CSV implementations by catalog, term, class, section, schedule and result. They share table mappings and a single write coordinator for related CSV writes. This improves cohesion and makes controller dependencies more explicit. Cross-file operations still require shared lookups, file coordination and a recovery journal. The diagrams and table schema in [design](design.md) describe the resulting application.

The Class model changes responsibility and ownership. StudentClass has many ClassEnrollment and Section records. A Faculty assignment belongs to one section while a roster belongs to the class. The resulting invariants can be tested without rendering Razor. Term and timetable controllers have different reasons to change. The timetable uses a separate conflict validator and the result service owns result persistence. A shared storage lock remains necessary because several operations protect relationships across CSV tables. The [current design](design.md) shows the updated use cases, class relationships and package boundaries.
