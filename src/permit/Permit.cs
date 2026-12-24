using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The Permit client. Create one for the whole application. It can be used by many threads.
/// </summary>
/// <remarks>
/// <see cref="WithScope"/> and <see cref="WithTimeout"/> return clients that share the connections
/// of this one. Disposing such a client ends its own calls and those of the clients that were made
/// from it, and no others. Disposing this one closes the connections, and so ends the calls of all.
/// </remarks>
public class Permit : IDisposable
{
    private readonly Caller caller;

    /// <summary>Creates a client. This sends no request.</summary>
    /// <param name="options">
    /// The settings. The client reads them only here. A setting that is null comes from its
    /// environment variable, if it has one.
    /// </param>
    /// <param name="loggerFactory">Receives the logs. Without it there are none.</param>
    /// <exception cref="ArgumentException">
    /// The API key is missing, or a setting is not valid. The message names the option or the
    /// environment variable.
    /// </exception>
    public Permit(PermitClientOptions options, ILoggerFactory? loggerFactory = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        var settings = ClientSettings.From(options, Environment.GetEnvironmentVariable);
        var logger = (loggerFactory ?? NullLoggerFactory.Instance).CreateLogger("PermitSDK");
        caller = new Caller(settings, logger);
        ClientLog.Created(logger, settings);
    }

    /// <summary>
    /// Creates a client without settings, for test doubles. A method that the double does not
    /// override throws <see cref="InvalidOperationException"/>.
    /// </summary>
    protected Permit()
        : this(Caller.OfTestDouble) { }

    private Permit(Caller caller)
    {
        this.caller = caller;
    }

    /// <summary>The user sets and resource sets of an environment.</summary>
    public virtual ConditionSetsService ConditionSets => new(caller);

    /// <summary>
    /// Creates a client with the settings of the environment variables <c>PERMIT_API_KEY</c>,
    /// <c>PERMIT_API_URL</c> and <c>PERMIT_PDP_URL</c>. Only the first one is required.
    /// </summary>
    /// <param name="loggerFactory">Receives the logs. Without it there are none.</param>
    /// <returns>The client.</returns>
    /// <exception cref="ArgumentException">
    /// <c>PERMIT_API_KEY</c> is missing, or a variable is not valid.
    /// </exception>
    public static Permit FromEnvironment(ILoggerFactory? loggerFactory = null) =>
        new(new PermitClientOptions(), loggerFactory);

    /// <summary>
    /// Returns the project and the environment that calls to the Permit API act on. They are those
    /// of <see cref="WithScope"/> or of the options, and otherwise those of the API key. The first
    /// call that needs those of the key asks the API, and the client keeps the answer.
    /// </summary>
    /// <remarks>
    /// This checks the API key only if neither the options nor <see cref="WithScope"/> name a
    /// project, and only until it first succeeds. After that, and with a given project, it sends
    /// nothing.
    /// </remarks>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The scope.</returns>
    /// <exception cref="PermitException">The API gave no scope.</exception>
    public virtual Task<Scope> GetScopeAsync(CancellationToken cancellationToken = default) =>
        caller.GetScopeAsync(cancellationToken);

    /// <summary>
    /// Returns a client whose calls to the Permit API act on another project and environment. This
    /// sends no request, so it does not check that the API key can reach them. The PDP does not
    /// follow: it always decides with the data of the environment of its own API key.
    /// </summary>
    /// <param name="project">The key or ID of the project.</param>
    /// <param name="environment">The key or ID of the environment.</param>
    /// <returns>A client that shares the connections of this one.</returns>
    /// <exception cref="ArgumentException">
    /// A key cannot be one part of a path, such as a blank one, <c>..</c> or one with a slash.
    /// </exception>
    public virtual Permit WithScope(string project, string environment)
    {
        ClientSettings.CheckKey(project, nameof(project));
        ClientSettings.CheckKey(environment, nameof(environment));
        return new Permit(
            caller.WithScope(new Scope { Project = project, Environment = environment })
        );
    }

    /// <summary>
    /// Returns a client with another time limit, for calls to the Permit API and to the PDP.
    /// </summary>
    /// <param name="timeout">
    /// The longest time for a whole call, from a millisecond to a day.
    /// </param>
    /// <returns>A client that shares the connections and the scope of this one.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The time limit is not in that range.
    /// </exception>
    public virtual Permit WithTimeout(TimeSpan timeout) =>
        new(caller.WithTimeout(ClientSettings.CheckLimit(timeout, nameof(timeout))));

    /// <summary>
    /// Closes the connections of the client. A call in progress or a later one throws
    /// <see cref="ObjectDisposedException"/>.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Closes the connections of the client.</summary>
    /// <param name="disposing">True when <see cref="Dispose()"/> calls it.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            caller.Dispose();
        }
    }
}
