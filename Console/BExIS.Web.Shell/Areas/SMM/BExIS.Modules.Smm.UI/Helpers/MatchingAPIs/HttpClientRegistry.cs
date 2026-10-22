using System.Net.Http;

namespace BExIS.Modules.Smm.UI.Helpers.MatchingAPIs
{
    public static class HttpClientRegistry
    {
        public static readonly HttpClient SharedClient = new HttpClient();

        static HttpClientRegistry()
        {
            // Set any default configuration for the shared HttpClient here if needed
        }
    }
}