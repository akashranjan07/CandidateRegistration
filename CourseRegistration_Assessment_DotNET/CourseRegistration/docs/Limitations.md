# Limitations and follow-up risks

| Limitation | Impact | Follow-up only if scope changes |
|---|---|---|
| One immutable offering per service | No multi-offering coordination | Introduce offering-specific instances/storage when required |
| In-memory state | Restart loses registrations | Use starter's persistent transaction model if required |
| One process-level lock | No cross-process consistency; all operations serialized | Per-offering transactions and uniqueness constraints in a persistent implementation |
| FIFO defined by accepted enqueue order | No promise of ordering concurrent requests by their external timestamps | Persist an authoritative transactional sequence if required |
| Single prerequisite boolean | No external prerequisite provider or policy rules | Integrate a provider only when the business requires it; keep check atomic with admission |
| Skip-and-remove | Newly eligible learner must apply again after being skipped | Confirm user-facing policy with stakeholders if ambiguity exists |
| Eligibility changes after admission | Existing learners are not retroactively expelled | Introduce explicit revocation workflow only if required |
| No waitlist cancellation operation | Dropping a waiting learner is NotEnrolled | Separate cancellation if future requirements include it |
| Linear waitlist scan | O(w) membership/position cost | Add carefully tested index if profiling shows need |
| No authentication | IDs are trusted inputs, not authorized identities | Add authentication only at a real integration boundary |
| No SDK in authoring environment | Compile, package restore and tests not executed | Run README commands on .NET 10, keep evidence and fix any failures |
| Starter and scorecard unavailable | Cannot confirm starter conventions or rubric-specific scoring | Obtain them before submission if applicable |

No production resilience, distributed coordination or deployment is asserted. The prototype's concurrency guarantee is limited to normal operations on a shared instance.
