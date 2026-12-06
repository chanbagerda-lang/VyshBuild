namespace VyshBuild.Gateway.Models;

public class UploadResult
{
    public SubmissionResponse Submission { get; set; } = new();
    public AnalysisResponse Analysis { get; set; } = new();
}