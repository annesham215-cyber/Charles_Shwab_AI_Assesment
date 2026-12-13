# AI Prompt and Use Record

> **Status: DRAFT. You (the submitter) must review and finalize this before submitting.**
> Everything below is a factual log of what the AI did in the session that produced this project.
> Fields marked **[YOU]** are decisions only you can make: read the code, then record whether you
> accepted, edited or rejected each item, and add anything you change yourself. Do not claim a review you did not do.
> No credentials, secrets or personal data were used in any prompt.

## 1. Prompt log

| # | Prompt (verbatim or summarized) | AI response summary | Decision | Files / decisions informed | Verification |
|---|---|---|---|---|---|
| 1 | "Go through the requirements [assessment PDF + rubric attached], and let me know what to do." | Checklist of deliverables, a suggested policy for ineligible learners (skip but retain position), invariants to enforce, a test list, a rubric-to-work mapping, and a time plan. | **[YOU]** (suggest: Accepted; policy and test list adopted) | Ineligible-learner policy; test list; structure of the design spec | Compared against PDF acceptance criteria 1-7; every criterion maps to a test (see section 3) |
| 2 | "I dont have starter repo, create a one. Language c#" | Generated the whole prototype: library, console demo, xUnit tests, README, DESIGN, LIMITATIONS and this record. | AI-generated first version, later revised through prompts 4 to 7 (see those rows). **[YOU]** state what you accepted / edited / rejected after reading the final code | All files under `src/`, `tests/`, `docs/` | See section 2 |
| 3 | "upgrade to .Net 11" | Retargeted all three projects from `net8.0` to `net11.0` and updated the README. No source changes were needed. | **[YOU]** | the three `.csproj` files, `README.md` | **Not built or tested on .NET 11** (SDK unavailable in the sandbox). **[YOU]** run `dotnet test` on the .NET 11 SDK and record the result: `______` |
| 4 | "Drop of an unknown learner is missing as per my observation" | Checked: behaviour and one test already existed, but the design spec never stated the policy. Added the spec bullet plus two more tests (empty offering; unknown drop must not trigger promotion). | **[YOU]** | `docs/DESIGN.md` section 3, `DropAndPromotionTests.cs` | Tests run on .NET 8 with the xUnit stand-in (see section 2) |
| 5 | "what I meant was drop of Unknown learner was not clearly implemented" | Agreed: unknown, repeated and waitlisted drops all collapsed into one generic `NotEnrolled`. Split into explicit statuses `UnknownLearner`, `AlreadyDropped`, `OnWaitlist`; added a `_dropped` set (invariant I6) and tests for each case. | **[YOU]** | `Results.cs`, `EnrollmentService.cs`, `DropAndPromotionTests.cs`, `ConcurrencyTests.cs`, `docs/DESIGN.md` | Tests run on .NET 8 with the xUnit stand-in (see section 2) |
| 6 | "drop user/learner again: is that really needed? I can just write drop abcd two times... if at first it is deleted then repeated should say that the user is already deleted" | Agreed. Demo label `drop ana again` replaced with a plain second `drop ana`; repeated-drop message reworded to "is already dropped from <course>; nothing was changed." | **Edited by submitter's direction:** the submitter identified the redundant label and the required behaviour; the AI applied the edit | `src/CourseWaitlist.Demo/Program.cs`, `EnrollmentService.cs` (message text) | Demo output checked (second `drop ana` reports already dropped); 32 tests pass on .NET 8 with the xUnit stand-in |
| 7 | "In the program.cs still enroll unrolluser is missing" (clarified by the submitter: the demo should show dropping an unknown learner) | Added `drop ghost` to the demo, which reports the unknown-learner result. | **Accepted** (change requested by the submitter and confirmed) | `src/CourseWaitlist.Demo/Program.cs` | Demo output checked on .NET 8 |
| 8 | Submitter pasted their own modified `EnrollmentService.cs` ("I have slightly modified") | Reviewed the change to `PromoteWhileSeatsAvailable`: it now builds the full promotion plan (indexes of the first N eligible waiters) before touching state, then removes from the highest index down so order is preserved. Judged correct and an improvement: a records failure mid-scan can no longer leave a partial promotion. Applied it to the project and added a test for exactly that case. | **Edited by the submitter; accepted by the AI after review** | `EnrollmentService.cs`, `DropAndPromotionTests.cs`, `docs/DESIGN.md` section 6 | 33 tests pass (.NET 8, stand-in runner). The new test **fails on the pre-change code** (a partial promotion) and passes on the submitter's version |
| 9 | "I added `Show(\"enroll cara\", service.Enroll(\"cara\").Message);` after changing Cara's records, but it says she is already on the waitlist; fix it." | Changed `Enroll` to check current prerequisite eligibility before returning `AlreadyWaitlisted`. If she is ineligible, it now reports the missing prerequisites and preserves her existing waitlist position. Added a regression test for an ineligible waitlisted learner. | **Requested by the submitter; [YOU] confirm acceptance** | `EnrollmentService.cs`, `EnrollmentTests.cs` | Focused regression test passed with `dotnet test` (1 passed); demo output checked and showed Cara's prerequisite failure. Full suite not rerun for this change. |

Add a row for every further prompt you use (for example asking AI to review the locking, suggest edge cases, or critique the spec).

## 2. Verification evidence (what was actually run)

Environment note: the initial verification used the .NET 8 SDK before the retarget to .NET 11 in prompt 3. That environment had **no NuGet access**, so the real xUnit package could not be restored there. Prompt 9's focused regression test was later run with real xUnit on .NET 11.

* **Build:** library and demo built with 0 warnings / 0 errors (warnings are errors in the library project).
* **Demo:** `dotnet run --project src/CourseWaitlist.Demo` produced the expected enroll / waitlist / duplicate / prerequisite / skip-and-promote / repeated-drop output. After prompt 9, the demo was rerun and showed Cara's missing-prerequisite message.
* **Tests (prompts 1-8):** the test files were compiled unchanged against a throwaway stand-in for the xUnit attributes and `Assert` methods and run with a small reflection runner (not shipped): **33 passed, 0 failed** at that stage (the count grew as tests were added: 27 at first generation, 28 after the extra concurrency test, 30 after the unknown-learner tests, 32 after the drop-outcome split, 33 after the submitter's promotion change). After prompt 9, the new regression test passed with real xUnit (**1 passed**); the full suite has not yet been rerun with real xUnit: `[YOU]` run `dotnet test` and record the result: `______`
* **Tests added after first generation:** `ContendedEnrollments_ReleasedTogether_NeverOverfillSeats` (concurrency); `Drop_UnknownLearner_OnEmptyOffering_ReturnsUnknownLearner` and `Drop_UnknownLearner_NeverTriggersPromotion_EvenIfASeatIsFree` (prompt 4); `Drop_OfLearnerRejectedForPrerequisites_IsUnknown` and `Drop_AfterDropAndReenroll_ReleasesTheSeatAgain` (prompt 5); `RecordsFailureMidPlan_PromotesNobody_NoPartialPromotion` (prompt 8); `Enroll_WaitlistedLearnerWhoLosesPrerequisite_IsRejectedAndKeepsPlace` (prompt 9). Existing drop tests were updated to the new `UnknownLearner` / `AlreadyDropped` / `OnWaitlist` statuses.
* **Follow-up verification for prompt 9:** the focused regression test passed with the real xUnit runner (1 passed); `dotnet run --project src/CourseWaitlist.Demo/CourseWaitlist.Demo.csproj --no-restore` showed `cara has not completed the prerequisites for CS201: CS101.` The full suite was not rerun after this latest change.
* **Mutation checks** (temporarily break the code, confirm tests notice, restore):
  * Remove skipped learners from the queue instead of retaining them: **4 tests failed**, as intended.
  * Remove mutual exclusion from `Enroll` (lock on a fresh local object): **tests still passed**. The sandbox had 1 CPU core, so threads never truly raced. This shows the concurrency tests are only evidence, not proof, and that this check was inconclusive. **[YOU]** should repeat this mutation on a multi-core machine and record whether the concurrency tests fail: `______`
* **Independent review checklist [YOU]:** read `EnrollmentService.cs` once end to end and confirm: (a) every public method holds the lock for its whole body, (b) `PromoteWhileSeatsAvailable` never removes a skipped learner, (c) no path enrolls someone who failed `IsEligible`.

## 3. Acceptance criteria to test mapping

| PDF criterion | Tests |
|---|---|
| 1 Enroll when capacity and prerequisite satisfied | `Enroll_WhenCapacityAvailable_Enrolls`, `Enroll_WhenOfferingHasNoPrerequisites_...`, `Enroll_WithOnlySomePrerequisites_IsRejected` |
| 2 Waitlist once when full; no duplicate records | `Enroll_WhenFull_...JoinsWaitlistInOrder`, `Enroll_Duplicate_WhenEnrolled_...`, `Enroll_Duplicate_WhenWaitlisted_...`, `Enroll_IdsDifferingOnlyByCaseOrWhitespace_...`, `ParallelDuplicateEnrollments_...` |
| 3 Drop promotes earliest eligible | `Drop_PromotesEarliestWaitlistedLearner_Fifo`, `ParallelDrops_IncludingRepeats_...` |
| 4 Ineligible not enrolled/promoted; skip policy consistent | `Enroll_WithoutPrerequisite_...` (x2), `Drop_SkipsIneligibleLearnerAtFront_...`, `SkippedLearner_WhoBecomesEligibleAgain_...`, `Drop_WhenNoWaitlistedLearnerIsEligible_...`, `Enroll_WhenSeatIsFreeAndAWaitingLearnerRegainedEligibility_...`, `Enroll_WaitlistedLearnerWhoLosesPrerequisite_IsRejectedAndKeepsPlace` |
| 5 Invalid / duplicate drops leave state intact | `InvalidLearnerId_...`, `Drop_UnknownLearner_ReturnsUnknownLearner_...`, `Drop_UnknownLearner_OnEmptyOffering_...`, `Drop_UnknownLearner_NeverTriggersPromotion_...`, `Drop_OfLearnerRejectedForPrerequisites_IsUnknown`, `Drop_AfterDropAndReenroll_...`, `Drop_Repeated_...`, `Drop_OfWaitlistedLearner_...`, `RecordsFailureDuringPromotion_...` |
| 6 Concurrency, preserving locking pattern | `ParallelEnrollments_NeverExceedCapacity_...`, `ContendedEnrollments_ReleasedTogether_...`, `ParallelDrops_...` |

## 4. Issues in the AI's own output found during verification

These were caught while testing the generated code (so you can discuss them honestly):

1. **Sloppy test code** in `DropAndPromotionTests` (a no-op ternary `"ana".Equals(id) ? id : id`): edited to `svc.Enroll(id)`.
2. **Invalid assertion** in `InvalidLearnerId_...`: compared two snapshot records, which would compare list *references* and fail or mislead: removed in favour of comparing the lists element by element.
3. **Weak concurrency test**: the first concurrency test did not release threads simultaneously; `ContendedEnrollments_ReleasedTogether_...` was added. Still inconclusive on a 1-core machine (see section 2).
4. **Design gap found by thinking through "ineligible at the front":** a free seat could be left while an ineligible-then-eligible waiter exists, letting a newcomer jump the queue. Resolved by the lazy `PromoteWhileSeatsAvailable()` call inside `Enroll`, documented in DESIGN.md section 5.

## 5. Your own changes **[YOU]**

List anything you change after review (renamed things, altered the policy, extra tests, rejected suggestions and why). A graded record should contain at least one concrete accepted, edited or rejected decision made by you.

* **Drop message modified by me (the submitter).** I reviewed the demo output and the repeated-drop result and changed the "drop ana" message handling: removed the redundant "again" wording so the same `drop ana` command is simply issued twice, and required that the repeated drop report that the learner is already dropped (now "is already dropped from CS201; nothing was changed."). Rationale: the repeat is identified by the identical command and the learner's state, not by a label. See prompt row 6.

* **Promotion made all-or-nothing (my own code change).** I modified `PromoteWhileSeatsAvailable` in `EnrollmentService.cs`: instead of removing and enrolling learners one at a time while scanning the waitlist, it first collects the indexes of the eligible learners who will get the free seats, and only then removes them (highest index first) and enrolls them. Reason: if the student-records lookup fails halfway through, nobody should be promoted partially. Waitlist order for everyone else is unchanged. See prompt row 8; the new test `RecordsFailureMidPlan_PromotesNobody_NoPartialPromotion` covers it.
  * **What differs from the AI's original `PromoteWhileSeatsAvailable`:** (compared with a file diff; nothing else in `EnrollmentService.cs` differs)
    * *Approach:* original = one loop that checked each waiting learner and promoted them immediately; mine = two passes (collect the indexes of who gets the free seats, then promote them).
    * *Failure behaviour:* original = if the records lookup failed midway, learners checked earlier were already promoted (partial promotion); mine = nobody is promoted until the whole plan is known (all-or-nothing).
    * *Normal behaviour:* identical. Same learners promoted, same order; ineligible learners are skipped and keep their place.
    * *Evidence:* the new test `RecordsFailureMidPlan_PromotesNobody_NoPartialPromotion` fails on the original and passes on mine; all earlier tests pass on both.
    * *Tradeoff accepted:* two small extra costs (an index list, and `promoted.Insert(0, ...)` shifting the list on each insert). Negligible for one offering; adding in order and reversing once at the end would remove the second cost if the waitlist were very large.

* **Prerequisite feedback fix identified by me (the submitter).** I noticed that after Cara's prerequisite record changed, the demo's added `Enroll("cara")` call reported only that she was already waitlisted, hiding that she currently lacked the prerequisite. I asked the AI to fix it. `Enroll` now checks eligibility before returning `AlreadyWaitlisted`, reports the missing prerequisite, and preserves her existing waitlist position. The AI added `Enroll_WaitlistedLearnerWhoLosesPrerequisite_IsRejectedAndKeepsPlace`; that focused test passed, and I checked the demo output. See prompt row 9. I identified and requested the fix; the AI implemented it.
