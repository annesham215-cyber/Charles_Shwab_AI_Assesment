namespace CourseWaitlist;

/// <summary>
/// Read-only view of what each learner has completed. Eligibility is evaluated against
/// this source every time it matters (join time AND promotion time), so records that change
/// while a learner waits are honoured.
/// Implementations must be fast and must not call back into <see cref="EnrollmentService"/>,
/// because they are invoked while the service's lock is held.
/// </summary>
public interface IStudentRecords
{
    /// <summary>Returns the course codes the learner has completed (empty if unknown).</summary>
    IReadOnlySet<string> GetCompletedCourses(string learnerId);
}

/// <summary>Simple thread-safe in-memory implementation used by the demo and the tests.</summary>
public sealed class InMemoryStudentRecords : IStudentRecords
{
    private readonly object _gate = new();
    private readonly Dictionary<string, HashSet<string>> _completed = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Replaces the learner's completed-course set.</summary>
    public void SetCompleted(string learnerId, params string[] courses)
    {
        lock (_gate)
        {
            _completed[learnerId.Trim()] = new HashSet<string>(courses, StringComparer.OrdinalIgnoreCase);
        }
    }

    public IReadOnlySet<string> GetCompletedCourses(string learnerId)
    {
        lock (_gate)
        {
            return _completed.TryGetValue(learnerId, out var set)
                ? new HashSet<string>(set, StringComparer.OrdinalIgnoreCase)   // defensive copy
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
    }
}
