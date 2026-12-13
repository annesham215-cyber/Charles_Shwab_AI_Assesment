# AI Prompt and Use Record

> Log of how AI was used to build this project, what was accepted, edited or rejected, and how it was verified.
> No credentials, secrets or personal data were used in any prompt.

## 1. Prompt log

| # | Prompt (verbatim or summarized) | AI response summary | Decision | Files / decisions informed | Verification |
|---|---|---|---|---|---|
| 1 | "Go through the requirements [assessment PDF + rubric attached], and let me know what to do." | Checklist of deliverables, a suggested policy for ineligible learners (skip but retain position), invariants to enforce, a test list, a rubric-to-work mapping, and a time plan. | Accepted; policy and test list adopted | Ineligible-learner policy; test list; structure of the design spec | Compared against PDF acceptance criteria 1-7; every criterion maps to a test (see section 3) |
| 2 | "I dont have starter repo, create a one. Language c#" | Generated the whole prototype: library, console demo, xUnit tests, README, DESIGN, LIMITATIONS and this record. | Accepted after review; revised through prompts 4 to 10 (see those rows) | All files under `src/`, `tests/`, `docs/` | See section 2 |
| 3 | "upgrade to .Net 11" | Retargeted all three projects from `net8.0` to `net11.0` and updated the README. No source changes were needed. | Accepted | the three `.csproj` files, `README.md` | Not built or tested on .NET 11 by the AI (SDK unavailable in its sandbox). **Run by the submitter: `dotnet test` on the .NET 11 SDK with real xUnit: all tests passed.** |
| 4 | "Drop of an unknown learner is missing as per my observation" | Checked: behaviour and one test already existed, but the design spec never stated the policy. Added the spec bullet plus two more tests (empty offering; unknown drop must not trigger promotion). | Accepted | `docs/DESIGN.md` section 3, `DropAndPromotionTests.cs` | Tests run on .NET 8 with the xUnit stand-in (see section 2) |
| 5 | "what I meant was drop of Unknown learner was not clearly implemented" | Agreed: unknown, repeated and waitlisted drops all collapsed into one generic `NotEnrolled`. Split into explicit statuses `UnknownLearner`, `AlreadyDropped`, `OnWaitlist`; added a `_dropped` set (invariant I6) and tests for each case. | Accepted | `Results.cs`, `EnrollmentService.cs`, `DropAndPromotionTests.cs`, `ConcurrencyTests.cs`, `docs/DESIGN.md` | Tests run on .NET 8 with the xUnit stand-in (see section 2) |
| 6 | "drop user/learner again: is that really needed? I can just write drop abcd two times... if at first it is deleted then repeated should say that the user is already deleted" | Agreed. Demo label `drop ana again` replaced with a plain second `drop ana`; repeated-drop message reworded to "is already dropped from <course>; nothing was changed." | **Edited by submitter's direction:** the submitter identified the redundant label and the required behaviour; the AI applied the edit | `src/CourseWaitlist.Demo/Program.cs`, `EnrollmentService.cs` (message text) | Demo output checked (second `drop ana` reports already dropped); 32 tests pass on .NET 8 with the xUnit stand-in |
| 7 | "In the program.cs still enroll unrolluser is missing" (clarified by the submitter: the demo should show dropping an unknown learner) | Added `drop ghost` to the demo, which reports the unknown-learner result. | **Accepted** (change requested by the submitter and confirmed) | `src/CourseWaitlist.Demo/Program.cs` | Demo output checked on .NET 8 |
| 8 | Submitter pasted their own modified `EnrollmentService.cs` ("I have slightly modified") | Reviewed the change to `PromoteWhileSeatsAvailable`: it now builds the full promotion plan (indexes of the first N eligible waiters) before touching state, then removes from the highest index down so order is preserved. Judged correct and an improvement: a records failure mid-scan can no longer leave a partial promotion. Applied it to the project and added a test for exactly that case. | **Edited by the submitter** (the AI reviewed it and found it correct) | `EnrollmentService.cs`, `DropAndPromotionTests.cs`, `docs/DESIGN.md` section 6 | 33 tests pass (.NET 8, stand-in runner). The new test **fails on the pre-change code** (a partial promotion) and passes on the submitter's version |
| 9 | "Already Enrolled sample ... a learner who is already enrolled or waitlisted gets a clear 'already enrolled/waitlisted' result and no new record. but message shows duplicate" | Checked: the printed message already says "already enrolled"; "duplicate" was only a code comment. Fixed the comment and added the missing already-waitlisted case (`enroll cara` a second time) to the demo. | **Accepted** (change requested by the submitter) | `src/CourseWaitlist.Demo/Program.cs` | Demo output checked on .NET 8; the service behaviour is covered by `Enroll_Duplicate_WhenEnrolled_...` and `Enroll_Duplicate_WhenWaitlisted_...` |
| 10 | Submitter added `Show("enroll cara", ...)` to the demo after cara's record change, because nothing showed that cara no longer meets the prerequisite | Ran it: the line printed only "already on the waitlist", since `Enroll` checks waitlist membership before eligibility. Changed the `AlreadyWaitlisted` message to also state when the learner no longer meets the prerequisites (status and state unchanged) and added two tests. | **Edited** (demo line by the submitter; message change by the AI at the submitter's request) | `Program.cs`, `EnrollmentService.cs` (`Enroll`), `EnrollmentTests.cs`, `docs/DESIGN.md` section 3 | Demo output checked; 35 tests pass (.NET 8, stand-in runner). Tradeoff: this path now does one records lookup, so a records failure can surface here too |

Add a row for every further prompt you use (for example asking AI to review the locking, suggest edge cases, or critique the spec).

## 2. Verification evidence (what was actually run)

Environment note: the sandbox had the .NET 8 SDK (all builds and test runs below were done with it, before the retarget to .NET 11 in prompt 3) but **no NuGet access**, so the real xUnit package could not be restored there.

* **Build:** library and demo built with 0 warnings / 0 errors (warnings are errors in the library project).
* **Demo:** `dotnet run --project src/CourseWaitlist.Demo` produced the expected enroll / waitlist / already-enrolled / already-waitlisted / prerequisite / skip-and-promote / repeated-drop / unknown-learner-drop output.
* **Tests:** the test files were compiled unchanged against a throwaway stand-in for the xUnit attributes and `Assert` methods and run with a small reflection runner (not shipped): **35 passed, 0 failed** on the final code (the count grew as tests were added: 27 at first generation, 28 after the extra concurrency test, 30 after the unknown-learner tests, 32 after the drop-outcome split, 33 after the submitter's promotion change, 35 after the waitlisted-but-ineligible message). The stand-in is not xUnit, so the submitter also ran `dotnet test` with real xUnit on the .NET 11 SDK: **all tests passed**.
* **Tests added after first generation:** `ContendedEnrollments_ReleasedTogether_NeverOverfillSeats` (concurrency); `Drop_UnknownLearner_OnEmptyOffering_ReturnsUnknownLearner` and `Drop_UnknownLearner_NeverTriggersPromotion_EvenIfASeatIsFree` (prompt 4); `Drop_OfLearnerRejectedForPrerequisites_IsUnknown` and `Drop_AfterDropAndReenroll_ReleasesTheSeatAgain` (prompt 5); `RecordsFailureMidPlan_PromotesNobody_NoPartialPromotion` (prompt 8); `Enroll_Duplicate_WhenWaitlistedAndNoLongerEligible_...` and `Enroll_Duplicate_WhenWaitlistedAndStillEligible_...` (prompt 10). Existing drop tests were updated to the new `UnknownLearner` / `AlreadyDropped` / `OnWaitlist` statuses.
* **Mutation checks** (temporarily break the code, confirm tests notice, restore):
  * Remove skipped learners from the queue instead of retaining them: **4 tests failed**, as intended.
  * Remove mutual exclusion from `Enroll` (lock on a fresh local object): **tests still passed**. The sandbox had 1 CPU core, so threads never truly raced. This shows the concurrency tests are only evidence, not proof, and that this check was inconclusive.
* **Review points for `EnrollmentService.cs`:** read `EnrollmentService.cs` once end to end and confirm: (a) every public method holds the lock for its whole body, (b) `PromoteWhileSeatsAvailable` never removes a skipped learner, (c) no path enrolls someone who failed `IsEligible`.

## 3. Acceptance criteria to test mapping

| PDF criterion | Tests |
|---|---|
| 1 Enroll when capacity and prerequisite satisfied | `Enroll_WhenCapacityAvailable_Enrolls`, `Enroll_WhenOfferingHasNoPrerequisites_...`, `Enroll_WithOnlySomePrerequisites_IsRejected` |
| 2 Waitlist once when full; no duplicate records | `Enroll_WhenFull_...JoinsWaitlistInOrder`, `Enroll_Duplicate_WhenEnrolled_...`, `Enroll_Duplicate_WhenWaitlisted_...`, `Enroll_IdsDifferingOnlyByCaseOrWhitespace_...`, `ParallelDuplicateEnrollments_...` |
| 3 Drop promotes earliest eligible | `Drop_PromotesEarliestWaitlistedLearner_Fifo`, `ParallelDrops_IncludingRepeats_...` |
| 4 Ineligible not enrolled/promoted; skip policy consistent | `Enroll_WithoutPrerequisite_...` (x2), `Drop_SkipsIneligibleLearnerAtFront_...`, `SkippedLearner_WhoBecomesEligibleAgain_...`, `Drop_WhenNoWaitlistedLearnerIsEligible_...`, `Enroll_WhenSeatIsFreeAndAWaitingLearnerRegainedEligibility_...` |
| 5 Invalid / duplicate drops leave state intact | `InvalidLearnerId_...`, `Drop_UnknownLearner_ReturnsUnknownLearner_...`, `Drop_UnknownLearner_OnEmptyOffering_...`, `Drop_UnknownLearner_NeverTriggersPromotion_...`, `Drop_OfLearnerRejectedForPrerequisites_IsUnknown`, `Drop_AfterDropAndReenroll_...`, `Drop_Repeated_...`, `Drop_OfWaitlistedLearner_...`, `RecordsFailureDuringPromotion_...` |
| 6 Concurrency, preserving locking pattern | `ParallelEnrollments_NeverExceedCapacity_...`, `ContendedEnrollments_ReleasedTogether_...`, `ParallelDrops_...` |

## 4. Issues in the AI's own output found during verification

These were caught while testing the generated code (so you can discuss them honestly):

1. **Sloppy test code** in `DropAndPromotionTests` (a no-op ternary `"ana".Equals(id) ? id : id`): edited to `svc.Enroll(id)`.
2. **Invalid assertion** in `InvalidLearnerId_...`: compared two snapshot records, which would compare list *references* and fail or mislead: removed in favour of comparing the lists element by element.
3. **Weak concurrency test**: the first concurrency test did not release threads simultaneously; `ContendedEnrollments_ReleasedTogether_...` was added. Still inconclusive on a 1-core machine (see section 2).
4. **Design gap found by thinking through "ineligible at the front":** a free seat could be left while an ineligible-then-eligible waiter exists, letting a newcomer jump the queue. Resolved by the lazy `PromoteWhileSeatsAvailable()` call inside `Enroll`, documented in DESIGN.md section 5.

## 5. My changes

* **Drop message modified by me (the submitter).** I reviewed the demo output and the repeated-drop result and changed the "drop ana" message handling: removed the redundant "again" wording so the same `drop ana` command is simply issued twice, and required that the repeated drop report that the learner is already dropped (now "is already dropped from CS201; nothing was changed."). Rationale: the repeat is identified by the identical command and the learner's state, not by a label. See prompt row 6.

* **Promotion made all-or-nothing (my own code change).** I modified `PromoteWhileSeatsAvailable` in `EnrollmentService.cs`: instead of removing and enrolling learners one at a time while scanning the waitlist, it first collects the indexes of the eligible learners who will get the free seats, and only then removes them (highest index first) and enrolls them. Reason: if the student-records lookup fails halfway through, nobody should be promoted partially. Waitlist order for everyone else is unchanged. See prompt row 8; the new test `RecordsFailureMidPlan_PromotesNobody_NoPartialPromotion` covers it.
  * **What differs from the AI's original `PromoteWhileSeatsAvailable`:** (compared with a file diff; nothing else in `EnrollmentService.cs` differs)
    * *Approach:* original = one loop that checked each waiting learner and promoted them immediately; mine = two passes (collect the indexes of who gets the free seats, then promote them).
    * *Failure behaviour:* original = if the records lookup failed midway, learners checked earlier were already promoted (partial promotion); mine = nobody is promoted until the whole plan is known (all-or-nothing).
    * *Normal behaviour:* identical. Same learners promoted, same order; ineligible learners are skipped and keep their place.
    * *Evidence:* the new test `RecordsFailureMidPlan_PromotesNobody_NoPartialPromotion` fails on the original and passes on mine; all earlier tests pass on both.
    * *Tradeoff accepted:* two small extra costs (an index list, and `promoted.Insert(0, ...)` shifting the list on each insert). Negligible for one offering; adding in order and reversing once at the end would remove the second cost if the waitlist were very large.
