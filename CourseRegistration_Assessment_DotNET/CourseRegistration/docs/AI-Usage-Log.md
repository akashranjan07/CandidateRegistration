# AI prompt and engineering-use record

## Provenance and scope

AI tool: ChatGPT. The source code, tests and documents in this package were generated with AI after the user requested a complete implementation. This log is candid about the level of assistance. It must not be represented as the candidate's independent development or independent review. The candidate should inspect, understand, test and if needed revise the artifacts, then append their own actual decisions and evidence.

## Actual conversation prompts

| ID | Actual user prompt / reference | Relevant AI output summary | Files or decisions informed |
|---|---|---|---|
| P1 | "what needs to be done here give me complete details" (asked with the assessment PDF) | Extracted the seven acceptance criteria, scope, deliverables and suggested timebox; proposed a C# service, FIFO queue, in-memory persistence, typed results, lock, prerequisite revalidation and test cases. | Requirements traceability, Design-Specification.md |
| P2 | "what needs to be done here give me complete details" (repeated request) | Summarized the handoff and noted that the starter and rubric were unavailable; proposed fallback implementation if not supplied. | README.md, scope statement |
| P3 | "proceed with a **complete C#/.NET solution from scratch**" | Generated the standalone solution, CLI, service, automated test source, documentation and verification plan. | All generated project files |

User-provided business rules originate in the assessment PDF. No credentials or sensitive learner data were used; sample IDs are fictional. The user explicitly chose the standalone approach. The AI made the remaining design decisions below. They are not yet the candidate's accepted decisions.

## AI engineering decisions and review

| Suggestion / response summary | AI-side disposition | Reason and influence | Verification status |
|---|---|---|---|
| Minimal .NET in-memory service | Accepted as fallback | User requested C#/.NET from scratch, PDF allows in-memory service; Core and CLI | Static project/layout check; runtime pending |
| FIFO Queue and HashSet for enrolled IDs | Accepted | Queue preserves arrival order; set provides uniqueness; CourseRegistrationService.cs | Source review of duplicate guards and queue transitions; tests pending |
| Additional waitlist membership HashSet and sequence field | Rejected for this slice | Duplicate queue state not needed; linear membership scan, queue order itself is sufficient | Source review; queue-order and duplicate tests pending |
| Directly promote queue head without revalidation | Rejected | Eligibility can change; dequeue and skip ineligible entries | Source review; skip tests pending |
| Separate eligibility service and locking individual collections | Modified | One shared lock for all reads, eligibility changes and mutations avoids partial state and seat stealing | Source review of lock scope; concurrency tests pending |
| Duplicate requests checked after eligibility | Modified | Existing membership is reported first; new admission still requires eligibility; preserves idempotence after changes | Documented, test added; execution pending |
| Expose collections directly | Rejected | Detached read-only snapshots keep caller from mutating state and permit consistent reads | Snapshot test added; execution pending |
| Additional REST API / infrastructure | Rejected | CLI is sufficient, given scope; avoid overengineering | File/project inspection |
| Generate focused automated tests | Accepted | xUnit tests cover acceptance criteria, four concurrency scenarios and boundary behavior | Source and case-count inspection; actual test run pending |
| Claim all tests pass after code generation | Rejected | No SDK installed; no build/test result exists | Environment check captured in Test-Evidence.md |

These are AI-generated implementation choices and observed static checks, not separate invented chat prompts or human verification claims.

## Candidate's independent review and verification (complete before submitting)

For each material AI-assisted change you rely on, record what you personally reviewed, how you challenged the suggestion, and actual test evidence. Keep the original prompt/response summaries above accurate; add any additional prompts actually used.

| Date / prompt ID | Suggestion or file | Your disposition (accepted/edited/rejected) | Reason and exact verification command / result |
|---|---|---|---|
| Pending | Core enrollment/waitlist | Pending | Run tests and inspect state invariants |
| Pending | Drop and promotion | Pending | Run FIFO and prerequisite tests; inspect skipped IDs |
| Pending | Concurrency and snapshots | Pending | Run concurrency tests; review shared lock and snapshot copying |
| Pending | CLI, docs and scope | Pending | Run demo, compare output with expected trace; confirm rubric and assumptions |

Attach actual test logs or references to Test-Evidence.md. Do not sign off on copied/generated results you have not reproduced.
