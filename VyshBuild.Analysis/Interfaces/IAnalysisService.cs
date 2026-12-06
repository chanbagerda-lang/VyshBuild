using VyshBuild.Analysis.Models;

namespace VyshBuild.Analysis.Interfaces;

public interface IAnalysisService
{
    Task<AnalysisReport> AnalyzeAsync(Guid artifactId, int assignmentId, string studentName = "");
    Task<IReadOnlyList<AnalysisReport>> GetReportsByAssignmentAsync(int assignmentId);
}