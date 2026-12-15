using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using service_TODO_list.Contracts;
using service_TODO_list.Contracts.Responses;

namespace service_TODO_list.Controllers;

[ApiController]
[Route("health")]
public sealed class HealthController(HealthCheckService healthCheckService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<HealthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var report = await healthCheckService.CheckHealthAsync(cancellationToken);

        if (report.Status == HealthStatus.Healthy)
        {
            return Ok(new HealthResponse("UP"));
        }

        var fields = report.Entries
            .Where(entry => entry.Value.Status != HealthStatus.Healthy)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value.Description ?? "Check failed");

        var error = fields.Count > 0
            ? ApiErrorResponse.ServiceUnavailable(fields) 
            : ApiErrorResponse.ServiceUnavailable();
        
        return StatusCode(StatusCodes.Status503ServiceUnavailable, error);
    }
}

