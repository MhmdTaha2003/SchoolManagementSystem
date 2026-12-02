# Domain Design v1.0

Implementation of the Domain layer in `src/SchoolManagement.Domain`. Conventions are in [AGENTS.md](../AGENTS.md).

## Deviations from the written specification
| Spec | Implemented | Why |
|------|-------------|-----|
| `UserId` / `*ByUserId` as `string` | `Guid` | Approved decision in `docs/Project-Status/status.md`: `ApplicationUser : IdentityUser<Guid>`. |
| Custom `DayOfWeek` enum | `System.DayOfWeek` | A same-named enum is ambiguous with `System.DayOfWeek` under implicit usings. Same values. |
| `Role` (nullable) enum | `UserRole { Admin, Teacher, Student }` in `Common` | Spec names the field but not the type. |
| `RelatedEntityType` | `string?` (max 100) | No enum was specified; must be set together with `RelatedEntityId`. |
| Timestamps | `DateTimeOffset` supplied by the caller | Keeps Domain free of clock access. |

## Aggregates and relationships
Navigation exists only inside an aggregate; everything else is an Id reference.

| Module | Aggregate roots (children) | References by Id |
|--------|---------------------------|------------------|
| Academic | `AcademicYear` (`Semester`), `Grade`, `Section`→Grade, `Subject`, `GradeSubject`→Year/Grade/Subject | |
| Students | `Student`, `StudentEnrollment` (`StudentTransfer`), `StudentPromotion` | Student, AcademicYear, Section, enrollments |
| Teachers | `Teacher`, `TeacherAssignment` | Teacher, Year, Section, GradeSubject |
| Attendance | `AttendanceSession` (`AttendanceRecord`) | Year, Section, StudentEnrollment, TeacherAssignment |
| Assessment | `StudentSubjectResult` | Enrollment, GradeSubject, Semester |
| Assignments | `Assignment`; `AssignmentSubmission` (`SubmissionAttempt` → `SubmissionAttachment`) | GradeSubject, Section, TeacherAssignment, Enrollment, FileAsset |
| Learning | `Unit` (`Lesson` → `LessonMaterial`) | GradeSubject, FileAsset |
| Files | `FileAsset` | |
| Scheduling | `WeeklyTimetable` (`SchoolPeriod`, `TimetableEntry`), `ExamScheduleEntry` | Year, TeacherAssignment, Semester, GradeSubject, Section |
| Communication | `Announcement` (`AnnouncementTarget`, `AnnouncementAttachment`); `Conversation` (`Message` → `MessageAttachment`) | Section, GradeSubject, Student, Teacher, FileAsset |
| Notifications | `Notification` | Recipient user |
| Website | `WebsitePage`, `NewsArticle`, `WebsiteMedia` | FileAsset, page or article |

Student grade/section is never stored on `Student`; it comes from `StudentEnrollment` (history preserved).
`TimetableEntry` has no `SectionId`; it is derived from the `TeacherAssignment`.

## Enums
`AcademicYearStatus`, `SemesterName`, `SemesterStatus` (Academic); `Gender`, `EnrollmentStatus`, `PromotionDecision`
(Students); `TeacherAssignmentType` (Teachers); `AttendanceStatus` (Attendance); `AssignmentStatus` (Assignments);
`FileAssetStatus` (Files); `TimetableStatus` (Scheduling); `AnnouncementType`, `AnnouncementTargetType` (Communication);
`NotificationType` (Notifications); shared in `Common`: `PublicationStatus`, `UserRole`.

## Rules enforced in Domain
| Area | Rule | Where |
|------|------|-------|
| Year | Start < end; closed year read-only; activation needs both semesters; closing closes all semesters | `AcademicYear` |
| Semester | Inside the year; no overlap; First ends before Second; max two, unique names; one active semester at a time | `AcademicYear.AddSemester/RescheduleSemester/ActivateSemester` |
| Grade | Number 1–10 | `Grade.Create` |
| Enrollment | Active student, non-closed year, active section | `StudentEnrollment.Enroll` |
| Transfer | Same grade, different active section, active enrollment; section change and history entry happen in one aggregate | `StudentEnrollment.TransferToSection` |
| Promotion | Same student, different years; Promoted = grade+1, Repeated = same grade; enrollments untouched | `StudentPromotion.Decide` |
| Teacher assignment | Homeroom has no GradeSubject; subject teacher has one, of the section's grade, year taken from it | `TeacherAssignment` factories |
| Attendance | Enrollment must be active, in the session's section and year; one record per enrollment per session; optional recorder must be an active matching homeroom assignment; corrections stamp who/when | `AttendanceSession` |
| Marks | Midterm 0–30, participation 0–20, final 0–50 (total ≤ 100); enrollment, grade subject, semester agree on year and grade; changes stamp who/when | `StudentSubjectResult` |
| Assignment | Section/grade subject/teacher assignment consistent, subject-teacher owned, due date in the future | `Assignment.Create` |
| Submission | Enrollment active in the assignment's section/year; published and not past due; sequential attempt numbers; all attempts kept; needs text or file; no duplicate files | `AssignmentSubmission` |
| Learning | Contiguous display order for lessons and materials; students see only published lessons of published units | `Unit`, `Lesson` |
| File | Name/key/type/size validated; key is a relative opaque key; status lifecycle | `FileAsset` |
| Timetable | Period start < end, no overlap, unique names; edits only in Draft; assignment is an active subject assignment of the same year; no teacher/section clash in the same period+day of this timetable | `WeeklyTimetable` |
| Exam | Same year for semester and grade subject; section in the subject's grade; date inside semester; end > start | `ExamScheduleEntry` |
| Announcement | Class→sections, Subject→grade subjects, School→whole school or roles (not both); no duplicate targets; ≥1 target to publish | `Announcement` |
| Messaging | Only the conversation's student/teacher can send; read receipt not by sender; participants active | `Conversation`, `Message` |
| Notification | Only the recipient marks it read; related id/type together | `Notification` |
| Website | Media has exactly one parent, fixed at creation; slug format | `WebsiteMedia`, `WebsitePage` |

## Needs Application-layer validation
These need repositories/queries or the caller's identity, so Domain does **not** guarantee them:
- Only one Active academic year; exactly two semesters persisted per year.
- Authorisation: only Admin/homeroom teacher may create or correct attendance; only assigned teachers edit marks and
  create assignments/content/announcements; Admin is view-only for marks.
- Uniqueness checks listed below, before insert, to return friendly errors.
- Academic connection between a student and teacher before starting a conversation.
- Enrollment ordering between years (target year later than source year); one promotion per from-enrollment.
- Timetable conflicts across timetables; exam clashes for a section.
- Files referenced are `Available`, owned by the right uploader, within allowed type/size.
- Supplying the right loaded objects to factories (e.g. the section really is the enrollment's section) and the
  `knownAssignments` lookup for `WeeklyTimetable.AddEntry`.
- Audit trail: Domain stores only the latest `LastModifiedAt/By` on attendance records and marks. A full change
  history (attendance corrections, mark changes, Admin inspection of conversations) needs an audit log written by the
  Application/Infrastructure layer.

## Database constraints needed later
- Unique: `Grade.Number`; `Subject.Code`; `Section(GradeId, Name)`; `GradeSubject(AcademicYearId, GradeId, SubjectId)`;
  `Student.StudentNumber`; `Student.UserId` and `Teacher.UserId` (filtered, non-null); `Teacher.EmployeeNumber`;
  `StudentEnrollment(StudentId, AcademicYearId)`; `Semester(AcademicYearId, Name)`; `AttendanceSession(SectionId, AttendanceDate)`;
  `AttendanceRecord(AttendanceSessionId, StudentEnrollmentId)`; `StudentSubjectResult(StudentEnrollmentId, GradeSubjectId, SemesterId)`;
  `AssignmentSubmission(AssignmentId, StudentEnrollmentId)`; `SubmissionAttempt(AssignmentSubmissionId, AttemptNumber)`;
  `StudentPromotion(FromEnrollmentId)`; `Conversation(StudentId, TeacherId)`; `WebsitePage.Slug`;
  `TimetableEntry(WeeklyTimetableId, SchoolPeriodId, DayOfWeek, TeacherAssignmentId)`; `Unit(GradeSubjectId, DisplayOrder)`.
- Filtered unique: one `Active` `AcademicYear`; one active `HomeroomTeacher` assignment per `(SectionId, AcademicYearId)`;
  no duplicate `(TeacherId, AcademicYearId, SectionId, GradeSubjectId)` assignment.
- CHECK: `WebsiteMedia` exactly one of `WebsitePageId`/`NewsArticleId`; mark ranges; `Grade.Number` 1–10;
  `AnnouncementTarget` only the reference matching `TargetType`; `TeacherAssignment` GradeSubjectId null iff homeroom.
- Concurrency tokens on `AssignmentSubmission`, `AttendanceSession` and `StudentSubjectResult`.
- FKs: restrict deletes on historical data (enrollments, results, attendance, submissions).

## Design notes
- `StudentPromotion.ToEnrollmentId` is required, as specified. A promoted Grade 10 student has no next enrollment; if
  graduation must be recorded this field has to become nullable (decision needed before persistence work).
- `Conversation` holds its messages; for long conversations the Application layer may query messages separately.
- Closing an academic year closes its semesters (including never-started ones) — an interpretation, not specified.
- Timetable entries accept only subject-teacher assignments (homeroom has no subject to schedule) — an interpretation.
- Each entity has a private parameterless constructor so EF Core can materialise it; no EF types are referenced.
