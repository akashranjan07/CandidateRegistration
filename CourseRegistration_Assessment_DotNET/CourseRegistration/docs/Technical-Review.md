# Technical review preparation (optional, not an assessment deliverable)

1. **Why this architecture?** One core service owns a bounded slice and exposes typed results. CLI is only presentation; no persistence layer is required for the fallback. Each choice supports a requirement without unrelated infrastructure.
2. **How prevent overbooking?** Capacity check and insertion happen inside one gate. A concurrent request cannot observe the intermediate state. HashSet prevents duplicates.
3. **What is FIFO in concurrent requests?** Accepted enqueue order under the lock, not caller wall-clock arrival time. Queue only dequeues at the head.
4. **Why re-check prerequisites?** Eligibility can change after waitlisting. Promotion removes ineligible entries and continues to first eligible; the dropped seat remains available if all fail.
5. **What if a learner becomes ineligible after enrollment?** No retroactive revocation, which is out of scope. Any future admission requires eligibility. This assumption is documented.
6. **How are duplicates handled?** Return existing typed status and existing queue position, without creating records or changing order.
7. **Why do drop and promotion share a lock?** A just-freed seat must not be stolen by a fresh request; callers observe only complete transitions.
8. **Why not ConcurrentDictionary alone?** Individual concurrent collection operations cannot guarantee cross-collection capacity, queue order or atomic drop/promotion.
9. **What happens if a waitlisted learner drops?** Drop applies only to enrolled learners, so return NotEnrolled without changes. Cancellation is a possible extension, not required.
10. **Why use Queue plus linear lookup?** One source of truth; bounded workload. A separate membership set increases synchronization obligations and should be justified by measurement.
11. **How prove invariants?** Start with empty state, examine every mutation, and assert post-state in tests. Concurrent tests verify unique admission, no duplicate queue entries and atomic promotion.
12. **What does the lock not guarantee?** Process crashes, multi-instance synchronization, external transactional consistency and exact arrival-time fairness.
13. **How would this go to production?** If requested, transactional persistence, unique keys, per-offering concurrency and external eligibility checks with a consistent snapshot. Do not implement them for this exercise.
14. **How did AI contribute?** Refer to the actual prompt log and files. Explain your own review edits and actual test evidence, not fabricated human actions or test counts.
15. **What can you say about verification?** Only what was actually run. The generated package has static checks, not an executed .NET build. After local execution state the observed results from your TRX and demo.
