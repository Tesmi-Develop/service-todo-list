using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using service_TODO_list.Contracts;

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
                entry => entry.Value.Description ?? entry.Value.Exception?.Message ?? "Check failed");

        var error = new ApiErrorResponse(
            Status: StatusCodes.Status503ServiceUnavailable,
            Error: "Service Unavailable",
            Message: "Один или несколько компонентов недоступны",
            Fields: fields.Count > 0 ? fields : null);

        return StatusCode(StatusCodes.Status503ServiceUnavailable, error);
    }
}

public sealed record HealthResponse(string Status);