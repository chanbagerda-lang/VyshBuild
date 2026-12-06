namespace VyshBuild.Storage.Models;

public class StorageState
{
    public Dictionary<Guid, Artifact> Artifacts { get; set; } = new();
    public Dictionary<Guid, Submission> Submissions { get; set; } = new();
}