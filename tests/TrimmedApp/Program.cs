using System.Runtime.CompilerServices;
using PermitTests;

using var samples = new StreamReader(
    typeof(ServiceCalls).Assembly.GetManifestResourceStream("model-samples.json")!
);
var problems = await ServiceCalls.FindProblemsAsync(await samples.ReadToEndAsync());
foreach (var problem in problems)
{
    Console.Error.WriteLine(problem);
}
var kind = RuntimeFeature.IsDynamicCodeSupported ? "trimmed" : "native";
Console.WriteLine($"{kind} on .NET {Environment.Version}: {problems.Count} problems");
return problems.Count == 0 ? 0 : 1;
