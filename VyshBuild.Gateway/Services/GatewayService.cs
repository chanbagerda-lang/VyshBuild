using System.Net.Http.Json;
using VyshBuild.Gateway.Interfaces;
using VyshBuild.Gateway.Models;

namespace VyshBuild.Gateway.Services;

public class GatewayService : IGatewayService
{
    private readonly HttpClient _storageClient;
    private readonly HttpClient _analysisClient;

    public GatewayService(IHttpClientFactory factory)
    {
        _storageClient = factory.CreateClient("Storage");
        _analysisClient = factory.CreateClient("Analysis");
    }
    public async Task<UploadResult> UploadAsync(string studentName, int assignmentId, IFormFile file)
    {
        if (string.IsNullOrWhiteSpace(studentName))
        {
            throw new ArgumentException("Имя студента не может быть пустым.");
        }
        if (assignmentId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(assignmentId));
        }
        if (file == null || file.Length == 0)
        {
            throw new ArgumentException("Файл не может быть пустым.");
        }

        using MultipartFormDataContent form = new MultipartFormDataContent();
        form.Add(new StringContent(studentName), "studentName");
        form.Add(new StringContent(assignmentId.ToString()), "assignmentId");

        using Stream stream = file.OpenReadStream();
        using StreamContent fileContent = new StreamContent(stream);
        form.Add(fileContent, "file", file.FileName);

        using HttpResponseMessage storageResponse = await _storageClient.PostAsync("api/storage/upload", form);
        storageResponse.EnsureSuccessStatusCode();

        SubmissionResponse submission = await storageResponse.Content.ReadFromJsonAsync<SubmissionResponse>()
            ?? throw new InvalidOperationException("Storage не вернул данные.");

        string url = $"api/analysis/analyze?artifactId={submission.ArtifactId}&assignmentId={submission.AssignmentId}&studentName={Uri.EscapeDataString(submission.StudentName)}";
        using HttpResponseMessage analysisResponse = await _analysisClient.PostAsync(url, null);
        analysisResponse.EnsureSuccessStatusCode();

        AnalysisResponse analysis = await analysisResponse.Content.ReadFromJsonAsync<AnalysisResponse>()
            ?? throw new InvalidOperationException("Analysis не вернул отчёт.");

        return new UploadResult
        {
            Submission = submission,
            Analysis = analysis
        };
    }
    public async Task<IReadOnlyList<AnalysisResponse>> GetReportsByAssignmentAsync(int assignmentId)
    {
        if (assignmentId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(assignmentId));
        }

        using HttpResponseMessage response = await _analysisClient.GetAsync($"api/analysis/assignments/{assignmentId}/reports");
        response.EnsureSuccessStatusCode();
        List<AnalysisResponse>? reports = await response.Content.ReadFromJsonAsync<List<AnalysisResponse>>();
        return reports ?? new List<AnalysisResponse>();
    }
}