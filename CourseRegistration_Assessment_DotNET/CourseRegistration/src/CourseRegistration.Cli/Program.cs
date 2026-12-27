using CourseRegistration.Core;

var candidates = Enumerable.Range(1, 20)
    .Select(candidateNumber => new LearnerSeed(
        candidateNumber.ToString(),
        candidateNumber is not (8 or 9 or 17)))
    .ToArray();

var service = new CourseRegistrationService(
    new CourseOffering("SE101", "Software Engineering", 6, "INTRO-CS"),
    candidates);

if (args.Length == 1 && args[0] == "--demo")
{
    Console.WriteLine("Deterministic registration demonstration");
    ShowStatus();
    Enroll("1");
    Enroll("2");
    Enroll("3");
    Enroll("4");
    Enroll("3"); // duplicate queue request
    Enroll("8"); // prerequisite failure
    Drop("1");   // 3 promoted (FIFO)
    SetPrerequisite("4", false);
    Enroll("5"); // queued behind 4
    Drop("2");   // 4 skipped, 5 promoted
    Drop("2");   // invalid repeated drop
    ShowStatus();
    return;
}

if (args.Length != 0)
{
    Console.Error.WriteLine("Usage: dotnet run --project src/CourseRegistration.Cli -- [--demo]");
    Environment.ExitCode = 2;
    return;
}

Console.WriteLine("Course registration | SE101 | Capacity: 2 | Candidates 1-20; 8, 9, and 17 ineligible");
Console.WriteLine("Commands: enroll ID | drop ID | status | prerequisite ID true/false | help | exit");
while (true)
{
    Console.Write("> ");
    var line = Console.ReadLine();
    if (line is null) break;

    var tokens = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    if (tokens.Length == 0) continue;

    Action? command = tokens[0].ToLowerInvariant() switch
    {
        "enroll" when tokens.Length == 2 => () => Enroll(tokens[1]),
        "drop" when tokens.Length == 2 => () => Drop(tokens[1]),
        "status" when tokens.Length == 1 => ShowStatus,
        "prerequisite" when tokens.Length == 3 && bool.TryParse(tokens[2], out var value) =>
            () => SetPrerequisite(tokens[1], value),
        "exit" when tokens.Length == 1 => null,
        "help" when tokens.Length == 1 =>
            () => Console.WriteLine("enroll 1 | drop 1 | status | prerequisite 4 false | exit"),
        _ => () => Console.WriteLine("Invalid command. Type help.")
    };

    if (command is null) return;
    command();
}

void Enroll(string id)
{
    var result = service.Enroll(id);
    Console.WriteLine($"enroll {id}: {result.Status} — {result.Message}" +
        (result.WaitlistPosition is int position ? $" Position: {position}." : ""));
}

void Drop(string id)
{
    var result = service.Drop(id);
    Console.WriteLine($"drop {id}: {result.Status} — {result.Message}" +
        (result.SkippedLearnerIds.Count > 0
            ? $" Skipped: {string.Join(", ", result.SkippedLearnerIds)}."
            : ""));
}

void SetPrerequisite(string id, bool value) =>
    Console.WriteLine($"prerequisite {id} {value}: {service.SetPrerequisiteSatisfied(id, value)}");

void ShowStatus()
{
    var state = service.GetStatus();
    Console.WriteLine($"Course: {state.Offering.Id}; capacity: {state.Offering.Capacity}; available: {state.AvailableSeats}");
    Console.WriteLine($"Enrolled: [{string.Join(", ", state.EnrolledLearners)}]");
    Console.WriteLine($"Waitlist: [{string.Join(", ", state.WaitlistedLearners)}]");
}
