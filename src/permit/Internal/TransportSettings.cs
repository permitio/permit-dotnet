using System.Diagnostics.CodeAnalysis;

namespace PermitSDK.Internal;

/// <summary>The time limits, the attempts and the connections of the calls.</summary>
internal sealed record TransportSettings
{
    /// <summary>The time for a call to the API with all its attempts.</summary>
    public TimeSpan ApiLimit { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>The time for a call to the PDP with all its attempts.</summary>
    public TimeSpan PdpLimit { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>The most attempts after the first one.</summary>
    public int MaxRetries { get; init; } = 3;

    /// <summary>
    /// Changes the proxy, TLS and pool settings of the connections to the API, and then those to
    /// the PDP.
    /// </summary>
    public Action<SocketsHttpHandler>? ConfigureHandler { get; init; }

    /// <summary>Returns the wait before an attempt, given the longest one.</summary>
    public Func<TimeSpan, TimeSpan> Jitter { get; init; } = RandomPart;

    public TimeProvider Time { get; init; } = TimeProvider.System;

    /// <summary>
    /// Returns a random part of a wait, so that many clients do not all come back at the same time.
    /// </summary>
    [SuppressMessage("Security", "CA5394", Justification = "A wait is not a secret.")]
    private static TimeSpan RandomPart(TimeSpan longest) => longest * Random.Shared.NextDouble();
}
