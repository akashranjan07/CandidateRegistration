namespace CourseRegistration.Core;

/// <summary>
/// Single-offering service with process-local, in-memory state.
/// All state reads and writes are serialized on one private gate.
/// </summary>
public sealed class CourseRegistrationService : ICourseRegistrationService
{
    private readonly object _gate = new();
    private readonly CourseOffering _offering;
    private readonly Dictionary<string, bool> _eligibility = new(StringComparer.Ordinal);
    private readonly HashSet<string> _enrolled = new(StringComparer.Ordinal);
    private readonly Queue<string> _waitlist = new();

    public CourseRegistrationService(CourseOffering offering, IEnumerable<LearnerSeed> learners)
    {
        ArgumentNullException.ThrowIfNull(offering);
        ArgumentNullException.ThrowIfNull(learners);

        _offering = offering;
        foreach (var learner in learners)
        {
            ArgumentNullException.ThrowIfNull(learner);
            ArgumentException.ThrowIfNullOrWhiteSpace(learner.Id);
            if (!_eligibility.TryAdd(learner.Id, learner.PrerequisiteSatisfied))
                throw new ArgumentException($"Duplicate learner seed: {learner.Id}.", nameof(learners));
        }
    }

    public EnrollmentResult Enroll(string? learnerId)
    {
        lock (_gate)
        {
            if (string.IsNullOrWhiteSpace(learnerId) ||
                !_eligibility.TryGetValue(learnerId, out var eligible))
                return new(EnrollmentStatus.InvalidLearner, "Unknown or invalid learner ID.");

            // Idempotent duplicates report existing membership without any mutation.
            // In particular, an already-waitlisted learner whose eligibility changes
            // stays in the queue until the promotion policy evaluates that entry.
            if (_enrolled.Contains(learnerId))
                return new(EnrollmentStatus.AlreadyEnrolled, "Learner is already enrolled.");

            var position = FindWaitlistPosition(learnerId);
            if (position.HasValue)
                return new(EnrollmentStatus.AlreadyWaitlisted, "Learner is already waitlisted.", position);

            if (!eligible)
                return new(EnrollmentStatus.NotEligible, "Required prerequisite is not satisfied.");

            if (_enrolled.Count < _offering.Capacity)
            {
                _enrolled.Add(learnerId);
                return new(EnrollmentStatus.Enrolled, "Learner enrolled successfully.");
            }

            _waitlist.Enqueue(learnerId);
            return new(EnrollmentStatus.Waitlisted, "Course is full; learner added to waitlist.", _waitlist.Count);
        }
    }

    public DropResult Drop(string? learnerId)
    {
        lock (_gate)
        {
            if (string.IsNullOrWhiteSpace(learnerId) || !_eligibility.ContainsKey(learnerId))
                return NoPromotion(DropStatus.InvalidLearner, "Unknown or invalid learner ID.");

            if (!_enrolled.Remove(learnerId))
                return NoPromotion(DropStatus.NotEnrolled, "Learner is not enrolled; nothing changed.");

            // Drop and promotion share the same critical section. No new enrollment
            // can take the freed seat ahead of an eligible queued learner.
            var skipped = new List<string>();
            while (_waitlist.TryDequeue(out var candidate))
            {
                // Eligibility may have changed since this learner initially joined.
                // Policy: discard ineligible entries, preserving order of all others.
                if (!_eligibility[candidate])
                {
                    skipped.Add(candidate);
                    continue;
                }

                _enrolled.Add(candidate);
                return new(DropStatus.DroppedAndPromoted,
                    $"Learner dropped; {candidate} promoted.",
                    candidate, skipped.AsReadOnly());
            }

            return new(DropStatus.Dropped,
                "Learner dropped; seat remains available.",
                null, skipped.AsReadOnly());
        }
    }

    public CourseStatus GetStatus()
    {
        lock (_gate)
        {
            // Never expose internal mutable collections. Enrollment is unordered;
            // display by ID for deterministic output. Queue order is significant.
            var enrolled = _enrolled.OrderBy(x => x, StringComparer.Ordinal).ToArray();
            return new(_offering, Array.AsReadOnly(enrolled), Array.AsReadOnly(_waitlist.ToArray()));
        }
    }

    /// <summary>
    /// Trusted demo/test input to simulate a changed prerequisite between queueing
    /// and promotion; not a learner-facing registration operation.
    /// </summary>
    public PrerequisiteUpdateStatus SetPrerequisiteSatisfied(string? learnerId, bool satisfied)
    {
        lock (_gate)
        {
            if (string.IsNullOrWhiteSpace(learnerId) || !_eligibility.ContainsKey(learnerId))
                return PrerequisiteUpdateStatus.InvalidLearner;

            _eligibility[learnerId] = satisfied;
            return PrerequisiteUpdateStatus.Updated;
        }
    }

    // Caller must hold _gate. Linear scan is intentional for the bounded prototype:
    // one source of truth for queued membership and deterministic 1-based positions.
    private int? FindWaitlistPosition(string learnerId)
    {
        var position = 1;
        foreach (var queued in _waitlist)
        {
            if (StringComparer.Ordinal.Equals(queued, learnerId))
                return position;
            position++;
        }
        return null;
    }

    private static DropResult NoPromotion(DropStatus status, string message) =>
        new(status, message, null, Array.Empty<string>());
}
