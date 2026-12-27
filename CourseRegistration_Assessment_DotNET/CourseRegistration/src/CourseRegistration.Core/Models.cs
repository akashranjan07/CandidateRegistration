namespace CourseRegistration.Core;

/// <summary>One immutable course offering with a single prerequisite.</summary>
public sealed record CourseOffering
{
    public CourseOffering(string id, string name, int capacity, string prerequisite)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(prerequisite);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        Id = id;
        Name = name;
        Capacity = capacity;
        Prerequisite = prerequisite;
    }

    public string Id { get; }
    public string Name { get; }
    public int Capacity { get; }
    public string Prerequisite { get; }
}

/// <summary>Trusted seed input: whether this known learner has completed the one required prerequisite.</summary>
public sealed record LearnerSeed(string Id, bool PrerequisiteSatisfied);

public enum EnrollmentStatus
{
    Enrolled,
    Waitlisted,
    AlreadyEnrolled,
    AlreadyWaitlisted,
    NotEligible,
    InvalidLearner
}

public sealed record EnrollmentResult(
    EnrollmentStatus Status,
    string Message,
    int? WaitlistPosition = null);

public enum DropStatus
{
    Dropped,
    DroppedAndPromoted,
    NotEnrolled,
    InvalidLearner
}

public sealed record DropResult(
    DropStatus Status,
    string Message,
    string? PromotedLearnerId,
    IReadOnlyList<string> SkippedLearnerIds);

public enum PrerequisiteUpdateStatus
{
    Updated,
    InvalidLearner
}

/// <summary>Detached, read-only view captured atomically.</summary>
public sealed record CourseStatus(
    CourseOffering Offering,
    IReadOnlyList<string> EnrolledLearners,
    IReadOnlyList<string> WaitlistedLearners)
{
    public int AvailableSeats => Offering.Capacity - EnrolledLearners.Count;
}
