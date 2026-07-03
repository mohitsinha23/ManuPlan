using ManuPlan.CapacityPlanning.Services.Interfaces;

namespace ManuPlan.CapacityPlanning.Services.Implementations
{
    public class WorkExecutionClient : IWorkExecutionClient
    {
        private readonly HttpClient _http;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<WorkExecutionClient> _logger;

        public WorkExecutionClient(
            IHttpClientFactory factory,
            IConfiguration config,
            IHttpContextAccessor httpContextAccessor,
            ILogger<WorkExecutionClient> logger)
        {
            _http = factory.CreateClient();
            _http.BaseAddress = new Uri(config["ServiceUrls:WorkExecution"]!);
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        // Forward the user's Bearer token to WorkExecution
        private void AttachToken()
        {
            var token = _httpContextAccessor.HttpContext?
                .Request.Headers["Authorization"].ToString();

            if (!string.IsNullOrEmpty(token))
            {
                _http.DefaultRequestHeaders.Remove("Authorization");
                _http.DefaultRequestHeaders.Add("Authorization", token);
            }
        }

        public async Task<bool> WorkOrderExistsAsync(Guid woid)
        {
            AttachToken();
            var response = await _http.GetAsync(
                $"/WorkExecution/WorkOrder/GetById/{woid}");
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> WorkOperationExistsAsync(Guid opId)
        {
            AttachToken();
            var response = await _http.GetAsync(
                $"/WorkExecution/WorkOperation/GetById/{opId}");
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> HoldOperationsByWorkCenterAsync(Guid workCenterId)
        {
            try
            {
                AttachToken();

                _logger.LogInformation(
                    "Calling WorkExecution to hold all InProgress " +
                    "operations for WorkCenter {WorkCenterID}",
                    workCenterId);

                var response = await _http.PatchAsync(
                    $"/WorkExecution/WorkOperation/HoldByWorkCenter/{workCenterId}",
                    null);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation(
                        "Successfully held operations for " +
                        "WorkCenter {WorkCenterID}", workCenterId);
                    return true;
                }

                _logger.LogWarning(
                    "WorkExecution returned {Status} when holding " +
                    "operations for WorkCenter {WorkCenterID}",
                    (int)response.StatusCode, workCenterId);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to hold operations for " +
                    "WorkCenter {WorkCenterID}", workCenterId);
                return false;
            }
        }
    }
}
