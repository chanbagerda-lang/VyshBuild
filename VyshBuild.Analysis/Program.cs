using VyshBuild.Analysis.Interfaces;
using VyshBuild.Analysis.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

string storageUrl = builder.Configuration["StorageUrl"] ?? "http://localhost:5101/";

builder.Services.AddHttpClient("Storage", client =>
{
    client.BaseAddress = new Uri(storageUrl);
});

builder.Services.AddSingleton<IAnalysisService>(provider =>
{
    IHttpClientFactory factory = provider.GetRequiredService<IHttpClientFactory>();
    HttpClient client = factory.CreateClient("Storage");
    string reportsDirectory = Path.Combine(builder.Environment.ContentRootPath, "reports");
    return new AnalysisService(client, reportsDirectory);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();