using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Edytor.Api.Tests;

// Uruchamia całą aplikację w pamięci z osobną, tymczasową bazą SQLite.
public class EdytorFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"edytor-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Edytor", $"Data Source={_dbPath}");
        builder.UseSetting("APP_VERSION", "test-version");
        builder.UseSetting("APP_ENVIRONMENT", "test");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath)) File.Delete(_dbPath);
    }
}

public class ApiTests(EdytorFactory factory) : IClassFixture<EdytorFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private record DocumentDto(int Id, string Title, string Content);

    [Fact]
    public async Task Health_returns_ok()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Info_returns_version_and_environment_from_configuration()
    {
        var info = await _client.GetFromJsonAsync<Dictionary<string, string>>("/api/info");

        Assert.Equal("test-version", info!["version"]);
        Assert.Equal("test", info["environment"]);
    }

    [Fact]
    public async Task Document_can_be_created_read_updated_and_deleted()
    {
        var created = await _client.PostAsJsonAsync("/api/documents", new { title = "Notatka", content = "abc" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var doc = await created.Content.ReadFromJsonAsync<DocumentDto>();

        var updated = await _client.PutAsJsonAsync($"/api/documents/{doc!.Id}", new { title = "Notatka 2", content = "xyz" });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        var read = await _client.GetFromJsonAsync<DocumentDto>($"/api/documents/{doc.Id}");
        Assert.Equal("Notatka 2", read!.Title);
        Assert.Equal("xyz", read.Content);

        var deleted = await _client.DeleteAsync($"/api/documents/{doc.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var afterDelete = await _client.GetAsync($"/api/documents/{doc.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Document_without_title_is_rejected(string title)
    {
        var response = await _client.PostAsJsonAsync("/api/documents", new { title, content = "abc" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Front_page_and_demo_panel_are_served()
    {
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/panel.html")).StatusCode);
    }
}
