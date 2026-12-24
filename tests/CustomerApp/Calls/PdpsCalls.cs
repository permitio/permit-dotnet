using PermitSDK;
using PermitSDK.Api;

internal static class PdpsCalls
{
    public static async Task MakeAsync(PdpsService pdps, CancellationToken stop)
    {
        IAsyncEnumerable<PdpConfigRead> all = pdps.ListAllAsync(new ListOptions(), stop);
        Page<PdpConfigRead> page = await pdps.ListAsync(new ListOptions(), stop);
        PdpDataRefreshResponse refreshedAll = await pdps.RefreshAllAsync(
            new PdpDataRefreshRequest(),
            stop
        );
        PdpDataRefreshResponse refreshed = await pdps.RefreshAsync(
            "pdp-1",
            new PdpDataRefreshRequest(),
            stop
        );
    }
}
