using System.Collections.Concurrent;
using System.IO.Compression;
using System.Text.Json;
using VyshBuild.Analysis.Interfaces;
using VyshBuild.Analysis.Models;

namespace VyshBuild.Analysis.Services;

public class AnalysisService : IAnalysisService
{
    private readonly HttpClient _httpClient;
    private readonly ConcurrentDictionary<Guid, AnalysisReport> _reports = new();
    private readonly SemaphoreSlim _saveLock = new(1, 1);
    private readonly string? _statePath;
    public AnalysisService(HttpClient httpClient, string? reportsDirectory = null)
    {
        _httpClient = httpClient;

        if (reportsDirectory != null)
        {
            Directory.CreateDirectory(reportsDirectory);
            _statePath = Path.Combine(reportsDirectory, "analysis-state.json");
            if (File.Exists(_statePath))
            {
                string json = File.ReadAllText(_statePath);
                AnalysisState? state = JsonSerializer.Deserialize<AnalysisState>(json);

                if (state != null)
                {
                    foreach (AnalysisReport report in state.Reports.Values)
                    {
                        _reports.TryAdd(report.Id, report);
                    }
                }
            }
        }
    }
    public Task<IReadOnlyList<AnalysisReport>> GetReportsByAssignmentAsync(int assignmentId)
    {
        IReadOnlyList<AnalysisReport> reports = _reports.Values
            .Where(report => report.AssignmentId == assignmentId)
            .ToList();

        return Task.FromResult(reports);
    }
    public async Task<AnalysisReport> AnalyzeAsync(Guid artifactId, int assignmentId, string studentName = "")
    {
        if (assignmentId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(assignmentId));
        }

        using HttpResponseMessage response = await _httpClient.GetAsync($"api/storage/files/{artifactId}");
        response.EnsureSuccessStatusCode();
        byte[] fileBytes = await response.Content.ReadAsByteArrayAsync();
        bool isSuccessful = false;
        string message;

        try
        {
            using MemoryStream stream = new MemoryStream(fileBytes);
            using ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read);
            bool hasProject = archive.Entries.Any(entry => entry.Name.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase));
            bool hasCode = archive.Entries.Any(entry => entry.Name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase));
            isSuccessful = hasProject && hasCode;

            if (isSuccessful)
            {
                message = "Архив содержит файлы проекта и исходный код.";
            }
            else
            {
                message = "В архиве отсутствуют файлы .csproj или .cs.";
            }
        }
        catch (InvalidDataException)
        {
            message = "Загруженный файл не является корректным ZIP-архивом.";
        }
        AnalysisReport report = new AnalysisReport
        {
            Id = Guid.NewGuid(),
            ArtifactId = artifactId,
            AssignmentId = assignmentId,
            StudentName = studentName,
            IsSuccessful = isSuccessful,
            Message = message,
            AnalyzedAt = DateTime.UtcNow
        };

        await _saveLock.WaitAsync();
        try
        {
            _reports.TryAdd(report.Id, report);
            await SaveStateAsync();
        }
        finally
        {
            _saveLock.Release();
        }
        return report;
    }
    private async Task SaveStateAsync()
    {
        if (_statePath == null)
        {
            return;
        }

        AnalysisState state = new AnalysisState
        {
            Reports = _reports.ToDictionary(item => item.Key, item => item.Value)
        };
        string tempPath = _statePath + "." + Guid.NewGuid() + ".tmp";
        try
        {
            await using (FileStream stream = new FileStream(tempPath, FileMode.CreateNew))
            {
                await JsonSerializer.SerializeAsync(stream, state);
            }
            File.Move(tempPath, _statePath, true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }
}