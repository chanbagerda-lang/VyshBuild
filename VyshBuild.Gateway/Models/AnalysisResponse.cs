namespace VyshBuild.Gateway.Models;

public class AnalysisResponse
{
    public Guid Id { get; set; }
    public Guid ArtifactId { get; set; }
    public int AssignmentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public bool IsSuccessful { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime AnalyzedAt { get; set; }
}