using System;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;

namespace PermitSDK
{
    /// <summary>Refuses the keys that a server would read as another path.</summary>
    internal static class RequestPath
    {
        // The API has one operation whose own path ends in a slash.
        private const string EmailTemplates = "/email_templates/";
        private const string Space = "%20";

        private static readonly char[] PathEnds = { '\\', '?', '#' };
        private static readonly Regex PercentEscape = new Regex("%[0-9A-Fa-f]{2}");

        internal static void Check(string baseUrl, StringBuilder url)
        {
            foreach (var segment in Segments(baseUrl, url))
            {
                CheckKey(segment);
            }
        }

        /// <summary>Checks an address of the PDP, whose client accepts fewer keys.</summary>
        internal static void CheckForPdp(string baseUrl, StringBuilder url)
        {
            foreach (var segment in Segments(baseUrl, url))
            {
                CheckKey(segment);
                RefuseIf(ProblemForPdp(segment), ", which this client does not send");
            }
        }

        internal static void CheckKey(string key) => RefuseIf(ProblemOf(key));

        /// <summary>
        /// Puts back the spaces at the end of the address. On .NET 11, <see cref="Uri"/> drops them
        /// if the address has a letter outside ASCII.
        /// </summary>
        internal static void KeepLastSpaces(
            HttpClient client, HttpRequestMessage request, string url
        )
        {
            var address = request.RequestUri;
            if (
                !url.EndsWith(Space, StringComparison.Ordinal)
                || (!address.IsAbsoluteUri && client.BaseAddress == null)
            )
            {
                return;
            }
            if (!address.IsAbsoluteUri)
            {
                address = new Uri(client.BaseAddress, address);
            }
            var spaces = url.Substring(WithoutLastSpaces(url).Length);
            request.RequestUri = new Uri(
                WithoutLastSpaces(address.AbsoluteUri) + spaces,
                new UriCreationOptions { DangerousDisablePathAndQueryCanonicalization = true }
            );
        }

        private static string[] Segments(string baseUrl, StringBuilder url)
        {
            var baseLength = baseUrl == null ? 0 : baseUrl.TrimEnd('/').Length;
            var path = url.ToString(baseLength, url.Length - baseLength).Split('?')[0];
            if (path.EndsWith(EmailTemplates, StringComparison.Ordinal))
            {
                path = path.TrimEnd('/');
            }
            return path.TrimStart('/').Split('/').Select(Uri.UnescapeDataString).ToArray();
        }

        private static string ProblemOf(string key)
        {
            switch (key)
            {
                case null:
                    return null;
                case "":
                    return "is empty";
                case ".":
                case "..":
                    return "has a dot segment, which means another path";
                default:
                    return key.Contains('/')
                        ? "holds a slash, which servers read as the end of the key"
                        : null;
            }
        }

        private static string ProblemForPdp(string key)
        {
            if (key.IndexOfAny(PathEnds) >= 0)
            {
                return "holds one of \\ ? #";
            }
            if (key.Any(char.IsControl))
            {
                return "holds a control character";
            }
            if (PercentEscape.IsMatch(key))
            {
                return "holds a percent escape such as %2F";
            }
            return key.EndsWith(';') ? "ends with a semicolon" : null;
        }

        private static void RefuseIf(string problem, string reason = "")
        {
            if (problem != null)
            {
                throw new ArgumentException(
                    $"A key in the path of the request {problem}{reason}."
                );
            }
        }

        private static string WithoutLastSpaces(string address)
        {
            while (address.EndsWith(Space, StringComparison.Ordinal))
            {
                address = address.Substring(0, address.Length - Space.Length);
            }
            return address;
        }
    }
}

namespace PermitSDK.OpenAPI
{
    public partial class PermitClient
    {
        partial void PrepareRequest(
            HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder
        ) => RequestPath.Check(_baseUrl, urlBuilder);

        partial void PrepareRequest(HttpClient client, HttpRequestMessage request, string url) =>
            RequestPath.KeepLastSpaces(client, request, url);
    }
}

namespace PermitSDK.PDP.OpenAPI
{
    public partial class PermitClient
    {
        partial void PrepareRequest(
            HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder
        ) => RequestPath.CheckForPdp(_baseUrl, urlBuilder);

        partial void PrepareRequest(HttpClient client, HttpRequestMessage request, string url) =>
            RequestPath.KeepLastSpaces(client, request, url);
    }
}

namespace PermitSDK.NewAPI
{
    public partial class PermitClient
    {
        partial void PrepareRequest(
            HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder
        ) => RequestPath.Check(_baseUrl, urlBuilder);

        partial void PrepareRequest(HttpClient client, HttpRequestMessage request, string url) =>
            RequestPath.KeepLastSpaces(client, request, url);
    }
}
