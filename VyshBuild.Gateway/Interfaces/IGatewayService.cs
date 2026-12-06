using Microsoft.AspNetCore.Http;
using VyshBuild.Gateway.Models;

namespace VyshBuild.Gateway.Interfaces;

public interface IGatewayService
{
    Task<UploadResult> UploadAsync(string studentName, int assignmentId, IFormFile file);
    Task<IReadOnlyList<AnalysisResponse>> GetReportsByAssignmentAsync(int assignmentId);
}