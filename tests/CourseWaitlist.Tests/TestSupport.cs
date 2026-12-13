using CourseWaitlist;
using Xunit;

namespace CourseWaitlist.Tests;

internal static class TestSupport
{
    public const string Prereq = "CS101";

    /// <summary>Service with the given capacity; learners listed in <paramref name="eligible"/> have completed CS101.</summary>
    public static (EnrollmentService Service, InMemoryStudentRecords Records) Create(
        int capacity, IEnumerable<string>? eligible = null, IEnumerable<string>? prerequisites = null)
    {
        var records = new InMemoryStudentRecords();
        foreach (var id in eligible ?? Array.Empty<string>())
            records.SetCompleted(id, Prereq);

        var offering = new CourseOffering("CS201", capacity, prerequisites ?? new[] { Prereq });
        return (new EnrollmentService(offering, records), records);
    }

    /// <summary>Asserts invariants I1-I3 from the design spec on a snapshot.</summary>
    public static void AssertInvariants(OfferingSnapshot s)
    {
        Assert.True(s.Enrolled.Count <= s.Capacity, "I1: enrolled exceeds capacity");

        var cmp = StringComparer.OrdinalIgnoreCase;
        Assert.Equal(s.Enrolled.Count, s.Enrolled.Distinct(cmp).Count());      // I2
        Assert.Equal(s.Waitlist.Count, s.Waitlist.Distinct(cmp).Count());      // I2
        Assert.Empty(s.Enrolled.Intersect(s.Waitlist, cmp));                   // I3
    }
}
