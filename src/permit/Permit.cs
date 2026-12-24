using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using PermitSDK.Models;

namespace PermitSDK
{
    public class Permit
    {
        public const string DEFAULT_PDP_URL = "http://localhost:7766";
        public const string DEFAULT_API_URL = "https://api.permit.io";

        // Each console logger factory keeps a thread, so all clients share one.
        private static readonly ILoggerFactory ConsoleLoggers = LoggerFactory.Create(
            builder => builder.AddConsole()
        );

        public Config Config { get; private set; }
        public Enforcer Enforcer { get; private set; }
        public Api Api { get; private set; }
        public ElementsApi Elements { get; private set; }

        public Permit(
            string token,
            string pdp = DEFAULT_PDP_URL,
            string defaultTenant = "default",
            bool useDefaultTenantIfEmpty = true,
            bool debugMode = false,
            string apiUrl = DEFAULT_API_URL,
            string level = "info",
            string label = "permitio-sdk",
            bool logAsJson = false,
            string projectId = null,
            string envId = null,
            bool raiseErrors = false
        )
        {
            Config = new Config(
                token,
                pdp,
                defaultTenant,
                useDefaultTenantIfEmpty,
                debugMode,
                level,
                label,
                logAsJson,
                apiUrl,
                projectId,
                envId,
                raiseErrors
            );

            ILogger logger = ConsoleLoggers.CreateLogger<Permit>();

            this.Enforcer = new Enforcer(this.Config, this.Config.Pdp, logger);

            this.Api = new Api(this.Config, logger);
            this.Elements = new ElementsApi(
                new NewApiConfig
                {
                    ApiURL = Config.ApiUrl,
                    PdpURL = Config.Pdp,
                    DebugMode = debugMode,
                    Token = token
                }
            );
        }

        public async Task<bool> Check(
            UserKey user,
            string action,
            ResourceInput resource,
            Dictionary<string, string> context = null
        )
        {
            return await Enforcer.Check(user, action, resource, context).ConfigureAwait(false);
        }

        public async Task<bool> Check(
            string user,
            string action,
            string resource,
            Dictionary<string, string> context = null
        )
        {
            return await Enforcer.Check(user, action, resource, context).ConfigureAwait(false);
        }

        public async Task<List<bool>> BulkCheck(
            List<CheckQuery> checks,
            Dictionary<string, string> context = null
        )
        {
            return await Enforcer.BulkCheck(checks, context).ConfigureAwait(false);
        }

        public async Task<List<bool>> BulkCheck(
            List<CheckQueryObj> checks,
            Dictionary<string, string> context = null
        )
        {
            return await Enforcer.BulkCheck(checks, context).ConfigureAwait(false);
        }

        public async Task<List<CheckQueryResult>> BulkCheckVerbose(
            List<CheckQueryObj> checks,
            Dictionary<string, string> context = null
        )
        {
            return await Enforcer.BulkCheckVerbose(checks, context).ConfigureAwait(false);
        }
    }
}
