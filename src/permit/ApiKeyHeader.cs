using System;
using System.Net.Http.Headers;

namespace PermitSDK
{
    internal static class ApiKeyHeader
    {
        /// <exception cref="ArgumentException">An HTTP header can't hold the key.</exception>
        internal static void Add(HttpRequestHeaders headers, string token)
        {
            try
            {
                headers.Add("Authorization", "Bearer " + token);
            }
            catch (FormatException)
            {
                // The caught error repeats the key, so it isn't the inner exception of this one.
                throw new ArgumentException(
                    "The API key can't be sent in an HTTP header. "
                        + "Check it for line breaks, quotes and commas.",
                    nameof(token)
                );
            }
        }
    }
}
