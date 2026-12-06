using VyshBuild.Storage.Models;
using Microsoft.AspNetCore.Http;

namespace VyshBuild.Storage.Interfaces;

public interface IFileStorageService
{
    Task<Submission> SaveAsync(string studentName, int assignmentId, IFormFile file);
    Task<Artifact?> GetArtifactAsync(Guid artifactId);
    Task<Submission?> GetSubmissionAsync(Guid submissionId);
    Task<Stream?> OpenArtifactAsync(Guid artifactId);
}