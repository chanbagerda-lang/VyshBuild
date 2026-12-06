using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using VyshBuild.Storage.Interfaces;
using VyshBuild.Storage.Models;

namespace VyshBuild.Storage.Services;

public class FileStorageService : IFileStorageService
{
    private readonly string _uploadPath;
    private readonly string _metadataPath;
    private readonly SemaphoreSlim _saveLock = new(1, 1);
    private readonly ConcurrentDictionary<Guid, Artifact> _artifacts = new();
    private readonly ConcurrentDictionary<Guid, Submission> _submissions = new();
    public FileStorageService(IWebHostEnvironment environment)
    {
        _uploadPath = Path.Combine(environment.ContentRootPath, "uploads");
        Directory.CreateDirectory(_uploadPath);
        _metadataPath = Path.Combine(_uploadPath, "storage-state.json");

        if (File.Exists(_metadataPath))
        {
            string json = File.ReadAllText(_metadataPath);
            StorageState? state = JsonSerializer.Deserialize<StorageState>(json);

            if (state != null)
            {
                foreach (Artifact artifact in state.Artifacts.Values)
                {
                    artifact.FilePath = Path.Combine(_uploadPath, Path.GetFileName(artifact.FilePath));
                    _artifacts.TryAdd(artifact.Id, artifact);
                }

                foreach (Submission submission in state.Submissions.Values)
                {
                    _submissions.TryAdd(submission.Id, submission);
                }
            }
        }
    }
    public async Task<Submission> SaveAsync(string studentName, int assignmentId, IFormFile file)
    {
        if (string.IsNullOrWhiteSpace(studentName))
        {
            throw new ArgumentException("Имя студента не указано.");
        }

        if (assignmentId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(assignmentId));
        }
        if (file == null || file.Length == 0)
        {
            throw new ArgumentException("Файл пустой или не указан.");
        }

        Guid artifactId = Guid.NewGuid();
        string filePath = Path.Combine(_uploadPath, artifactId + Path.GetExtension(file.FileName));

        await using (FileStream stream = new FileStream(filePath, FileMode.CreateNew))
        {
            await file.CopyToAsync(stream);
        }
        Artifact artifact = new Artifact
        {
            Id = artifactId,
            FileName = Path.GetFileName(file.FileName),
            FilePath = filePath,
            Size = file.Length
        };

        Submission submission = new Submission
        {
            Id = Guid.NewGuid(),
            StudentName = studentName,
            AssignmentId = assignmentId,
            ArtifactId = artifactId,
            SubmittedAt = DateTime.UtcNow
        };

        await _saveLock.WaitAsync();
        try
        {
            _artifacts.TryAdd(artifact.Id, artifact);
            _submissions.TryAdd(submission.Id, submission);
            await SaveStateAsync();
        }
        finally
        {
            _saveLock.Release();
        }

        return submission;
    }
    private async Task SaveStateAsync()
    {
        StorageState state = new StorageState
        {
            Artifacts = _artifacts.ToDictionary(item => item.Key, item => item.Value),
            Submissions = _submissions.ToDictionary(item => item.Key, item => item.Value)
        };

        string tempPath = Path.Combine(_uploadPath, Guid.NewGuid() + ".tmp");

        try
        {
            await using (FileStream stream = new FileStream(tempPath, FileMode.CreateNew))
            {
                await JsonSerializer.SerializeAsync(stream, state);
            }

            File.Move(tempPath, _metadataPath, true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }
    public Task<Artifact?> GetArtifactAsync(Guid id)
    {
        _artifacts.TryGetValue(id, out Artifact? artifact);
        return Task.FromResult(artifact);
    }
    public Task<Submission?> GetSubmissionAsync(Guid id)
    {
        _submissions.TryGetValue(id, out Submission? submission);
        return Task.FromResult(submission);
    }
    public Task<Stream?> OpenArtifactAsync(Guid id)
    {
        if (!_artifacts.TryGetValue(id, out Artifact? artifact))
        {
            return Task.FromResult<Stream?>(null);
        }

        if (!File.Exists(artifact.FilePath))
        {
            return Task.FromResult<Stream?>(null);
        }
        Stream stream = new FileStream(artifact.FilePath, FileMode.Open, FileAccess.Read);
        return Task.FromResult<Stream?>(stream);
    }
}