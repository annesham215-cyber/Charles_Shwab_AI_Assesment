# Limitations and follow-up risks (within scope)

1. **In-memory only.** Restarting loses all enrollments and waitlist entries. A real store needs transactions or row locks
   (e.g. `SELECT ... FOR UPDATE` on the offering) to keep the same atomicity as the in-process lock.
2. **Single process.** The lock only protects one process. Multiple service instances need a shared lock or DB-level constraints.
3. **No way to leave the waitlist.** A waitlisted learner who no longer wants a seat cannot withdraw and would be auto-enrolled on promotion. Easy follow-up: `LeaveWaitlist(id)`.
4. **Promotion is silent.** Promoted learners are returned in `DropResult.PromotedLearnerIds`, but nothing notifies them. Promotion triggered lazily inside `Enroll` is not reported to the promoted learner at all.
5. **Eligibility lookups under the lock.** Slow or failing `IStudentRecords` implementations stall all operations; a records outage during promotion leaves a seat open until the next operation.
6. **Skipped learners can wait indefinitely** if their record never changes; there is no expiry or notification.
7. **Prerequisite model is minimal:** a flat "all of these completed" rule. No co-requisites, grades, "any of" groups or credit limits.
8. **Case-insensitive ids** are an assumption; if the real system treats ids as case-sensitive, two distinct learners could collide.
9. **Drop history grows.** The `_dropped` set (used to distinguish a repeated drop from an unknown learner) is never pruned, so it grows with every distinct learner who drops. Fine for one offering; a persistent store would keep this as a status column instead.
10. **Concurrency tests are probabilistic.** They cannot prove the absence of races; see docs/AI_USE_RECORD.md for the mutation check and its limits.
