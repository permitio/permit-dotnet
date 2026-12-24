using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using PermitSDK.NewAPI;

public class EmbeddedLoginContentRequestOutput
{
    public Dictionary<string, string> Content { get; set; }
    public string Error { get; set; }
    public int ErrorCode { get; set; }
    public string RedirectUrl { get; set; }
    public string Token { get; set; }
    public string Extra { get; set; }

}

public class NewApiConfig
{
    public static readonly string DefaultApiUrl = "https://api.permit.io";
    public static readonly string DefaultPdpUrl = "http://localhost:7000";
    public string ApiURL { get; set; }
    public string PdpURL { get; set; }
    public bool DebugMode { get; set; }
    public string Token { get; set; }
}


namespace PermitSDK
{
    public class ElementsApi
    {
        private readonly LoginClient _client;

        public ElementsApi(NewApiConfig config)
        {
            var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", config.Token);
            _client = new LoginClient(config.ApiURL, httpClient);
        }

        public ElementsApi() : this(new NewApiConfig
        {
            ApiURL = NewApiConfig.DefaultApiUrl,
            PdpURL = NewApiConfig.DefaultPdpUrl
        })
        {
        }

        public async Task<EmbeddedLoginContentRequestOutput> LoginAs(string userId, string tenantId)
        {
            var userLogin = new UserLoginRequestInput();
            userLogin.User_id = userId;
            userLogin.Tenant_id = tenantId;
            var response = await _client.Login_AsAsync(userLogin).ConfigureAwait(false);
            var output = new EmbeddedLoginContentRequestOutput();
            output.Content = new Dictionary<string, string>();
            output.Content.Add("url", response.Redirect_url);
            output.Error = response.Error;
            output.ErrorCode = response.Error_code;
            output.RedirectUrl = response.Redirect_url;
            output.Token = response.Token;
            output.Extra = response.Extra;
            return output;
        }

    }
}
