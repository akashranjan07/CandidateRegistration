# Design specification: course waitlist

## 1. Objective and service boundary

Implement one course offering's enrollment, drop and FIFO waitlist-promotion workflow. The service accepts a known candidate ID, determines eligibility and current membership, and atomically changes registration state. It returns explicit business outcomes, not HTTP statuses. The CLI starts with 20 in-memory candidates (`1`–`20`); candidates `8`, `9`, and `17` fail the prerequisite. The current CLI offering has capacity 6. The CLI demonstrates the service and does not own business logic.

Assumption: the bounded feature needs one offering, one prerequisite and process-local state. No database, HTTP API, identity integration, configurable policy engine or multi-offering catalog is required.

## 2. Architecture and dependency direction

```mermaid
flowchart TD
    CLI[CLI / demo] --> Contract[ICourseRegistrationService]
    Contract --> Service[CourseRegistrationService]
    Service --> State[Private in-memory state under one gate]
    State --> Enrolled[HashSet: enrolled IDs]
    State --> Waitlist[Queue: waiting IDs]
    State --> Learners[Dictionary: prerequisite state]
    Tests[xUnit tests] --> Service
```

Core has no NuGet dependencies. The CLI and xUnit project reference Core. The concrete service exposes a trusted eligibility-update seam for the demo/test fixture only. No repository abstraction is necessary for this small persistence-free slice.

## 3. Data model

| Type / collection | Fields / characteristics | Purpose |
|---|---|---|
| CourseOffering | Id, Name, Capacity, Prerequisite; get-only properties | Immutable single-offering configuration; capacity must be positive |
| LearnerSeed | Id, PrerequisiteSatisfied | Trusted input indicating completion of the offering's sole required prerequisite |
| Dictionary&lt;string,bool&gt; | Known IDs to current eligibility | Independent input state for re-checking prerequisites |
| HashSet&lt;string&gt; | Unique enrolled IDs | Fast membership checks and authoritative seat occupancy |
| Queue&lt;string&gt; | IDs in successful queue-insertion order | FIFO, authoritative waitlist membership |
| CourseStatus | Offering, read-only lists, AvailableSeats | Consistent detached snapshot |
| EnrollmentResult | Status, message, optional 1-based position | Typed enrollment outcome |
| DropResult | Status, message, optional promoted ID, skipped IDs | Typed drop and promotion outcome |

The course association is implicit because a service instance represents exactly one offering. No timestamps or sequence columns are required: the queue preserves order. Enrollment display sorts IDs ordinally for repeatability, independent of queue fairness. IDs are nonblank, exact and case-sensitive. Seed data is copied and duplicate seeds rejected; no mutable internal collections are exposed.

## 4. Business decisions

| Decision | Policy / rationale |
|---|---|
| Prerequisite | A known learner is eligible when its trusted boolean is true (models completion of the course's named prerequisite). No external system or configurable engine. |
| Admission | Verify eligibility on every new registration request and every promotion. Existing membership is returned first for duplicate requests, even if eligibility has subsequently changed; no new enrollment happens. |
| Full course | Every eligible uniquely registered learner is appended to the queue once. |
| FIFO | First eligible entry in accepted enqueue order is promoted. Concurrent arrival order is the order operations acquire the gate, not wall-clock timestamps. |
| Ineligible queue head | Remove and report skipped entries during promotion. Continue in FIFO order until an eligible learner is found or queue empties. A removed learner may apply again at the tail once eligible. |
| Eligibility changes | Trusted demo/test setter shares the gate; does not immediately alter membership. Existing enrollment is not retroactively revoked; future admissions and promotions re-check. |
| Drop | Only an enrolled learner can drop. A waitlisted learner cannot cancel via Drop; return NotEnrolled without mutation. |
| Re-enrollment | One active registration per learner, not a lifetime prohibition. After dropping, new requests follow ordinary admission rules. |
| Unknown / blank IDs | Return typed InvalidLearner. Invalid course/seed configuration is programmer error at startup (exception). |
| Capacity | Positive, fixed for the instance; no dynamic resizing. |
| Persistence | In-memory and process-local; data is lost at exit. |

## 5. Service contract

```csharp
EnrollmentResult Enroll(string? learnerId);
DropResult Drop(string? learnerId);
CourseStatus GetStatus();
```

Concrete demo/test seam: SetPrerequisiteSatisfied(string? learnerId, bool satisfied). Unknown IDs are rejected rather than created.

Enrollment statuses: Enrolled, Waitlisted, AlreadyEnrolled, AlreadyWaitlisted, InvalidLearner, NotEligible. Drop statuses: Dropped, DroppedAndPromoted, NotEnrolled, InvalidLearner. Each result includes a readable message, with queue position or promotion/skip details when relevant. There are no exceptions for ordinary business rejection. Calls are synchronous and CPU/memory-only.

### Enrollment flow

```mermaid
flowchart TD
    A[Acquire gate] --> B{Known ID?}
    B -- No --> C[InvalidLearner; unchanged]
    B -- Yes --> D{Enrolled or queued?}
    D -- Yes --> E[Already status; unchanged]
    D -- No --> F{Eligible?}
    F -- No --> G[NotEligible; unchanged]
    F -- Yes --> H{Seat free?}
    H -- Yes --> I[Add to enrollment]
    H -- No --> J[Append once to FIFO queue]
    C --> Z[Release gate and return]
    E --> Z
    G --> Z
    I --> Z
    J --> Z
```

### Drop and promotion flow

```mermaid
flowchart TD
    A[Acquire gate] --> B{Known ID?}
    B -- No --> X[InvalidLearner; unchanged]
    B -- Yes --> C{Enrolled?}
    C -- No --> Y[NotEnrolled; unchanged]
    C -- Yes --> D[Remove enrollment]
    D --> E{Queue nonempty?}
    E -- No --> F[Dropped; seat available]
    E -- Yes --> G[Dequeue oldest entry]
    G --> H{Still eligible?}
    H -- No --> I[Record skipped ID]
    I --> E
    H -- Yes --> J[Add to enrollment; report promotion]
    J --> Z[Release gate and return]
    F --> Z
    X --> Z
    Y --> Z
```

## 6. Invariants and reasoning

Initially enrollment and waitlist are empty. Every completed mutable operation preserves:

1. 0 <= enrolled count <= capacity.
2. Each learner occurs at most once in the enrollment set and the waitlist.
3. Enrollment and waitlist are disjoint.
4. Every queued/enrolled ID is a known learner.
5. Every **new admission** satisfies the prerequisite at the point of admission. Later prerequisite changes do not retroactively modify admitted learners.
6. If a seat is free, the queue is empty. Any nonempty queue implies the offering is full.
7. Queue order is FIFO by enqueue order; only the head is dequeued. Eligibility removal never reorders survivors.
8. Invalid and duplicate operations change neither enrollment nor queue.

Preservation argument: Enroll checks both memberships before mutation. If capacity is available, it adds one eligible entry with no backlog (invariant 6); otherwise it appends once. Drop first removes exactly one enrolled entry or returns without mutation. The resulting single freed seat is filled with the first eligible queue entry, if any. Entries skipped for ineligibility are discarded. If no eligible entry exists, the queue is exhausted and capacity remains available. A queued learner cannot already be enrolled, by invariants 2-3. All operations execute under one lock, so these transition arguments also apply to their serial ordering under contention.

## 7. Concurrency and consistency

One private object gate serializes Enroll, Drop, GetStatus and the prerequisite setter. Drop and promotion share one critical section; no fresh enroll can steal a just-freed seat. Snapshot creation is protected by the same gate and returns read-only copies. No I/O, awaits, callbacks or queue exposure occurs while holding the gate. Normal business operations return clear results with no partial changes visible to callers. Catastrophic process failure / memory exhaustion is not recoverable by this in-memory prototype.

Concurrent fairness is linearized by lock acquisition; CLR locks do not guarantee wall-clock arrival order. The FIFO guarantee begins once entries have been appended. Process-level synchronization does not coordinate multiple processes or instances. In a persistent service, the equivalent operations need transaction isolation/locking and database constraints, but that is not implemented here.

## 8. Complexity and alternatives

- Enrollment membership: expected O(1), waitlist membership/position O(w), where w is queue length.
- Enqueue: O(1) amortized.
- Drop: O(k + 1) expected, k skipped ineligible queue entries.
- Status: O(e log e + w), for sorted enrollment and detached queue projection.
- Memory: O(n + e + w) for known learners, enrolled learners and queue.

A second HashSet for waitlist membership could reduce membership check cost but would duplicate queue state and introduce synchronization/integrity risk. One queue is proportionate. An actual database, HTTP API, multi-offering service and policy engine are beyond scope.

## 9. Testing and acceptance traceability

The xUnit suite in `tests/CourseRegistration.Tests/RegistrationTests.cs` and `AdditionalRegistrationTests.cs` covers admission, capacity, duplicate requests, prerequisite failures for candidates 8/9/17, invalid configuration and operations, FIFO promotion, snapshots, result contracts and concurrent operations. The current verified run contains 78 passing tests.

| PDF acceptance criterion | Implementation | Representative automated tests |
|---|---|---|
| 1. Available capacity + prerequisite | Enroll, eligibility dictionary | EligibleLearner_WithAvailableSeat_IsEnrolled; LastSeat_IsFilledWithoutOverbooking |
| 2. Full capacity, unique waitlist and enrollment | HashSet + FIFO queue, duplicate guard | FullOffering_QueuesEligibleLearnersInArrivalOrder; DuplicateEnrolledLearner_DoesNotConsumeAnotherSeat; DuplicateWaitlistedLearner_PreservesPosition |
| 3. Drop + earliest eligible promotion | Drop critical section, dequeue loop | Drop_PromotesEarliestNotAlphabeticalLearner_AndPreservesRemainder; Drop_WithEmptyWaitlist_FreesSeat |
| 4. Eligibility failure and skip policy | New admission check and promotion revalidation | IneligibleLearner_IsNeverAdded; Promotion_SkipsAndRemovesIneligibleHead; Promotion_SkipsAllIneligibleLearners_AndLeavesFreeSeat |
| 5. Invalid/repeated operations maintain state | Result types, early return | InvalidEnrollmentRequest_DoesNotChangeExistingState; RepeatedDrop_DoesNotPromoteAnotherLearner; InvalidDrop_DoesNotChangeState; DroppingWaitlistedLearner_IsNotACancellation_AndDoesNothing |
| 6. Focused tests and concurrency | xUnit tests, shared lock | ConcurrentDistinctRequests_ForLastSeat_AdmitExactlyOne; ConcurrentDuplicateRequests_CreateSingleQueueEntry; ConcurrentDropAndNewEnrollment_CannotBypassExistingWaitlist; ConcurrentDuplicateDrops_PromoteOnlyOneLearner |
| 7. AI use and independent verification | AI log, static review, candidate run instructions | See AI-Usage-Log.md and Test-Evidence.md |

The tests also cover restored eligibility, new requests after drop, invalid configuration, invalid prerequisite update and detached snapshots. Tests assert resulting membership, available seats and queue order in addition to result codes.

## 10. Scope and risks

See Limitations.md. A working prototype is the desired deliverable, not a complete registration platform. State is intentionally lost when the process exits; a future persistent implementation would need transactional storage and cross-process locking.
