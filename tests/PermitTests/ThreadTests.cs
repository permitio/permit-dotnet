using System.Diagnostics;
using PermitSDK;

namespace PermitTests;

/// <summary>What a client costs before its first call.</summary>
/// <remarks>
/// The test counts the threads of the whole process. So its collection is not parallel, and xunit
/// runs it when no other test does.
/// </remarks>
[CollectionDefinition(nameof(ThreadTests), DisableParallelization = true)]
[Collection(nameof(ThreadTests))]
public class ThreadTests
{
    [Fact]
    public void New_clients_start_no_threads()
    {
        const int Clients = 1000;
        // .NET can start a few of its own at any time.
        const int ThreadsOfTheRuntime = 50;
        using var process = Process.GetCurrentProcess();
        var before = process.Threads.Count;
        var options = new PermitClientOptions { ApiKey = "test-key" };
        var clients = Enumerable.Range(0, Clients).Select(_ => new Permit(options)).ToList();
        process.Refresh();
        Assert.InRange(process.Threads.Count, 1, before + ThreadsOfTheRuntime);
        clients.ForEach(client => client.Dispose());
    }
}
