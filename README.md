# Course Waitlist — enrollment, drop and FIFO promotion for one offering

A small C# (.NET 11) service slice for the "Focused AI-Assisted Engineering Assessment: Course Waitlist".
No starter project was supplied, so this uses the allowed fallback: a library with an in-memory store,
plus a tiny console demo. There is no frontend, catalog, database, payments or identity integration.

## Layout

```
src/CourseWaitlist/        library: EnrollmentService, CourseOffering, IStudentRecords, result types
src/CourseWaitlist.Demo/   scripted console walk-through
tests/CourseWaitlist.Tests xUnit tests (incl. concurrency)
docs/DESIGN.md             design specification (boundary, invariants, policy, concurrency, tradeoffs)
docs/AI_USE_RECORD.md      prompts, accept/edit/reject decisions, verification evidence
docs/LIMITATIONS.md        limitations and follow-up risks
```

## Prerequisites

.NET 11 SDK (`dotnet --version` should print 11.x). The first build restores NuGet packages (xunit), so it needs internet access.

## Run the tests

```bash
dotnet test
```

(from the repository root; `dotnet test CourseWaitlist.sln` is equivalent)

## Run the demo

```bash
dotnet run --project src/CourseWaitlist.Demo
```

## Minimal usage

```csharp
var records  = new InMemoryStudentRecords();
records.SetCompleted("ana", "CS101");
var offering = new CourseOffering("CS201", capacity: 1, prerequisites: new[] { "CS101" });
var service  = new EnrollmentService(offering, records);

EnrollResult e = service.Enroll("ana");   // Status: Enrolled | Waitlisted | AlreadyEnrolled | AlreadyWaitlisted | PrerequisiteNotMet | InvalidRequest
DropResult   d = service.Drop("ana");     // Status: Dropped | UnknownLearner | AlreadyDropped | OnWaitlist | InvalidRequest; d.PromotedLearnerIds lists promotions
```

## Key assumptions (full detail in docs/DESIGN.md)

* Eligible = the learner has completed **all** of the offering's prerequisite courses.
* An ineligible learner can neither enroll nor join the waitlist.
* If a waitlisted learner later becomes ineligible, promotion **skips them but they keep their place**; the earliest eligible learner behind them gets the seat.
* Learner ids are trimmed and compared case-insensitively.
