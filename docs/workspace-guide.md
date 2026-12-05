# SIMS 5.0 workspace guide

## Campus 2026 update

- **Dashboard** shows a role-specific welcome and charts from academic records. The semester selector stays in the welcome panel.
- **Classes** has separate entries for Class List, Create Class, Assign Students and Teaching Assignments. To enroll students, open Assign Students, choose a class and effective semester, then select eligible students.
- **Scheduling** separates the recurring Schedule List and Create Schedule from the monthly Timetable. Administrators and assigned faculty can open attendance from the calendar or the Attendance page.
- **Attendance** records Present, Late, Absent or Excused for every student on one teaching date. Faculty can access only assigned lessons. Students open My Attendance for their own recorded statuses. Saved attendance protects its historical schedule and class enrollment.
- **Assessment** separates assignment lists, assignment creation for faculty, submission grading and the gradebook. **Administration** has separate links for account creation, account listing, import and export.

The 2026 setup uses ten persistent classes with ten students per class. Within each program, the two tracks cover different groups of nine courses, spread across the three semesters. Each course has one weekly two-hour lesson. The morning periods are 07:15–09:15 and 09:25–11:25 in campus local time.

## Sitemap

| Role | Navigation |
|---|---|
| Administrator | Workspace → Dashboard. People → Students, Faculty. Academic Management → Academic Programs, Course Catalog, Academic Semesters, Classes, Timetable, Academic Records. Assessment → Assignments, Assignment Grades. Administration → User Accounts, Import / Export. |
| Faculty | Teaching → My Classes, My Students, My Timetable. Assessment → Assignments, Submissions, Assignment Grades. Open Course Results from an assigned class. |
| Student | My Learning → My Class, My Courses, My Timetable. Assessment → My Assignments, My Grades, Course Results. Personal → My Profile. |

Administrators open **Teaching Assignments** from **Classes**. Open a Student or Faculty profile to create its linked account, or search for an unlinked profile from **Create Account**. Faculty and student directories have CSV actions. **User Accounts → Import Accounts** provisions batches.

## Class setup

```mermaid
flowchart LR
    Dashboard["Dashboard or Term Details"] --> Info["Class Information"]
    Info --> Roster["Add Students"]
    Roster --> Subjects["Subjects & Teachers"]
    Subjects --> Timetable["Arrange Timetable"]
    Timetable --> Workspace["Class Workspace"]
    Workspace --> Resume["Continue Setup"]
    Resume --> Roster
    Resume --> Subjects
    Resume --> Timetable
```

Save class information first. Select eligible students in the next step, then check each subject you intend to organize and select its teacher. Arrange one or more weekly lessons per subject. **Save & Exit**, **Add Later**, **Assign Later** and **Complete Later** preserve what has already been saved. Open the class from its directory to continue.

The workspace has **Overview**, **Students**, **Subjects & Teachers**, **Timetable** and **Assignments & Results**. Switch the working semester above the tabs to plan a later term for the same class. Open **Transfer Student** in the roster to choose a destination class and effective semester. The earlier semester retains its roster. **Class Settings** provides class editing, completion and conditional deletion.

## Dashboard and portals

Choose an academic term to see pending work for that term. **Students without a class** includes active students from programs that have a class in the selected current or upcoming term. Opening that link filters the actual student directory. The data model has no separate intended-term field on student profiles.

Faculty create a draft from **Assignments** or an assigned subject, attach an optional brief, set the deadline in UTC+7 and publish. A student in the relevant roster can open the brief and submit PDF or DOCX. While the submission is ungraded and before the deadline, the student can upload a replacement. Faculty review the file and save a score and feedback from **Submissions**. Faculty and administrators provide a reason when changing a recorded grade.

Students open the assignment for feedback, the submitted file and its version. **My Grades** lists scored assignments. **Course Results** remains the Pass/Fail view.

## Verification and recovery

The source checkpoint, CSV hashes and SQL backup validation are in `.refactor-backup/AL00-v5`. Restore source, academic files and Identity from matching checkpoints if recovery is required. [Operations](refactor-operations.md) · [Verification](verification.md)
