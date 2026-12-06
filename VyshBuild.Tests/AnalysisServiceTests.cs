using System.Net;
using System.IO.Compression;
using VyshBuild.Analysis.Services;
using VyshBuild.Analysis.Models;
using Xunit;

namespace VyshBuild.Tests;

public class AnalysisServiceTests
{
    private static byte[] CreateZip(params string[] fileNames)
    {
        using MemoryStream stream = new MemoryStream();
        using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            foreach (string fileName in fileNames)
            {
                ZipArchiveEntry entry = archive.CreateEntry(fileName);
                using StreamWriter writer = new StreamWriter(entry.Open());
                writer.Write("test");
            }
        }
        return stream.ToArray();
    }
    private class FakeStorageHandler : HttpMessageHandler
    {
        private readonly byte[] _content;
        public FakeStorageHandler(byte[] content)
        {
            _content = content;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.OK);
            response.Content = new ByteArrayContent(_content);
            return Task.FromResult(response);
        }
    }

    [Fact]
    public async Task AnalyzeAsync_ValidZip_ReturnsSuccess()
    {
        byte[] zip = CreateZip("project.csproj", "Program.cs");
        using HttpClient client = new HttpClient(new FakeStorageHandler(zip));
        client.BaseAddress = new Uri("http://localhost/");
        AnalysisService service = new AnalysisService(client);
        AnalysisReport report = await service.AnalyzeAsync(Guid.NewGuid(), 3);
        Assert.True(report.IsSuccessful);
        Assert.Equal(3, report.AssignmentId);
    }

    [Fact]
    public async Task AnalyzeAsync_MissingProject_ReturnsFailure()
    {
        byte[] zip = CreateZip("Program.cs");
        using HttpClient client = new HttpClient(new FakeStorageHandler(zip));
        client.BaseAddress = new Uri("http://localhost/");
        AnalysisService service = new AnalysisService(client);
        AnalysisReport report = await service.AnalyzeAsync(Guid.NewGuid(), 3);
        Assert.False(report.IsSuccessful);
    }

    [Fact]
    public async Task AnalyzeAsync_InvalidZip_ReturnsFailure()
    {
        byte[] content = [1, 2, 3];
        using HttpClient client = new HttpClient(new FakeStorageHandler(content));
        client.BaseAddress = new Uri("http://localhost/");
        AnalysisService service = new AnalysisService(client);
        AnalysisReport report = await service.AnalyzeAsync(Guid.NewGuid(), 3);
        Assert.False(report.IsSuccessful);
        Assert.Contains("ZIP", report.Message);
    }
    [Fact]
    public async Task GetReportsByAssignmentAsync_ReturnsCorrectReports()
    {
        byte[] zip = CreateZip("project.csproj", "Program.cs");
        using HttpClient client = new HttpClient(new FakeStorageHandler(zip));
        client.BaseAddress = new Uri("http://localhost/");
        AnalysisService service = new AnalysisService(client);
        await service.AnalyzeAsync(Guid.NewGuid(), 3);
        await service.AnalyzeAsync(Guid.NewGuid(), 4);
        IReadOnlyList<AnalysisReport> reports = await service.GetReportsByAssignmentAsync(3);
        Assert.Single(reports);
        Assert.Equal(3, reports[0].AssignmentId);
    }
}