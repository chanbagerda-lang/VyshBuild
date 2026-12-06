namespace VyshBuild.Analysis.Models;

public class AnalysisState
{
    public Dictionary<Guid, AnalysisReport> Reports { get; set; } = new();
}