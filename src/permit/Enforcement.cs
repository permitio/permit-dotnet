using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PermitSDK.Models;
using PermitSDK.PDP.OpenAPI;

public class PermissionCheckException : Exception
{
    public PermissionCheckException() { }

    public PermissionCheckException(string message)
        : base(message) { }
}

public class CreateResourceException : Exception
{
    public CreateResourceException() { }

    public CreateResourceException(string message)
        : base(message) { }
}

namespace PermitSDK
{
    public interface IResource
    {
        public string type { get; }
        public string id { get; }
        public string tenant { get; }
        public IDictionary<string, dynamic> attributes { get; }
        public IDictionary<string, string> context { get; }
    }

    /// <summary>
    /// Implements Permit Enforcer using API checks against PDP sidecar.
    /// </summary>
    public class Enforcer
    {
        string Url;
        string CheckURI = "/allowed";
        string BulkCheckURI = "/allowed/bulk";
        Config Config;
        readonly HttpClient _pdp_http_client;
        ILogger logger;
        public JsonSerializerOptions options { get; private set; }

        private PermitClient _permit_pdp_client;

        public Enforcer(Config config, string url = Permit.DEFAULT_PDP_URL, ILogger logger = null)
        {
            this.Url = url.TrimEnd('/');
            this.Config = config;
            _pdp_http_client = CreatePdpHttpClient(new Uri(Url));
            ApiKeyHeader.Add(_pdp_http_client.DefaultRequestHeaders, config.Token);
            _pdp_http_client.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json")
            );
            _permit_pdp_client = new PermitClient(Url, _pdp_http_client);

            this.options = new JsonSerializerOptions();
            this.options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            this.logger = logger ?? NullLogger.Instance;
        }

        // Only the configured PDP answers a check, and a loopback PDP is reached without a proxy.
        private static HttpClient CreatePdpHttpClient(Uri url)
        {
            // On .NET 8, IsLoopback is false for a localhost in capitals. Host is in small letters.
            var isLoopback = url.IsLoopback || url.Host == "localhost";
            var handler = new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                UseProxy = !isLoopback
            };
            return new HttpClient(handler) { BaseAddress = url };
        }

        /// <inheritdoc />
        public async Task<bool> Check(
            UserKey user,
            string action,
            ResourceInput resource,
            Dictionary<string, string> context = null
        )
        {
            var normalizedResource = ResourceInput.Normalize(resource, Config);
            var parameters = new Dictionary<string, object>
            {
                { "user", user },
                { "action", action },
                { "resource", normalizedResource },
            };
            if (context != null)
                parameters.Add("context", context);

            var serializedResources = JsonSerializer.Serialize(parameters, options);
            using var httpContent = new StringContent(
                serializedResources,
                Encoding.UTF8,
                "application/json"
            );

            try
            {
                using var response = await _pdp_http_client
                    .PostAsync(Url + CheckURI, httpContent)
                    .ConfigureAwait(false);
                if (response.StatusCode == HttpStatusCode.OK)
                {
                    var responseContent = await response
                        .Content.ReadAsStringAsync()
                        .ConfigureAwait(false);
                    if (Config.DebugMode)
                    {
                        logger.LogInformation("PDP check completed");
                    }
                    return DecisionReader.ReadDecision(responseContent);
                }
                else
                {
                    if (Config.RaiseErrors)
                    {
                        var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        throw new PermitApiException(
                            $"PDP returned HTTP {(int)response.StatusCode}. Check the PDP URL.",
                            (int)response.StatusCode,
                            body,
                            null,
                            null
                        );
                    }
                    logger.LogError("PDP check returned HTTP {Status}", (int)response.StatusCode);
                    return false;
                }
            }
            catch (HttpRequestException error) when (Config.RaiseErrors)
            {
                throw new HttpRequestException(
                    "Cannot reach the PDP. Check its URL and that the service is running.",
                    error,
                    error.StatusCode
                );
            }
            catch (Exception error) when (!Config.RaiseErrors)
            {
                logger.LogError("PDP check failed with {ErrorType}", error.GetType().Name);
                return false;
            }
        }

        public async Task<bool> Check(
            string user,
            string action,
            string resource,
            Dictionary<string, string> context = null
        )
        {
            var resourceObject = ResourceInput.ResourceFromString(resource);
            var userKey = new UserKey(user);
            return await Check(userKey, action, resourceObject, context).ConfigureAwait(false);
        }

        public Dictionary<string, object> BuildCheckInput(
            IUserKey user,
            string action,
            ResourceInput resource,
            Dictionary<string, string> context = null
        )
        {
            var normalizedResource = ResourceInput.Normalize(resource, Config);
            context ??= new Dictionary<string, string>();

            var parameters = new Dictionary<string, object>
            {
                { "user", user },
                { "action", action },
                { "resource", normalizedResource },
                { "context", context },
            };
            return parameters;
        }

        public async Task<List<bool>> BulkCheck(
            List<CheckQuery> checks,
            Dictionary<string, string> context = null
        )
        {
            var inputs = new List<CheckQueryObj>();
            foreach (var check in checks)
            {
                var input = new CheckQueryObj(
                    new UserKey(check.user),
                    check.action,
                    ResourceInput.ResourceFromString(check.resource),
                    check.context
                );
                inputs.Add(input);
            }
            return await BulkCheck(inputs, context).ConfigureAwait(false);
        }

        // returns each check result with its query
        public async Task<List<CheckQueryResult>> BulkCheckVerbose(
            List<CheckQueryObj> checks,
            Dictionary<string, string> context = null
        )
        {
            var results = new List<CheckQueryResult>();
            var decisions = await BulkCheck(checks, context).ConfigureAwait(false);
            for (int i = 0; i < checks.Count; i++)
            {
                results.Add(new CheckQueryResult(checks[i], decisions[i]));
            }
            return results;
        }

        private static List<bool> DenyEach(int checks) => Enumerable.Repeat(false, checks).ToList();

        // The context of the check wins over the shared one, as in the Node, Python and Go SDKs.
        private static Dictionary<string, string> CombineContexts(
            Dictionary<string, string> shared,
            Dictionary<string, string> own
        )
        {
            var combined = new Dictionary<string, string>();
            foreach (var context in new[] { shared, own })
            {
                if (context == null)
                {
                    continue;
                }
                foreach (var entry in context)
                {
                    combined[entry.Key] = entry.Value;
                }
            }
            return combined;
        }

        /// <summary>Checks several permissions with one request.</summary>
        /// <param name="checks">The checks. Each can have its own context.</param>
        /// <param name="context">
        /// The context of all checks. Where a check has a value for the same name, that value wins.
        /// </param>
        /// <returns>One decision for each check, in the same order.</returns>
        public async Task<List<bool>> BulkCheck(
            List<CheckQueryObj> checks,
            Dictionary<string, string> context = null
        )
        {
            var inputs = new List<Dictionary<string, object>>();
            foreach (var check in checks)
            {
                var input = BuildCheckInput(
                    check.user,
                    check.action,
                    check.resource,
                    CombineContexts(context, check.context)
                );
                inputs.Add(input);
            }

            try
            {
                var serializeBulkCheck = JsonSerializer.Serialize(inputs, options);
                using var httpContent = new StringContent(
                    serializeBulkCheck,
                    Encoding.UTF8,
                    "application/json"
                );
                using var response = await _pdp_http_client
                    .PostAsync(Url + BulkCheckURI, httpContent)
                    .ConfigureAwait(false);

                if (response.StatusCode == HttpStatusCode.OK)
                {
                    var responseContent = await response
                        .Content.ReadAsStringAsync()
                        .ConfigureAwait(false);
                    if (Config.DebugMode)
                    {
                        this.logger.LogInformation(
                            "Performing bulk check for {Count} queries", checks.Count
                        );
                    }
                    return DecisionReader.ReadDecisions(responseContent, inputs.Count);
                }
                else
                {
                    this.logger.LogError(
                        "Got {Status} status code while performing bulk check",
                        response.StatusCode
                    );
                    if (this.Config.RaiseErrors)
                    {
                        var responseContent = await response
                            .Content.ReadAsStringAsync()
                            .ConfigureAwait(false);
                        throw new PermitApiException(
                            $"Got {response.StatusCode} status code while performing bulk check",
                            (int)response.StatusCode,
                            responseContent,
                            null,
                            null
                        );
                    }
                    return DenyEach(inputs.Count);
                }
            }
            catch (Exception error) when (!Config.RaiseErrors)
            {
                logger.LogError("PDP bulk check failed with {ErrorType}", error.GetType().Name);
                return DenyEach(inputs.Count);
            }
        }

        public async Task<IDictionary<string, _UserPermissionsResult>> GetUserPermissions(
            PDP.OpenAPI.User user,
            string[] tenants = null,
            string[] resources = null,
            string[] resourceTypes = null
        )
        {
            var input = new UserPermissionsQuery()
            {
                User = user,
                Tenants = tenants,
                Resources = resources,
                Resource_types = resourceTypes,
            };
            try
            {
                return await _permit_pdp_client.Get_User_Permissions_user_permissions_postAsync(
                    "Bearer " + this.Config.Token,
                    input,
                    null
                ).ConfigureAwait(false);
            }
            catch (PermitApiException error) when (!Config.RaiseErrors)
            {
                logger.LogError("PDP permissions returned HTTP {Status}", error.StatusCode);
                return new Dictionary<string, _UserPermissionsResult>();
            }
        }

        public async Task<IDictionary<string, _UserPermissionsResult>> GetUserPermissions(
            string user,
            string[] tenants = null,
            string[] resources = null,
            string[] resourceTypes = null
        )
        {
            var userKey = new PermitSDK.PDP.OpenAPI.User() { Key = user };
            return await GetUserPermissions(userKey, tenants, resources, resourceTypes)
                .ConfigureAwait(false);
        }
    }
}
