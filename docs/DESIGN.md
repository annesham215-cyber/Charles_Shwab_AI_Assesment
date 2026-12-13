# Design Specification — Course Waitlist slice

## 1. Service boundary
One class, `EnrollmentService`, owns the state of **one** course offering: who is enrolled and who is waiting.
Inputs are learner ids (strings). Everything else is out of scope: catalog, multiple offerings/terms, identity,
persistence, UI, payments.

External dependency (the only one): `IStudentRecords.GetCompletedCourses(learnerId)`, a read-only source of
completed courses used for prerequisite checks. An in-memory implementation is provided.

## 2. Data and API design

State (private, guarded by one lock):

| Field | Type | Purpose |
|---|---|---|
| `_enrolled` | `HashSet<string>` (case-insensitive) | seats in use |
| `_waitlist` | `List<string>` | FIFO queue; index 0 is the front |
| `_dropped` | `HashSet<string>` (case-insensitive) | learners who dropped and have not returned; only used to tell a repeated drop from an unknown learner |

API (all return structured results, none throw for expected business failures):

| Method | Result statuses |
|---|---|
| `Enroll(id)` | `Enrolled`, `Waitlisted` (+position), `AlreadyEnrolled`, `AlreadyWaitlisted` (+position), `PrerequisiteNotMet`, `InvalidRequest` |
| `Drop(id)` | `Dropped` (+`PromotedLearnerIds`), `UnknownLearner`, `AlreadyDropped`, `OnWaitlist`, `InvalidRequest` |
| `GetSnapshot()` | consistent copy of capacity, enrolled (sorted), waitlist (FIFO) |

Constructor/argument errors (capacity < 1, missing course id) throw, since they are programmer errors, not requests.

## 3. Assumptions and policy
* **Prerequisite rule:** eligible means *all* listed prerequisite course codes are in the learner's completed set. An offering with no prerequisites accepts everyone. Unknown learners have no completed courses.
* **Join-time check:** an ineligible learner is rejected (`PrerequisiteNotMet`); they never enter the enrolled set or the waitlist.
* **Ineligible learner at the front of the queue = SKIP BUT RETAIN POSITION.** Eligibility is re-evaluated at promotion time (records can change while someone waits). An ineligible waiter is skipped, **not removed**, and keeps their original place; the earliest eligible waiter behind them is promoted. If they become eligible again they are promoted ahead of anyone who joined after them. This single policy is applied in every code path (`Drop` and the lazy fill in `Enroll`).
* **Identity of a learner:** ids are trimmed; comparison is case-insensitive (`"Ana"` and `" ana "` are the same learner).
* **Drop outcomes are explicit.** `Drop` checks four cases in this order, and every case except the first is a pure no-op (no state change, no promotion, no exception):
  1. **Enrolled** -> `Dropped`: seat released, then promotion runs.
  2. **On the waitlist** -> `OnWaitlist`: a waiting learner holds no seat, so there is nothing to drop (leaving the waitlist is out of scope).
  3. **Previously dropped and not back since** -> `AlreadyDropped` (repeated drop).
  4. **Anything else** -> `UnknownLearner`: never held a seat or waitlist place in this offering (never seen, or only ever rejected, e.g. for prerequisites).
  A blank or null id is `InvalidRequest`. Re-enrolling or re-joining the waitlist clears the "dropped" mark, so a later drop is `Dropped` again.

## 4. Invariants
Hold whenever the lock is not held; checked by `TestSupport.AssertInvariants` in the tests.

* **I1** `enrolled.Count <= Capacity`
* **I2** no learner appears twice in `enrolled` or twice in `waitlist`
* **I3** no learner is in both `enrolled` and `waitlist`
* **I4** the waitlist keeps join order; skipping never reorders it
* **I5** nobody is enrolled or newly waitlisted without meeting the prerequisites at that moment
* **I6** a learner marked dropped is in neither `enrolled` nor `waitlist`

## 5. Waitlist promotion rule
`PromoteWhileSeatsAvailable()`: while a seat is free, scan the waitlist from the front; the first eligible
learner is removed from the queue and added to `enrolled`; ineligible learners are passed over and left in place.
It runs (a) inside `Drop` after the seat is released, and (b) at the start of `Enroll` when a seat is free,
so a newcomer can never take a seat ahead of a waiting learner who has become eligible (FIFO fairness).
A `Drop` normally promotes 0 or 1 learner; the result carries a list because stale skipped learners can
make more than one seat fillable.

## 6. Concurrency and persistence
* **Persistence:** in-memory only (permitted by the assessment). State is lost on restart.
* **Concurrency:** one private lock around every public operation. Check-then-act steps (capacity check + add;
  remove + promote) are therefore atomic, so over-enrollment, duplicate records and double promotion cannot occur
  across threads. Reads use `GetSnapshot()` under the same lock.
* **Failure safety:** promotion first computes the whole plan (which waiting learners get the free seats) and only then mutates state. If `IStudentRecords` throws while the plan is being computed, nobody is partially promoted: the waitlist is untouched, the structures stay consistent, the drop stands, and the free seats are filled by the next `Enroll`/`Drop` (covered by two tests).
* `IStudentRecords` is called while the lock is held, so it must be fast and must not call back into the service.

## 7. Tradeoffs
* A single coarse lock is simple and obviously correct for one offering; it would not scale to many offerings
  unless each offering has its own service instance (which this design allows).
* Re-checking eligibility at promotion adds a records lookup per waiting learner scanned (O(n) worst case),
  chosen over a snapshot at join time because it gives the retain/skip policy real meaning.
* Result objects instead of exceptions keep invalid and duplicate requests cheap and easy to assert on.
