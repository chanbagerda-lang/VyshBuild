namespace VyshBuild.Gateway.Models;

public class SubmissionResponse
{
    public Guid Id { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public int AssignmentId { get; set; }
    public Guid ArtifactId { get; set; }
    public DateTime SubmittedAt { get; set; }
}