using CourseWaitlist;
using Xunit;
using static CourseWaitlist.Tests.TestSupport;

namespace CourseWaitlist.Tests;

public class DropAndPromotionTests
{
    [Fact]
    public void Drop_PromotesEarliestWaitlistedLearner_Fifo()
    {
        var (svc, _) = Create(1, new[] { "ana", "ben", "cara", "dev" });
        foreach (var id in new[] { "ana", "ben", "cara", "dev" }) svc.Enroll(id);

        var first = svc.Drop("ana");
        Assert.Equal(DropStatus.Dropped, first.Status);
        Assert.Equal(new[] { "ben" }, first.PromotedLearnerIds);

        var second = svc.Drop("ben");
        Assert.Equal(new[] { "cara" }, second.PromotedLearnerIds);

        var snap = svc.GetSnapshot();
        Assert.Equal(new[] { "cara" }, snap.Enrolled);
        Assert.Equal(new[] { "dev" }, snap.Waitlist);
        AssertInvariants(snap);
    }

    [Fact]
    public void Drop_WithEmptyWaitlist_LeavesSeatOpenForNextEnroll()
    {
        var (svc, _) = Create(1, new[] { "ana", "ben" });
        svc.Enroll("ana");

        var drop = svc.Drop("ana");

        Assert.Empty(drop.PromotedLearnerIds);
        Assert.Empty(svc.GetSnapshot().Enrolled);
        Assert.Equal(EnrollStatus.Enrolled, svc.Enroll("ben").Status);
    }

    [Fact]
    public void Drop_SkipsIneligibleLearnerAtFront_RetainsTheirPlace_PromotesNextEligible()
    {
        var (svc, records) = Create(1, new[] { "ana", "ben", "cara", "dev" });
        foreach (var id in new[] { "ana", "ben", "cara", "dev" }) svc.Enroll(id);

        records.SetCompleted("ben");                  // ben's record changes while he waits -> ineligible

        var drop = svc.Drop("ana");

        Assert.Equal(new[] { "cara" }, drop.PromotedLearnerIds);   // skipped ben, promoted cara
        var snap = svc.GetSnapshot();
        Assert.Equal(new[] { "cara" }, snap.Enrolled);
        Assert.Equal(new[] { "ben", "dev" }, snap.Waitlist);       // ben keeps his place at the front
        AssertInvariants(snap);
    }

    [Fact]
    public void SkippedLearner_WhoBecomesEligibleAgain_IsPromotedBeforeLaterLearners()
    {
        var (svc, records) = Create(1, new[] { "ana", "ben", "cara" });
        foreach (var id in new[] { "ana", "ben", "cara" }) svc.Enroll(id);
        records.SetCompleted("ben");
        svc.Drop("ana");                                // cara promoted, ben retained at front
        records.SetCompleted("ben", Prereq);            // ben fixes his record

        svc.Drop("cara");

        var snap = svc.GetSnapshot();
        Assert.Equal(new[] { "ben" }, snap.Enrolled);
        Assert.Empty(snap.Waitlist);
    }

    [Fact]
    public void Drop_WhenNoWaitlistedLearnerIsEligible_LeavesSeatOpen_AndKeepsWaitlistIntact()
    {
        var (svc, records) = Create(1, new[] { "ana", "ben", "cara" });
        foreach (var id in new[] { "ana", "ben", "cara" }) svc.Enroll(id);
        records.SetCompleted("ben");
        records.SetCompleted("cara");

        var drop = svc.Drop("ana");

        Assert.Equal(DropStatus.Dropped, drop.Status);
        Assert.Empty(drop.PromotedLearnerIds);
        var snap = svc.GetSnapshot();
        Assert.Empty(snap.Enrolled);
        Assert.Equal(new[] { "ben", "cara" }, snap.Waitlist);
    }

    [Fact]
    public void Enroll_WhenSeatIsFreeAndAWaitingLearnerRegainedEligibility_SeatsWaitingLearnerFirst()
    {
        var (svc, records) = Create(1, new[] { "ana", "ben", "eli" });
        svc.Enroll("ana");
        svc.Enroll("ben");
        records.SetCompleted("ben");
        svc.Drop("ana");                                // seat open, ben skipped
        records.SetCompleted("ben", Prereq);            // ben eligible again

        var newcomer = svc.Enroll("eli");               // must not jump ahead of ben

        Assert.Equal(EnrollStatus.Waitlisted, newcomer.Status);
        var snap = svc.GetSnapshot();
        Assert.Equal(new[] { "ben" }, snap.Enrolled);
        Assert.Equal(new[] { "eli" }, snap.Waitlist);
    }

    [Fact]
    public void Drop_UnknownLearner_ReturnsUnknownLearner_AndChangesNothing()
    {
        var (svc, _) = Create(1, new[] { "ana", "ben" });
        svc.Enroll("ana");
        svc.Enroll("ben");
        var before = svc.GetSnapshot();

        var result = svc.Drop("ghost");

        Assert.Equal(DropStatus.UnknownLearner, result.Status);
        Assert.Contains("unknown", result.Message);
        Assert.False(result.Succeeded);
        Assert.Empty(result.PromotedLearnerIds);
        var after = svc.GetSnapshot();
        Assert.Equal(before.Enrolled, after.Enrolled);
        Assert.Equal(before.Waitlist, after.Waitlist);
    }

    [Fact]
    public void Drop_UnknownLearner_OnEmptyOffering_ReturnsUnknownLearner()
    {
        var (svc, _) = Create(2, new[] { "ana" });

        var result = svc.Drop("ghost");

        Assert.Equal(DropStatus.UnknownLearner, result.Status);
        Assert.Empty(result.PromotedLearnerIds);
        var snap = svc.GetSnapshot();
        Assert.Empty(snap.Enrolled);
        Assert.Empty(snap.Waitlist);
    }

    [Fact]
    public void Drop_UnknownLearner_NeverTriggersPromotion_EvenIfASeatIsFree()
    {
        var (svc, records) = Create(1, new[] { "ana", "ben" });
        svc.Enroll("ana");
        svc.Enroll("ben");
        records.SetCompleted("ben");
        svc.Drop("ana");                                // seat open, ben skipped
        records.SetCompleted("ben", Prereq);            // ben eligible again, but nothing has run yet

        var result = svc.Drop("ghost");                 // must be a pure no-op

        Assert.Equal(DropStatus.UnknownLearner, result.Status);
        Assert.Empty(result.PromotedLearnerIds);
        var snap = svc.GetSnapshot();
        Assert.Empty(snap.Enrolled);
        Assert.Equal(new[] { "ben" }, snap.Waitlist);
    }

    [Fact]
    public void Drop_OfLearnerRejectedForPrerequisites_IsUnknown()
    {
        var (svc, _) = Create(1, new[] { "ana" });
        svc.Enroll("zed");                              // rejected: PrerequisiteNotMet, never recorded

        Assert.Equal(DropStatus.UnknownLearner, svc.Drop("zed").Status);
    }

    [Fact]
    public void Drop_AfterDropAndReenroll_ReleasesTheSeatAgain()
    {
        var (svc, _) = Create(1, new[] { "ana" });
        svc.Enroll("ana");
        Assert.Equal(DropStatus.Dropped, svc.Drop("ana").Status);
        Assert.Equal(DropStatus.AlreadyDropped, svc.Drop("ana").Status);

        Assert.Equal(EnrollStatus.Enrolled, svc.Enroll("ana").Status);   // comes back
        Assert.Equal(DropStatus.Dropped, svc.Drop("ana").Status);        // no longer "already dropped"
        Assert.Empty(svc.GetSnapshot().Enrolled);
    }

    [Fact]
    public void Drop_Repeated_SecondCallIsNoOp_AndDoesNotPromoteAgain()
    {
        var (svc, _) = Create(1, new[] { "ana", "ben", "cara" });
        foreach (var id in new[] { "ana", "ben", "cara" }) svc.Enroll(id);

        var first = svc.Drop("ana");
        var second = svc.Drop("ana");

        Assert.Equal(DropStatus.Dropped, first.Status);
        Assert.Equal(DropStatus.AlreadyDropped, second.Status);
        Assert.Empty(second.PromotedLearnerIds);
        var snap = svc.GetSnapshot();
        Assert.Equal(new[] { "ben" }, snap.Enrolled);       // cara NOT promoted by the repeat
        Assert.Equal(new[] { "cara" }, snap.Waitlist);
        AssertInvariants(snap);
    }

    [Fact]
    public void Drop_OfWaitlistedLearner_IsRejected_AndLeavesWaitlistUnchanged()
    {
        var (svc, _) = Create(1, new[] { "ana", "ben" });
        svc.Enroll("ana");
        svc.Enroll("ben");

        var result = svc.Drop("ben");

        Assert.Equal(DropStatus.OnWaitlist, result.Status);
        Assert.Contains("waitlist", result.Message);
        Assert.Equal(new[] { "ben" }, svc.GetSnapshot().Waitlist);
    }

    [Fact]
    public void RecordsFailureDuringPromotion_DoesNotCorruptState_AndRecoversOnNextOperation()
    {
        var flaky = new FlakyRecords();
        flaky.Inner.SetCompleted("ana", Prereq);
        flaky.Inner.SetCompleted("ben", Prereq);
        flaky.Inner.SetCompleted("cara", Prereq);
        var svc = new EnrollmentService(new CourseOffering("CS201", 1, new[] { Prereq }), flaky);
        svc.Enroll("ana");
        svc.Enroll("ben");

        flaky.Fail = true;
        Assert.Throws<InvalidOperationException>(() => svc.Drop("ana"));

        var snap = svc.GetSnapshot();                       // ana is gone, ben still queued, nothing duplicated
        Assert.Empty(snap.Enrolled);
        Assert.Equal(new[] { "ben" }, snap.Waitlist);
        AssertInvariants(snap);

        flaky.Fail = false;
        svc.Enroll("cara");                                 // lazy fill seats ben first, cara waits
        var recovered = svc.GetSnapshot();
        Assert.Equal(new[] { "ben" }, recovered.Enrolled);
        Assert.Equal(new[] { "cara" }, recovered.Waitlist);
        AssertInvariants(recovered);
    }

    [Fact]
    public void RecordsFailureMidPlan_PromotesNobody_NoPartialPromotion()
    {
        var flaky = new FlakyRecords();
        foreach (var id in new[] { "ana", "ben", "cara", "dev", "eli" }) flaky.Inner.SetCompleted(id, Prereq);
        var svc = new EnrollmentService(new CourseOffering("CS201", 2, new[] { Prereq }), flaky);
        foreach (var id in new[] { "ana", "ben", "cara", "dev" }) svc.Enroll(id);   // cara, dev waitlisted
        flaky.Inner.SetCompleted("cara");                                           // both skipped while seats open
        flaky.Inner.SetCompleted("dev");
        svc.Drop("ana");
        svc.Drop("ben");                                                            // two free seats, queue [cara, dev]
        flaky.Inner.SetCompleted("cara", Prereq);                                   // cara eligible again
        flaky.FailFor = "dev";                                                      // but dev's lookup throws

        Assert.Throws<InvalidOperationException>(() => svc.Enroll("eli"));

        var snap = svc.GetSnapshot();                                               // cara must NOT have been promoted alone
        Assert.Empty(snap.Enrolled);
        Assert.Equal(new[] { "cara", "dev" }, snap.Waitlist);
        AssertInvariants(snap);
    }

    private sealed class FlakyRecords : IStudentRecords
    {
        public InMemoryStudentRecords Inner { get; } = new();
        public bool Fail { get; set; }
        public string? FailFor { get; set; }

        public IReadOnlySet<string> GetCompletedCourses(string learnerId) =>
            Fail || string.Equals(FailFor, learnerId, StringComparison.OrdinalIgnoreCase)
                ? throw new InvalidOperationException("records unavailable")
                : Inner.GetCompletedCourses(learnerId);
    }
}
