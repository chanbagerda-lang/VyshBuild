using Microsoft.AspNetCore.Mvc;
using VyshBuild.Analysis.Interfaces;
using VyshBuild.Analysis.Models;

namespace VyshBuild.Analysis.Controllers;

[ApiController]
[Route("api/analysis")]
public class AnalysisController : ControllerBase
{
    private readonly IAnalysisService _analysisService;

    public AnalysisController(IAnalysisService analysisService)
    {
        _analysisService = analysisService;
    }

    [HttpPost("analyze")]
    public async Task<IActionResult> Analyze(Guid artifactId, int assignmentId, string studentName = "")
    {
        try
        {
            AnalysisReport report = await _analysisService.AnalyzeAsync(artifactId, assignmentId, studentName);
            return Ok(report);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, "Не удалось получить файл из Storage.");
        }
    }

    [HttpGet("assignments/{assignmentId}/reports")]
    public async Task<IActionResult> GetReports(int assignmentId)
    {
        if (assignmentId <= 0)
        {
            return BadRequest("Номер задания должен быть положительным.");
        }
        IReadOnlyList<AnalysisReport> reports = await _analysisService.GetReportsByAssignmentAsync(assignmentId);
        return Ok(reports);
    }
}