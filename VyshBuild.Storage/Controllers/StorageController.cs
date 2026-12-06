using Microsoft.AspNetCore.Mvc;
using VyshBuild.Storage.Interfaces;
using VyshBuild.Storage.Models;

namespace VyshBuild.Storage.Controllers;

[ApiController]
[Route("api/storage")]
public class StorageController : ControllerBase
{
    private readonly IFileStorageService _fileStorageService;
    public StorageController(IFileStorageService fileStorageService)
    {
        _fileStorageService = fileStorageService;
    }
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload(
      [FromForm] string studentName,
      [FromForm] int assignmentId,
      IFormFile file)
    {
        try
        {
            Submission submission = await _fileStorageService.SaveAsync(studentName, assignmentId, file);
            return Ok(submission);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }
    [HttpGet("files/{artifactId}")]
    public async Task<IActionResult> Download(Guid artifactId)
    {
        Artifact? artifact = await _fileStorageService.GetArtifactAsync(artifactId);
        if (artifact == null)
        {
            return NotFound();
        }
        Stream? stream = await _fileStorageService.OpenArtifactAsync(artifactId);
        if (stream == null)
        {
            return NotFound();
        }
        return File(stream, "application/octet-stream", artifact.FileName);
    }
    [HttpGet("submission/{submissionId}")]
    public async Task<IActionResult> GetSubmission(Guid submissionId)
    {
        Submission? submission = await _fileStorageService.GetSubmissionAsync(submissionId);

        if (submission == null)
        {
            return NotFound();
        }

        return Ok(submission);
    }
}