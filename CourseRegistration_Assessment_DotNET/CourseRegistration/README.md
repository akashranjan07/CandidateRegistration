# Course Registration — focused AI-assisted engineering assessment

A minimal, single-offering .NET backend and CLI implementing enrollment, FIFO waitlisting, dropping and automatic promotion. No frontend, API server, database or identity integration is required.

**Verification status:** implementation and automated test source are included (25 facts + 17 theory cases = 42 intended test cases). Run the commands below before submitting and record the actual results; xUnit discovery/output is authoritative.

## Prerequisites

- .NET 10 SDK (not merely the runtime).
- A terminal (PowerShell, Command Prompt, macOS/Linux shell). Use the SDK appropriate for your operating system.
- NuGet connectivity on first restore (the CLI and Core have no third-party dependencies; the test project uses xUnit).
- Optional: Visual Studio or VS Code with C# tooling compatible with .NET 10.

The target framework is a single setting in Directory.Build.props. If your supplied tooling requires another SDK, make a deliberate target/package compatibility change and rerun all tests rather than editing blindly.

Install the SDK from Microsoft's .NET download page: https://dotnet.microsoft.com/download
Check your installation:

```bash
dotnet --version
dotnet --list-sdks
```

## Quick start

Extract the ZIP and open a terminal in the CourseRegistration folder (where CourseRegistration.sln is located).

```bash
dotnet restore CourseRegistration.sln
dotnet build CourseRegistration.sln --configuration Release --no-restore
dotnet test CourseRegistration.sln --configuration Release --no-build --logger "trx;LogFileName=assessment.trx" --results-directory TestResults
dotnet run --project src/CourseRegistration.Cli --configuration Release --no-build -- --demo
```

The TRX file in TestResults is your real test execution evidence. Record the SDK version, build result, discovered/passed/failed test counts, and the demo output in docs/Test-Evidence.md. If a command fails, fix the reported error and rerun; the expected count is 42 cases and xUnit discovery/output is the authority.

To run the interactive CLI:

```bash
dotnet run --project src/CourseRegistration.Cli --configuration Release --no-build
```

| Command | Description |
|---|---|
| enroll 1 | Attempt enrollment |
| drop 1 | Drop an enrolled learner and promote earliest eligible waiter |
| status | Display available seats, enrolled IDs, FIFO waitlist |
| prerequisite 4 false | Trusted demo-only input: mark candidate 4 as no longer eligible |
| prerequisite 4 true | Restore candidate 4's eligibility |
| help | Show available commands |
| exit | Exit the process; data is ephemeral |

Demo course SE101 has capacity 6 and stores candidates 1 through 20 in process-local memory. Candidates 8, 9, and 17 fail the prerequisite; all other candidates are initially eligible. IDs are exact and case-sensitive. A waitlist position is 1-based and may change in subsequent operations.

## Expected demo sequence (not observed runtime output)

| Step | Operation | Expected status / result | Enrolled | Queue |
|---:|---|---|---|---|
| 1 | Initial | 6 free seats | [] | [] |
| 2 | Enroll 1, 2, 3, 4 | All Enrolled | 1, 2, 3, 4 | [] |
| 3 | Enroll 3 again | AlreadyEnrolled | 1, 2, 3, 4 | [] |
| 4 | Enroll 8 | NotEligible | 1, 2, 3, 4 | [] |
| 5 | Drop 1 | Dropped; seat remains available | 2, 3, 4 | [] |
| 6 | Set 4 ineligible; enroll 5 | Updated; Enrolled | 2, 3, 4, 5 | [] |
| 7 | Drop 2 | Dropped; seat remains available | 3, 4, 5 | [] |
| 8 | Drop 2 again | NotEnrolled; no mutation | 3, 4, 5 | [] |

Final status: 3 available seats, enrolled 3, 4, and 5, empty queue. Candidate 4 remains enrolled because prerequisite changes do not retroactively revoke enrollment.

## Project map

- src/CourseRegistration.Core: immutable configuration, result contracts and thread-safe registration service.
- src/CourseRegistration.Cli: optional deterministic demo and interactive CLI; delegates all business decisions to Core.
- tests/CourseRegistration.Tests: focused unit and concurrent-operation tests.
- docs/Design-Specification.md: business rules, architecture, invariants, API and acceptance traceability.
- docs/AI-Usage-Log.md: actual user prompts and AI contribution; candidate verification still required.
- docs/Limitations.md: trade-offs and within-scope follow-up risks.
- docs/Test-Evidence.md: actual environment evidence, execution commands, manual checks and fields to complete.
- docs/Technical-Review.md: suggested technical review preparation (not required to submit).

## Submission checklist

- [ ] Confirm there is no required starter project or alternate framework.
- [ ] Obtain and assess against Course-Registration-Rubric-Score.md if supplied.
- [ ] Review and understand the source and assumptions personally; modify if appropriate.
- [ ] Successfully restore, build, run all automated tests and inspect demo.
- [ ] Complete AI-use record with actual human decisions and verification evidence.
- [ ] Complete Test-Evidence.md with real results and relevant TRX output.
- [ ] Submit source, tests, design, AI-use record, README and limitations together; exclude bin/obj, secrets and unrelated infrastructure.

## Scope

One immutable offering per service instance. Only enrollment, waitlisting and drop/promotion are implemented. The trusted prerequisite update is a demo/test seam to reproduce eligibility changes, not a learner-facing feature. No lifetime ban on re-enrollment after a drop; a new request follows normal admission rules.

The assessment PDF refers to a starter repository and Course-Registration-Rubric-Score.md. Neither was available for this implementation. The PDF allows the minimal in-memory fallback, but the actual rubric and starter conventions have not been reviewed.
