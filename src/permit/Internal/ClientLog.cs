using Microsoft.Extensions.Logging;

namespace PermitSDK.Internal;

/// <summary>What a client logs when it is created.</summary>
internal static partial class ClientLog
{
    /// <summary>Logs the addresses, and warns about settings that are likely wrong.</summary>
    public static void Created(ILogger logger, ClientSettings settings)
    {
        var (api, pdp) = (settings.Api, settings.Pdp);
        LogCreated(logger, api.Server, pdp.Server);
        if (api.IsUnencrypted)
        {
            LogUnencrypted(logger, api.Server);
        }
        if (settings.Facts.ViaPdp && pdp.IsCloudPdp)
        {
            LogNoFacts(logger);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Created a client for the API at {Api} and the PDP at {Pdp}."
    )]
    private static partial void LogCreated(ILogger logger, string api, string pdp);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The API address {Api} does not use HTTPS, so the API key is sent unencrypted."
    )]
    private static partial void LogUnencrypted(ILogger logger, string api);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "FactsViaPdp is set, and the cloud PDP does not take facts. Use the address of"
            + " a PDP container."
    )]
    private static partial void LogNoFacts(ILogger logger);
}
