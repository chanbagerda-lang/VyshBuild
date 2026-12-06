using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using VyshBuild.Gateway.Models;
using VyshBuild.Gateway.Services;
using Xunit;

namespace VyshBuild.Tests;

public class GatewayServiceTests
{
    private class FakeHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _handler;
        public FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
        {
            _handler = handler;
        }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_handler(request));
        }
    }
    private class FakeClientFactory : IHttpClientFactory
    {
        private readonly HttpClient _storage;
        private readonly HttpClient _analysis;
        public FakeClientFactory(HttpClient storage, HttpClient analysis)
        {
            _storage = storage;
            _analysis = analysis;
        }

        public HttpClient CreateClient(string name)
        {
            if (name == "Storage")
            {
                return _storage;
            }
            if (name == "Analysis")
            {
                return _analysis;
            }
            throw new ArgumentException("Неизвестный сервис.");
        }
    }

    [Fact]
    public async Task UploadAsync_ReturnsSubmissionAndAnalysis()
    {
        Guid artifactId = Guid.NewGuid();

        using HttpClient storage = new HttpClient(new FakeHandler(request =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("/api/storage/upload", request.RequestUri!.AbsolutePath);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new SubmissionResponse
                {
                    Id = Guid.NewGuid(),
                    StudentName = "Gerda",
                    AssignmentId = 3,
                    ArtifactId = artifactId
                })
            };
        }));
        storage.BaseAddress = new Uri("http://storage/");

        using HttpClient analysis = new HttpClient(new FakeHandler(request =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Contains($"artifactId={artifactId}", request.RequestUri!.Query);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new AnalysisResponse
                {
                    Id = Guid.NewGuid(),
                    ArtifactId = artifactId,
                    AssignmentId = 3,
                    IsSuccessful = true
                })
            };
        }));
        analysis.BaseAddress = new Uri("http://analysis/");

        GatewayService service = new GatewayService(new FakeClientFactory(storage, analysis));
        using MemoryStream stream = new MemoryStream([1, 2, 3]);
        IFormFile file = new FormFile(stream, 0, stream.Length, "file", "homework.zip");
        UploadResult result = await service.UploadAsync("Gerda", 3, file);
        Assert.Equal("Gerda", result.Submission.StudentName);
        Assert.Equal(artifactId, result.Submission.ArtifactId);
        Assert.Equal(artifactId, result.Analysis.ArtifactId);
        Assert.True(result.Analysis.IsSuccessful);
    }

    [Fact]
    public async Task GetReportsByAssignmentAsync_ReturnsReports()
    {
        using HttpClient storage = new HttpClient();
        using HttpClient analysis = new HttpClient(new FakeHandler(request =>
        {
            Assert.Equal("/api/analysis/assignments/3/reports", request.RequestUri!.AbsolutePath);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new List<AnalysisResponse>
                {
                    new AnalysisResponse { Id = Guid.NewGuid(), AssignmentId = 3, IsSuccessful = true }
                })
            };
        }));
        analysis.BaseAddress = new Uri("http://analysis/");
        GatewayService service = new GatewayService(new FakeClientFactory(storage, analysis));
        IReadOnlyList<AnalysisResponse> reports = await service.GetReportsByAssignmentAsync(3);
        Assert.Single(reports);
        Assert.Equal(3, reports[0].AssignmentId);
    }

    [Fact]
    public async Task UploadAsync_StorageUnavailable_ThrowsException()
    {
        using HttpClient storage = new HttpClient(new FakeHandler(request =>
        new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));
        storage.BaseAddress = new Uri("http://storage/");
        using HttpClient analysis = new HttpClient();
        GatewayService service = new GatewayService(new FakeClientFactory(storage, analysis));
        using MemoryStream stream = new MemoryStream([1, 2, 3]);
        IFormFile file = new FormFile(stream, 0, stream.Length, "file", "homework.zip");

        await Assert.ThrowsAsync<HttpRequestException>(() => service.UploadAsync("Gerda", 3, file));
    }

    [Fact]
    public async Task GetReportsByAssignmentAsync_InvalidAssignment_ThrowsException()
    {
        using HttpClient storage = new HttpClient();
        using HttpClient analysis = new HttpClient();
        GatewayService service = new GatewayService(new FakeClientFactory(storage, analysis));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetReportsByAssignmentAsync(0));
    }
}