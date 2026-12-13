namespace CourseWaitlist;

public enum EnrollStatus
{
    Enrolled,
    Waitlisted,
    AlreadyEnrolled,
    AlreadyWaitlisted,
    PrerequisiteNotMet,
    InvalidRequest,
}

/// <param name="WaitlistPosition">1-based position, set for Waitlisted / AlreadyWaitlisted.</param>
public sealed record EnrollResult(EnrollStatus Status, string Message, int? WaitlistPosition = null)
{
    /// <summary>True when the request changed (or confirmed) a valid place: enrolled or on the waitlist.</summary>
    public bool Succeeded => Status is EnrollStatus.Enrolled or EnrollStatus.Waitlisted;
}

public enum DropStatus
{
    /// <summary>The learner held a seat and it was released (a waitlisted learner may have been promoted).</summary>
    Dropped,
    /// <summary>Unknown learner: not enrolled, not waitlisted, and never held a seat in this offering. No-op.</summary>
    UnknownLearner,
    /// <summary>Repeated drop: the learner already dropped and has not re-enrolled since. No-op.</summary>
    AlreadyDropped,
    /// <summary>The learner is on the waitlist but holds no seat, so there is nothing to drop. No-op.</summary>
    OnWaitlist,
    /// <summary>Blank or null learner id.</summary>
    InvalidRequest,
}

/// <param name="PromotedLearnerIds">Learners moved from the waitlist into a seat by this drop (normally 0 or 1).</param>
public sealed record DropResult(DropStatus Status, string Message, IReadOnlyList<string> PromotedLearnerIds)
{
    public bool Succeeded => Status == DropStatus.Dropped;
}

/// <summary>Consistent point-in-time copy of the offering's state.</summary>
public sealed record OfferingSnapshot(
    int Capacity,
    IReadOnlyList<string> Enrolled,   // sorted for deterministic output
    IReadOnlyList<string> Waitlist);  // FIFO order: index 0 is the front of the queue
