using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using VyshBuild.Storage.Models;
using VyshBuild.Storage.Services;
using Xunit;

namespace VyshBuild.Tests;

public class FileStorageServiceTests : IDisposable
{
    private readonly string _tempPath;
    private readonly FileStorageService _service;

    public FileStorageServiceTests()
    {
        _tempPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_tempPath);
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = _tempPath });
        _service = new FileStorageService(builder.Environment);
    }

    [Fact]
    public async Task SaveAsync_SavesFile()
    {
        using MemoryStream stream = new MemoryStream([1, 2, 3]);
        IFormFile file = new FormFile(stream, 0, stream.Length, "file", "homework.zip");
        Submission submission = await _service.SaveAsync("Gerda", 3, file);
        Artifact? artifact = await _service.GetArtifactAsync(submission.ArtifactId);

        Assert.NotEqual(Guid.Empty, submission.Id);
        Assert.Equal("Gerda", submission.StudentName);
        Assert.Equal(3, submission.AssignmentId);
        Assert.NotNull(artifact);
        Assert.Equal("homework.zip", artifact.FileName);
        Assert.True(File.Exists(artifact.FilePath));
    }

    [Fact]
    public async Task GetSubmissionAsync_ReturnsSubmission()
    {
        using MemoryStream stream = new MemoryStream([1, 2, 3]);
        IFormFile file = new FormFile(stream, 0, stream.Length, "file", "homework.zip");
        Submission saved = await _service.SaveAsync("Gerda", 3, file);
        Submission? result = await _service.GetSubmissionAsync(saved.Id);

        Assert.NotNull(result);
        Assert.Equal(saved.Id, result.Id);
    }

    [Fact]
    public async Task OpenArtifactAsync_ReturnsFileContent()
    {
        byte[] content = [1, 2, 3, 4];
        using MemoryStream input = new MemoryStream(content);
        IFormFile file = new FormFile(input, 0, input.Length, "file", "homework.zip");
        Submission submission = await _service.SaveAsync("Gerda", 3, file);

        await using Stream? output = await _service.OpenArtifactAsync(submission.ArtifactId);
        Assert.NotNull(output);

        using MemoryStream result = new MemoryStream();
        await output.CopyToAsync(result);
        Assert.Equal(content, result.ToArray());
    }

    [Fact]
    public async Task GetArtifactAsync_ReturnsNullWhenNotFound()
    {
        Artifact? result = await _service.GetArtifactAsync(Guid.NewGuid());
        Assert.Null(result);
    }

    [Fact]
    public async Task SaveAsync_RejectsInvalidAssignment()
    {
        using MemoryStream stream = new MemoryStream([1, 2, 3]);
        IFormFile file = new FormFile(stream, 0, stream.Length, "file", "homework.zip");

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _service.SaveAsync("Gerda", 0, file));
    }
    public void Dispose()
    {
        Directory.Delete(_tempPath, true);
    }
}