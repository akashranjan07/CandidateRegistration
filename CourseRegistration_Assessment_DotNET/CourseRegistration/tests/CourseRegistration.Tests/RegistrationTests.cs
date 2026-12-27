using CourseRegistration.Core;
using Xunit;

namespace CourseRegistration.Tests;

public sealed class RegistrationTests
{
    private static CourseRegistrationService Create(int capacity = 1) =>
        new(new CourseOffering("TEST", "Test course", capacity, "P1"),
            Enumerable.Range(1, 20)
                .Select(candidateNumber => new LearnerSeed(
                    candidateNumber.ToString(),
                    candidateNumber is not (8 or 9 or 17))));

    private static void AssertState(CourseRegistrationService service,
        string[] enrolled, string[] waiting, int available)
    {
        var state = service.GetStatus();
        Assert.Equal<string>(enrolled, state.EnrolledLearners);
        Assert.Equal<string>(waiting, state.WaitlistedLearners);
        Assert.Equal(available, state.AvailableSeats);
        Assert.InRange(state.EnrolledLearners.Count, 0, state.Offering.Capacity);
        Assert.Equal(state.EnrolledLearners.Count, state.EnrolledLearners.Distinct().Count());
        Assert.Equal(state.WaitlistedLearners.Count, state.WaitlistedLearners.Distinct().Count());
        Assert.Empty(state.EnrolledLearners.Intersect(state.WaitlistedLearners));
        if (state.AvailableSeats > 0) Assert.Empty(state.WaitlistedLearners);
    }

    [Fact]
    public void EligibleLearner_WithAvailableSeat_IsEnrolled()
    {
        var service = Create(2);
        var result = service.Enroll("1");
        Assert.Equal(EnrollmentStatus.Enrolled, result.Status);
        Assert.Null(result.WaitlistPosition);
        AssertState(service, new[] { "1" }, Array.Empty<string>(), 1);
    }

    [Fact]
    public void LastSeat_IsFilledWithoutOverbooking()
    {
        var service = Create(2);
        service.Enroll("1");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("2").Status);
        AssertState(service, new[] { "1", "2" }, Array.Empty<string>(), 0);
    }

    [Fact]
    public void FullOffering_QueuesEligibleLearnersInArrivalOrder()
    {
        var service = Create();
        service.Enroll("1");
        var first = service.Enroll("3");
        var second = service.Enroll("2");
        Assert.Equal(EnrollmentStatus.Waitlisted, first.Status);
        Assert.Equal<int?>(1, first.WaitlistPosition);
        Assert.Equal<int?>(2, second.WaitlistPosition);
        AssertState(service, new[] { "1" }, new[] { "3", "2" }, 0);
    }

    [Fact]
    public void DuplicateEnrolledLearner_DoesNotConsumeAnotherSeat()
    {
        var service = Create(2);
        service.Enroll("1");
        Assert.Equal(EnrollmentStatus.AlreadyEnrolled, service.Enroll("1").Status);
        AssertState(service, new[] { "1" }, Array.Empty<string>(), 1);
    }

    [Fact]
    public void DuplicateWaitlistedLearner_PreservesPosition()
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        service.Enroll("3");
        var duplicate = service.Enroll("2");
        Assert.Equal(EnrollmentStatus.AlreadyWaitlisted, duplicate.Status);
        Assert.Equal<int?>(1, duplicate.WaitlistPosition);
        AssertState(service, new[] { "1" }, new[] { "2", "3" }, 0);
    }

    [Theory]
    [InlineData("8", false)]
    [InlineData("8", true)]
    [InlineData("9", false)]
    [InlineData("9", true)]
    [InlineData("17", false)]
    [InlineData("17", true)]
    public void IneligibleLearner_IsNeverAdded(string candidateId, bool full)
    {
        var service = Create();
        if (full) service.Enroll("1");
        Assert.Equal(EnrollmentStatus.NotEligible, service.Enroll(candidateId).Status);
        AssertState(service, full ? new[] { "1" } : Array.Empty<string>(),
            Array.Empty<string>(), full ? 0 : 1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("UNKNOWN")]
    [InlineData("a")]
    public void InvalidEnrollmentRequest_DoesNotChangeExistingState(string? id)
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        Assert.Equal(EnrollmentStatus.InvalidLearner, service.Enroll(id).Status);
        AssertState(service, new[] { "1" }, new[] { "2" }, 0);
    }

    [Fact]
    public void Drop_WithEmptyWaitlist_FreesSeat()
    {
        var service = Create();
        service.Enroll("1");
        var result = service.Drop("1");
        Assert.Equal(DropStatus.Dropped, result.Status);
        Assert.Null(result.PromotedLearnerId);
        Assert.Empty(result.SkippedLearnerIds);
        AssertState(service, Array.Empty<string>(), Array.Empty<string>(), 1);
    }

    [Fact]
    public void Drop_PromotesEarliestNotAlphabeticalLearner_AndPreservesRemainder()
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("4");
        service.Enroll("2");
        service.Enroll("3");
        var first = service.Drop("1");
        Assert.Equal(DropStatus.DroppedAndPromoted, first.Status);
        Assert.Equal("4", first.PromotedLearnerId);
        Assert.Empty(first.SkippedLearnerIds);
        AssertState(service, new[] { "4" }, new[] { "2", "3" }, 0);
        Assert.Equal("2", service.Drop("4").PromotedLearnerId);
        AssertState(service, new[] { "2" }, new[] { "3" }, 0);
    }

    [Fact]
    public void Promotion_SkipsAndRemovesIneligibleHead()
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        service.Enroll("3");
        service.Enroll("4");
        Assert.Equal(PrerequisiteUpdateStatus.Updated, service.SetPrerequisiteSatisfied("2", false));

        var result = service.Drop("1");

        Assert.Equal(DropStatus.DroppedAndPromoted, result.Status);
        Assert.Equal("3", result.PromotedLearnerId);
        Assert.Equal<string>(new[] { "2" }, result.SkippedLearnerIds);
        AssertState(service, new[] { "3" }, new[] { "4" }, 0);
        Assert.Equal(EnrollmentStatus.NotEligible, service.Enroll("2").Status);
    }

    [Fact]
    public void Promotion_SkipsAllIneligibleLearners_AndLeavesFreeSeat()
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        service.Enroll("3");
        service.SetPrerequisiteSatisfied("2", false);
        service.SetPrerequisiteSatisfied("3", false);

        var result = service.Drop("1");

        Assert.Equal(DropStatus.Dropped, result.Status);
        Assert.Null(result.PromotedLearnerId);
        Assert.Equal<string>(new[] { "2", "3" }, result.SkippedLearnerIds);
        AssertState(service, Array.Empty<string>(), Array.Empty<string>(), 1);
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("4").Status);
    }

    [Fact]
    public void EligibilityRestoredBeforePromotion_AllowsOriginalQueuePosition()
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        service.Enroll("3");
        service.SetPrerequisiteSatisfied("2", false);
        service.SetPrerequisiteSatisfied("2", true);
        Assert.Equal("2", service.Drop("1").PromotedLearnerId);
        AssertState(service, new[] { "2" }, new[] { "3" }, 0);
    }

    [Fact]
    public void RemovedIneligibleLearner_CanReapplyAtTailOnceEligible()
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        service.Enroll("3");
        service.Enroll("4");
        service.SetPrerequisiteSatisfied("2", false);
        service.Drop("1");
        service.SetPrerequisiteSatisfied("2", true);
        Assert.Equal<int?>(2, service.Enroll("2").WaitlistPosition);
        AssertState(service, new[] { "3" }, new[] { "4", "2" }, 0);
    }

    [Fact]
    public void DuplicateAfterEligibilityChange_ReportsExistingQueueEntry()
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        service.SetPrerequisiteSatisfied("2", false);
        Assert.Equal(EnrollmentStatus.AlreadyWaitlisted, service.Enroll("2").Status);
        AssertState(service, new[] { "1" }, new[] { "2" }, 0);
        Assert.Equal(DropStatus.Dropped, service.Drop("1").Status);
        AssertState(service, Array.Empty<string>(), Array.Empty<string>(), 1);
    }

    [Fact]
    public void AdmissionEligibilityChange_DoesNotRetroactivelyEvictLearner()
    {
        var service = Create();
        service.Enroll("1");
        service.SetPrerequisiteSatisfied("1", false);
        AssertState(service, new[] { "1" }, Array.Empty<string>(), 0);
        service.Drop("1");
        Assert.Equal(EnrollmentStatus.NotEligible, service.Enroll("1").Status);
    }

    [Fact]
    public void RepeatedDrop_DoesNotPromoteAnotherLearner()
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        service.Enroll("3");
        service.Drop("1");
        var duplicate = service.Drop("1");
        Assert.Equal(DropStatus.NotEnrolled, duplicate.Status);
        Assert.Null(duplicate.PromotedLearnerId);
        Assert.Empty(duplicate.SkippedLearnerIds);
        AssertState(service, new[] { "2" }, new[] { "3" }, 0);
    }

    [Fact]
    public void DroppingWaitlistedLearner_IsNotACancellation_AndDoesNothing()
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        Assert.Equal(DropStatus.NotEnrolled, service.Drop("2").Status);
        AssertState(service, new[] { "1" }, new[] { "2" }, 0);
    }

    [Fact]
    public void KnownButUnregisteredLearner_CannotDrop()
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        Assert.Equal(DropStatus.NotEnrolled, service.Drop("3").Status);
        AssertState(service, new[] { "1" }, new[] { "2" }, 0);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("UNKNOWN")]
    public void InvalidDrop_DoesNotChangeState(string? id)
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        Assert.Equal(DropStatus.InvalidLearner, service.Drop(id).Status);
        AssertState(service, new[] { "1" }, new[] { "2" }, 0);
    }

    [Fact]
    public void LearnerCanEnrollAgainAfterDropping()
    {
        var service = Create();
        service.Enroll("1");
        service.Drop("1");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("1").Status);
        AssertState(service, new[] { "1" }, Array.Empty<string>(), 0);
    }

    [Fact]
    public void DroppedLearnerReappliesAtTail_WhenCourseIsFull()
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        service.Enroll("3");
        service.Drop("1");
        Assert.Equal<int?>(2, service.Enroll("1").WaitlistPosition);
        AssertState(service, new[] { "2" }, new[] { "3", "1" }, 0);
    }

    [Fact]
    public void Snapshot_IsDetachedFromFutureChanges()
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        var before = service.GetStatus();

        service.Drop("1");

        Assert.Equal<string>(new[] { "1" }, before.EnrolledLearners);
        Assert.Equal<string>(new[] { "2" }, before.WaitlistedLearners);
        AssertState(service, new[] { "2" }, Array.Empty<string>(), 0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Offering_RejectsNonPositiveCapacity(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = new CourseOffering("TEST", "Test course", capacity, "P1");
        });
    }

    [Fact]
    public void Seed_RejectsDuplicateLearnerIds()
    {
        Assert.Throws<ArgumentException>(() =>
        {
            _ = new CourseRegistrationService(new CourseOffering("TEST", "Test", 1, "P1"),
                new[] { new LearnerSeed("1", true), new LearnerSeed("1", false) });
        });
    }

    [Fact]
    public void UnknownPrerequisiteUpdate_IsRejected()
    {
        var service = Create();
        Assert.Equal(PrerequisiteUpdateStatus.InvalidLearner, service.SetPrerequisiteSatisfied("Z", true));
        Assert.Equal(EnrollmentStatus.InvalidLearner, service.Enroll("Z").Status);
        AssertState(service, Array.Empty<string>(), Array.Empty<string>(), 1);
    }

    [Fact]
    public async Task ConcurrentDistinctRequests_ForLastSeat_AdmitExactlyOne()
    {
        var ids = Enumerable.Range(1, 24).Select(n => $"L{n:00}").ToArray();
        var service = new CourseRegistrationService(
            new CourseOffering("TEST", "Test course", 1, "P1"),
            ids.Select(id => new LearnerSeed(id, true)));
        var start = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = ids.Select(id => Task.Run(async () =>
        {
            await start.Task;
            return service.Enroll(id);
        })).ToArray();
        start.SetResult(true);
        var results = await Task.WhenAll(tasks);

        Assert.Single(results, r => r.Status == EnrollmentStatus.Enrolled);
        Assert.Equal(ids.Length - 1, results.Count(r => r.Status == EnrollmentStatus.Waitlisted));
        var state = service.GetStatus();
        Assert.Single(state.EnrolledLearners);
        Assert.Equal(0, state.AvailableSeats);
        Assert.Equal<int>(Enumerable.Range(1, ids.Length - 1),
            results.Where(r => r.Status == EnrollmentStatus.Waitlisted)
                .Select(r => r.WaitlistPosition!.Value).OrderBy(p => p));
        Assert.Equal<string>(ids.OrderBy(x => x),
            state.EnrolledLearners.Concat(state.WaitlistedLearners).OrderBy(x => x));
    }

    [Fact]
    public async Task ConcurrentDuplicateRequests_CreateSingleQueueEntry()
    {
        var service = Create();
        service.Enroll("1");
        var start = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = Enumerable.Range(0, 20).Select(_ => Task.Run(async () =>
        {
            await start.Task;
            return service.Enroll("2");
        })).ToArray();
        start.SetResult(true);
        var results = await Task.WhenAll(tasks);

        Assert.Single(results, r => r.Status == EnrollmentStatus.Waitlisted);
        Assert.Equal(19, results.Count(r => r.Status == EnrollmentStatus.AlreadyWaitlisted));
        AssertState(service, new[] { "1" }, new[] { "2" }, 0);
    }

    [Fact]
    public async Task ConcurrentDropAndNewEnrollment_CannotBypassExistingWaitlist()
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        var start = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var drop = Task.Run(async () => { await start.Task; return service.Drop("1"); });
        var enroll = Task.Run(async () => { await start.Task; return service.Enroll("3"); });
        start.SetResult(true);
        await Task.WhenAll(drop, enroll);

        Assert.Equal("2", (await drop).PromotedLearnerId);
        Assert.Equal(EnrollmentStatus.Waitlisted, (await enroll).Status);
        AssertState(service, new[] { "2" }, new[] { "3" }, 0);
    }

    [Fact]
    public async Task ConcurrentDuplicateDrops_PromoteOnlyOneLearner()
    {
        var service = Create();
        service.Enroll("1");
        service.Enroll("2");
        service.Enroll("3");
        var start = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = Enumerable.Range(0, 12).Select(_ => Task.Run(async () =>
        {
            await start.Task;
            return service.Drop("1");
        })).ToArray();
        start.SetResult(true);
        var results = await Task.WhenAll(tasks);

        Assert.Single(results, x => x.Status == DropStatus.DroppedAndPromoted);
        Assert.Equal(11, results.Count(x => x.Status == DropStatus.NotEnrolled));
        AssertState(service, new[] { "2" }, new[] { "3" }, 0);
    }
}
