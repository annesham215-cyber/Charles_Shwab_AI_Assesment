namespace CourseWaitlist;

/// <summary>
/// Enrollment, drop and FIFO waitlist promotion for ONE course offering.
///
/// Invariants (hold whenever the lock is not held):
///   I1  enrolled.Count &lt;= Capacity
///   I2  no learner appears twice in enrolled, or twice in the waitlist
///   I3  no learner is in both enrolled and the waitlist
///   I4  the waitlist preserves join order (skipped learners keep their place)
///   I5  nobody ineligible is ever enrolled
///   I6  a learner who has dropped (and not returned) is in neither enrolled nor the waitlist
///
/// Ineligible-learner policy: SKIP BUT RETAIN POSITION. An ineligible learner cannot enroll or
/// join the waitlist. If a waitlisted learner becomes ineligible (records changed), promotion
/// skips them, they stay in their original place, and the earliest eligible learner behind
/// them receives the seat.
///
/// Concurrency: every operation runs under a single lock, so check-then-act sequences
/// (capacity check + add, remove + promote) are atomic.
/// </summary>
public sealed class EnrollmentService
{
    private readonly object _gate = new();
    private readonly CourseOffering _offering;
    private readonly IStudentRecords _records;
    private readonly HashSet<string> _enrolled = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _waitlist = new();
    private readonly HashSet<string> _dropped = new(StringComparer.OrdinalIgnoreCase);   // dropped and not back since (lets Drop tell "repeated" from "unknown")

    public EnrollmentService(CourseOffering offering, IStudentRecords records)
    {
        _offering = offering ?? throw new ArgumentNullException(nameof(offering));
        _records = records ?? throw new ArgumentNullException(nameof(records));
    }

    public EnrollResult Enroll(string? learnerId)
    {
        if (!TryNormalize(learnerId, out var id))
            return new EnrollResult(EnrollStatus.InvalidRequest, "Learner id is required.");

        lock (_gate)
        {
            if (_enrolled.Contains(id))
                return new EnrollResult(EnrollStatus.AlreadyEnrolled, $"{id} is already enrolled.");

            if (!IsEligible(id))
                return new EnrollResult(EnrollStatus.PrerequisiteNotMet,
                    $"{id} has not completed the prerequisites for {_offering.CourseId}: " +
                    string.Join(", ", _offering.Prerequisites) + ".");

            var existing = IndexOfWaitlisted(id);
            if (existing >= 0)
                return new EnrollResult(EnrollStatus.AlreadyWaitlisted,
                    $"{id} is already on the waitlist at position {existing + 1}.", existing + 1);

            // Keep FIFO fair: if a seat is free while people are waiting (e.g. they were skipped
            // as ineligible and have since become eligible), seat them before a newcomer.
            PromoteWhileSeatsAvailable();

            if (_enrolled.Count < _offering.Capacity)
            {
                _dropped.Remove(id);
                _enrolled.Add(id);
                return new EnrollResult(EnrollStatus.Enrolled, $"{id} is enrolled in {_offering.CourseId}.");
            }

            _dropped.Remove(id);
            _waitlist.Add(id);
            return new EnrollResult(EnrollStatus.Waitlisted,
                $"{_offering.CourseId} is full; {id} joined the waitlist at position {_waitlist.Count}.",
                _waitlist.Count);
        }
    }

    public DropResult Drop(string? learnerId)
    {
        if (!TryNormalize(learnerId, out var id))
            return new DropResult(DropStatus.InvalidRequest, "Learner id is required.", Array.Empty<string>());

        lock (_gate)
        {
            // Every non-enrolled case is handled explicitly and is a pure no-op (no state change, no promotion).
            if (!_enrolled.Contains(id))
            {
                if (IndexOfWaitlisted(id) >= 0)
                    return new DropResult(DropStatus.OnWaitlist,
                        $"{id} is on the waitlist and holds no seat; nothing was dropped.", Array.Empty<string>());

                if (_dropped.Contains(id))
                    return new DropResult(DropStatus.AlreadyDropped,
                        $"{id} is already dropped from {_offering.CourseId}; nothing was changed.", Array.Empty<string>());

                return new DropResult(DropStatus.UnknownLearner,
                    $"{id} is unknown to {_offering.CourseId} (not enrolled, not waitlisted); nothing was dropped.",
                    Array.Empty<string>());
            }

            _enrolled.Remove(id);
            _dropped.Add(id);
            var promoted = PromoteWhileSeatsAvailable();

            var message = promoted.Count == 0
                ? $"{id} was dropped; the seat is open."
                : $"{id} was dropped; promoted from the waitlist: {string.Join(", ", promoted)}.";
            return new DropResult(DropStatus.Dropped, message, promoted);
        }
    }

    public OfferingSnapshot GetSnapshot()
    {
        lock (_gate)
        {
            return new OfferingSnapshot(
                _offering.Capacity,
                _enrolled.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                _waitlist.ToList());
        }
    }

    // ---- private helpers (all callers hold _gate) ----

    /// <summary>
    /// Fills free seats from the front of the queue, skipping (but not removing) ineligible learners.
    /// Eligibility is computed for the entire promotion plan before state changes, so a failing
    /// IStudentRecords leaves enrolled/waitlist consistent (a seat may stay open until the next operation retries).
    /// </summary>
    private List<string> PromoteWhileSeatsAvailable()
    {
        var freeSeats = _offering.Capacity - _enrolled.Count;
        var promotionIndexes = new List<int>();

        for (var i = 0; i < _waitlist.Count && promotionIndexes.Count < freeSeats; i++)
        {
            if (IsEligible(_waitlist[i]))
                promotionIndexes.Add(i);
        }

        var promoted = new List<string>(promotionIndexes.Count);
        for (var i = promotionIndexes.Count - 1; i >= 0; i--)
        {
            var candidate = _waitlist[promotionIndexes[i]];
            _waitlist.RemoveAt(promotionIndexes[i]);
            _enrolled.Add(candidate);
            promoted.Insert(0, candidate);
        }

        return promoted;
    }

    private bool IsEligible(string id)
    {
        if (_offering.Prerequisites.Count == 0) return true;
        var completed = _records.GetCompletedCourses(id);
        return _offering.Prerequisites.All(completed.Contains);
    }

    private int IndexOfWaitlisted(string id) =>
        _waitlist.FindIndex(w => string.Equals(w, id, StringComparison.OrdinalIgnoreCase));

    private static bool TryNormalize(string? raw, out string id)
    {
        id = raw?.Trim() ?? string.Empty;
        return id.Length > 0;
    }
}
