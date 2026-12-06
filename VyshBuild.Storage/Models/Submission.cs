namespace VyshBuild.Storage.Models;

public class Submission
{
    public Guid Id { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public int AssignmentId { get; set; }
    public Guid ArtifactId { get; set; }
    public DateTime SubmittedAt { get; set; }

}