namespace CourseWaitlist;

/// <summary>
/// Immutable description of the single course offering this service manages.
/// </summary>
public sealed class CourseOffering
{
    public string CourseId { get; }
    public int Capacity { get; }

    /// <summary>Course codes a learner must have completed (ALL of them) to be eligible.</summary>
    public IReadOnlyList<string> Prerequisites { get; }

    public CourseOffering(string courseId, int capacity, IEnumerable<string>? prerequisites = null)
    {
        if (string.IsNullOrWhiteSpace(courseId))
            throw new ArgumentException("Course id is required.", nameof(courseId));
        if (capacity < 1)
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be at least 1.");

        CourseId = courseId.Trim();
        Capacity = capacity;
        Prerequisites = (prerequisites ?? Array.Empty<string>())
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
