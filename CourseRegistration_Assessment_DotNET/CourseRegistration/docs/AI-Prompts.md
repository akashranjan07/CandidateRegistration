# AI Prompts Used in This Solution

This file records the user prompts that directed the AI-assisted changes in this workspace. It includes user requests only; IDE context, system instructions and tool calls are not prompts authored by the user. The agent used for every entry was **GitHub Copilot**; no specialized handoff agent was used.

| ID | User prompt | Agent used | Response summary |
|---|---|---|---|
| P-01 | `at line number 45 use switch expression rather than switch case` | GitHub Copilot | Replaced the CLI command switch statement with a switch expression and verified the CLI project build. |
| P-02 | `in course cli, when project starts create in memory cache with storing details of 20 candidates, out of candidate 8 , 9 and 17 candidate fails prerequisite` | GitHub Copilot | Added 20 process-local candidates to CLI startup data and marked candidates 8, 9, and 17 as prerequisite-ineligible. Updated the demo to use numeric IDs. |
| P-03 | `please update all unit test cases and documentation files accordingly` | GitHub Copilot | Updated unit-test fixtures and candidate IDs; expanded prerequisite coverage; updated README, design, test-evidence, and static-verification documentation. |
| P-04 | `create a A design specification describing the service boundary, relevant data/API design, enrollment and capacity invariants, waitlist-promotion rule, concurrency or persistence approach, and key assumptions or tradeoffs. Keep it proportionate to this bounded feature. for this solution` | GitHub Copilot | Updated `docs/Design-Specification.md` with service boundaries, data/API design, invariants, promotion policy, concurrency, persistence, assumptions, and tradeoffs. |
| P-05 | `generate a file which shows what AI Prompt were used in this solution` | GitHub Copilot | Created this `docs/AI-Prompts.md` file to record prompts and their implementation summaries. |
| P-06 | `create all possible unit test cases for above course registration solution` | GitHub Copilot | Added `AdditionalRegistrationTests.cs` covering constructor validation, invalid inputs, eligibility transitions, waitlist promotion, result metadata, snapshots, candidate seeding, and edge cases. The suite reached 78 passing tests. |
| P-07 | `Implement the plan: Expand Course Registration Unit Coverage` | GitHub Copilot | Executed and verified the unit-test expansion plan. The complete solution build succeeded and all 78 tests passed. |

## Verification

The implementation was validated during the AI-assisted session with the following results:

- Solution build: successful.
- Unit tests: 78 passed, 0 failed, 0 skipped.
- CLI demo: completed successfully using candidates 1 through 20.
- Agent used: GitHub Copilot for all recorded prompts; no specialized handoff agent was used.

