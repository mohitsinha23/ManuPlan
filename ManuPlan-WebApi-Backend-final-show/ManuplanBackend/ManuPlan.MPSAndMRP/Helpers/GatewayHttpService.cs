using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ManuPlan.MPSAndMRP.Helpers
{
    public class GatewayHttpService : IGatewayHttpService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<GatewayHttpService>
            _logger;

        public GatewayHttpService(
            HttpClient httpClient,
            ILogger<GatewayHttpService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<T> GetAsync<T>(
            string endpoint,
            string token)
        {
            try
            {
                _httpClient.DefaultRequestHeaders
                    .Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer", token);

                var response = await _httpClient
                    .GetAsync(endpoint);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "GET {Endpoint} failed " +
                        "with status {Status}",
                        endpoint,
                        response.StatusCode);
                    return default;
                }

                var content = await response.Content
                    .ReadAsStringAsync();

                return JsonSerializer.Deserialize<T>(
                    content,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive
                            = true
                    });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error calling GET {Endpoint}",
                    endpoint);
                return default;
            }
        }

        public async Task<TResponse>
            PostAsync<TRequest, TResponse>(
                string endpoint,
                TRequest data,
                string token)
        {
            try
            {
                _httpClient.DefaultRequestHeaders
                    .Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer", token);

                var json = JsonSerializer.Serialize(
                    data);
                var content = new StringContent(
                    json,
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient
                    .PostAsync(endpoint, content);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "POST {Endpoint} failed " +
                        "with status {Status}",
                        endpoint,
                        response.StatusCode);
                    return default;
                }

                var responseContent = await response
                    .Content.ReadAsStringAsync();

                return JsonSerializer.Deserialize<
                    TResponse > (
                    responseContent,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive
                            = true
                    });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error calling POST {Endpoint}",
                    endpoint);
                return default;
            }
        }
    }
}