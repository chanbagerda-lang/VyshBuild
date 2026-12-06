using VyshBuild.Gateway.Interfaces;
using VyshBuild.Gateway.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi(options =>
{
    options.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_0;
});

string storageUrl = builder.Configuration["StorageUrl"] ?? "http://localhost:5101/";
string analysisUrl = builder.Configuration["AnalysisUrl"] ?? "http://localhost:5102/";

builder.Services.AddHttpClient("Storage", client =>
{
    client.BaseAddress = new Uri(storageUrl);
});

builder.Services.AddHttpClient("Analysis", client =>
{
    client.BaseAddress = new Uri(analysisUrl);
});

builder.Services.AddSingleton<IGatewayService, GatewayService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "VyshBuild Gateway v1");
    });
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();