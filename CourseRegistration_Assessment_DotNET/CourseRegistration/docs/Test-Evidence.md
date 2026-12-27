# Verification and test evidence

## Verified environment findings

- The workspace is configured for .NET 10 and builds successfully in Visual Studio/.NET SDK tooling.
- `RegistrationTests` and `AdditionalRegistrationTests` provide 78 xUnit test cases covering normal, invalid, boundary, promotion, snapshot and concurrency behavior.
- The complete test run passed: 78 passed, 0 failed, 0 skipped.

## Reproduce runtime evidence

Run in the extracted project root:

```bash
dotnet --info
dotnet restore CourseRegistration.sln
dotnet build CourseRegistration.sln -c Release --no-restore
dotnet test CourseRegistration.sln -c Release --no-build --logger "trx;LogFileName=assessment.trx" --results-directory TestResults
dotnet run --project src/CourseRegistration.Cli -c Release --no-build -- --demo
```

Run a concurrency subset if you want to repeat it under contention:

```bash
dotnet test CourseRegistration.sln -c Release --no-build --filter "FullyQualifiedName~Concurrent"
```

| Verification | Observed result (candidate to complete) |
|---|---|
| Date / operating system / SDK | Visual Studio 2026; .NET 10.0.14 test host |
| Restore | Completed as part of build/test validation |
| Build | Passed |
| Test discovery / passed / failed / skipped | 78 / 78 / 0 / 0 |
| Concurrency subset | Included in the complete run; all passed |
| Demo | Passed; final state is enrolled 3, 4, 5 with 3 available seats and an empty queue |
| TRX file / command output | CLI demo output verified; generate TRX with the command above when archiving evidence |
| Candidate review / modifications | Updated unit tests and documentation for candidates 1–20; candidates 8, 9, and 17 are ineligible |

## Manual state checks

The deterministic demo uses candidates 1 through 20, with candidates 8, 9, and 17 failing the prerequisite. With the current capacity of 6, its final state is enrolled candidates 3, 4, and 5, three available seats and an empty queue. Candidate 4 remains enrolled after its prerequisite is changed because eligibility changes do not retroactively revoke enrollment. The repeated drop of candidate 2 must not change the state.

Additional interactive checks (start a new process for a clean state):
- enroll 8, enroll 9, or enroll 17 -> NotEligible, no state change.
- enroll 1 twice -> Enrolled then AlreadyEnrolled.
- drop Z / drop 2 before candidate 2 registers -> InvalidLearner / NotEnrolled.
- enroll candidates 1 through 7 -> candidates 1 through 6 enrolled, candidate 7 waitlisted.
- prerequisite 7 false; drop 1 -> candidate 7 is skipped and the seat remains available.
- status -> verify enrolled and waitlisted IDs, available seats, and FIFO order.

Record actual outputs and compare with expected results. Report anomalies honestly; fix them before submission.

## Static package check

The accompanying Static-Verification.txt records file/reference, test count, and archive-content checks run in the authoring environment. These structural checks do not prove compilation or behavior.
