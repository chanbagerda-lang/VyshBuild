using Microsoft.AspNetCore.Mvc;
using VyshBuild.Gateway.Interfaces;

namespace VyshBuild.Gateway.Controllers;

[ApiController]
[Route("api/gateway/assignments")]
public class SummaryController : ControllerBase
{
    private readonly IGatewayService _service;

    public SummaryController(IGatewayService service)
    {
        _service = service;
    }
    [HttpGet("{assignmentId:int}/summary")]
    public async Task<IActionResult> GetSummary(int assignmentId)
    {
        if (assignmentId <= 0)
        {
            return BadRequest("Номер задания должен быть положительным.");
        }
        try
        {
            var reports = await _service.GetReportsByAssignmentAsync(assignmentId);

            return Ok(new
            {
                AssignmentId = assignmentId,
                TotalReports = reports.Count,
                Successful = reports.Count(report => report.IsSuccessful),
                Failed = reports.Count(report => !report.IsSuccessful)
            });
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, "Analysis недоступен.");
        }
    }
}