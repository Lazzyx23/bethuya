using Bethuya.LoadTests.Scenarios;
using NBomber.CSharp;

// Default target: Aspire-launched backend
var baseUrl = args.Length > 0 ? args[0] : "https://localhost:7092";
if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var target) ||
    (target.Scheme != Uri.UriSchemeHttp && target.Scheme != Uri.UriSchemeHttps))
{
    Console.Error.WriteLine("Supply an absolute HTTP or HTTPS backend URL.");
    Environment.ExitCode = 2;
    return;
}

Console.WriteLine($"Running load tests against: {baseUrl}");
Console.WriteLine("Ensure Aspire is running: aspire start --project AppHost/AppHost/AppHost.csproj");
Console.WriteLine();

NBomber.Contracts.ScenarioProps[] scenarios;
if (args.Length == 3 && args[1] == "--reads" && Guid.TryParse(args[2], out var eventId))
{
    scenarios =
    [
        EventApiScenario.CreateListScenario(baseUrl, 1250),
        EventApiScenario.CreateReadScenario("active_cycle", $"{baseUrl}/api/planning-cycles/events/{eventId}/active", 1250)
    ];
}
else if (args.Length <= 1)
{
    scenarios =
    [
        EventApiScenario.CreateListScenario(baseUrl),
        EventApiScenario.CreatePostScenario(baseUrl),
        ImageUploadScenario.Create(baseUrl)
    ];
}
else
{
    Console.Error.WriteLine("Usage: Bethuya.LoadTests [baseUrl [--reads existing-event-guid]]");
    Environment.ExitCode = 2;
    return;
}

NBomberRunner
    .RegisterScenarios(scenarios)
    .WithReportFolder("reports")
    .Run();
