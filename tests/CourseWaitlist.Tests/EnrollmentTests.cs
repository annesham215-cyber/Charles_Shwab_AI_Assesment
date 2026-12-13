using CourseWaitlist;
using Xunit;
using static CourseWaitlist.Tests.TestSupport;

namespace CourseWaitlist.Tests;

public class EnrollmentTests
{
    [Fact]
    public void Enroll_WhenCapacityAvailable_Enrolls()
    {
        var (svc, _) = Create(2, new[] { "ana" });

        var result = svc.Enroll("ana");

        Assert.Equal(EnrollStatus.Enrolled, result.Status);
        Assert.True(result.Succeeded);
        var snap = svc.GetSnapshot();
        Assert.Equal(new[] { "ana" }, snap.Enrolled);
        Assert.Empty(snap.Waitlist);
        AssertInvariants(snap);
    }

    [Fact]
    public void Enroll_WhenFull_EligibleLearnerJoinsWaitlistInOrder()
    {
        var (svc, _) = Create(1, new[] { "ana", "ben", "cara" });
        svc.Enroll("ana");

        var ben = svc.Enroll("ben");
        var cara = svc.Enroll("cara");

        Assert.Equal(EnrollStatus.Waitlisted, ben.Status);
        Assert.Equal(1, ben.WaitlistPosition);
        Assert.Equal(EnrollStatus.Waitlisted, cara.Status);
        Assert.Equal(2, cara.WaitlistPosition);
        var snap = svc.GetSnapshot();
        Assert.Equal(new[] { "ana" }, snap.Enrolled);
        Assert.Equal(new[] { "ben", "cara" }, snap.Waitlist);
        AssertInvariants(snap);
    }

    [Fact]
    public void Enroll_Duplicate_WhenEnrolled_CreatesNoSecondRecord()
    {
        var (svc, _) = Create(2, new[] { "ana" });
        svc.Enroll("ana");

        var again = svc.Enroll("ana");

        Assert.Equal(EnrollStatus.AlreadyEnrolled, again.Status);
        Assert.False(again.Succeeded);
        var snap = svc.GetSnapshot();
        Assert.Single(snap.Enrolled);
        Assert.Empty(snap.Waitlist);
    }

    [Fact]
    public void Enroll_Duplicate_WhenWaitlisted_KeepsOriginalPosition()
    {
        var (svc, _) = Create(1, new[] { "ana", "ben", "cara" });
        svc.Enroll("ana");
        svc.Enroll("ben");
        svc.Enroll("cara");

        var again = svc.Enroll("ben");

        Assert.Equal(EnrollStatus.AlreadyWaitlisted, again.Status);
        Assert.Equal(1, again.WaitlistPosition);
        Assert.Equal(new[] { "ben", "cara" }, svc.GetSnapshot().Waitlist);
    }

    [Fact]
    public void Enroll_IdsDifferingOnlyByCaseOrWhitespace_AreTheSameLearner()
    {
        var (svc, _) = Create(2, new[] { "ana" });
        svc.Enroll("ana");

        var again = svc.Enroll("  ANA ");

        Assert.Equal(EnrollStatus.AlreadyEnrolled, again.Status);
        Assert.Single(svc.GetSnapshot().Enrolled);
    }

    [Fact]
    public void Enroll_WaitlistedLearnerWhoLosesPrerequisite_IsRejectedAndKeepsPlace()
    {
        var (svc, records) = Create(1, new[] { "ana", "ben" });
        svc.Enroll("ana");
        svc.Enroll("ben");
        records.SetCompleted("ben");

        var result = svc.Enroll("ben");

        Assert.Equal(EnrollStatus.PrerequisiteNotMet, result.Status);
        Assert.Contains("prerequisites", result.Message);
        Assert.Equal(new[] { "ben" }, svc.GetSnapshot().Waitlist);
    }

    [Fact]
    public void Enroll_WithoutPrerequisite_IsRejected_EvenWhenSeatsAreFree()
    {
        var (svc, _) = Create(2);            // nobody has completed CS101

        var result = svc.Enroll("zed");

        Assert.Equal(EnrollStatus.PrerequisiteNotMet, result.Status);
        Assert.Contains("CS101", result.Message);
        var snap = svc.GetSnapshot();
        Assert.Empty(snap.Enrolled);
        Assert.Empty(snap.Waitlist);
    }

    [Fact]
    public void Enroll_WithoutPrerequisite_IsRejected_WhenFull_AndNotWaitlisted()
    {
        var (svc, _) = Create(1, new[] { "ana" });
        svc.Enroll("ana");

        var result = svc.Enroll("zed");

        Assert.Equal(EnrollStatus.PrerequisiteNotMet, result.Status);
        Assert.Empty(svc.GetSnapshot().Waitlist);
    }

    [Fact]
    public void Enroll_WithOnlySomePrerequisites_IsRejected()
    {
        var (svc, records) = Create(2, prerequisites: new[] { "CS101", "MA101" });
        records.SetCompleted("ana", "CS101");                   // missing MA101
        records.SetCompleted("ben", "CS101", "MA101");

        Assert.Equal(EnrollStatus.PrerequisiteNotMet, svc.Enroll("ana").Status);
        Assert.Equal(EnrollStatus.Enrolled, svc.Enroll("ben").Status);
    }

    [Fact]
    public void Enroll_WhenOfferingHasNoPrerequisites_AnyLearnerIsEligible()
    {
        var (svc, _) = Create(1, prerequisites: Array.Empty<string>());

        Assert.Equal(EnrollStatus.Enrolled, svc.Enroll("anyone").Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void InvalidLearnerId_IsRejected_ForEnrollAndDrop(string? id)
    {
        var (svc, _) = Create(1, new[] { "ana" });
        svc.Enroll("ana");
        var before = svc.GetSnapshot();

        Assert.Equal(EnrollStatus.InvalidRequest, svc.Enroll(id).Status);
        Assert.Equal(DropStatus.InvalidRequest, svc.Drop(id).Status);

        Assert.Equal(before.Enrolled, svc.GetSnapshot().Enrolled);
        Assert.Equal(before.Waitlist, svc.GetSnapshot().Waitlist);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Offering_RejectsNonPositiveCapacity(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CourseOffering("CS201", capacity));
    }
}
