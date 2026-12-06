using Microsoft.AspNetCore.Mvc;
using VyshBuild.Gateway.Interfaces;
using VyshBuild.Gateway.Models;

namespace VyshBuild.Gateway.Controllers;

[ApiController]
[Route("api/gateway")]
public class GatewayController : ControllerBase
{
    private readonly IGatewayService _gatewayService;

    public GatewayController(IGatewayService gatewayService)
    {
        _gatewayService = gatewayService;
    }
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload(
        [FromForm] string studentName,
        [FromForm] int assignmentId,
        IFormFile file)
    {
        try
        {
            UploadResult result = await _gatewayService.UploadAsync(studentName, assignmentId, file);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, "Storage или Analysis недоступен.");
        }
    }
    [HttpGet("assignments/{assignmentId}/reports")]
    public async Task<IActionResult> GetReports(int assignmentId)
    {
        try
        {
            IReadOnlyList<AnalysisResponse> reports = await _gatewayService.GetReportsByAssignmentAsync(assignmentId);
            return Ok(reports);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, "Analysis недоступен.");
        }
    }
}