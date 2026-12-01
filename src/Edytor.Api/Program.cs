using Edytor.Api;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Connection string pochodzi z konfiguracji, np. ze zmiennej środowiskowej ConnectionStrings__Edytor.
// Dzięki temu ten sam obraz działa na stagingu i produkcji z inną bazą.
builder.Services.AddDbContext<EdytorDb>((sp, options) =>
{
    var connectionString = sp.GetRequiredService<IConfiguration>().GetConnectionString("Edytor")
                           ?? "Data Source=edytor.db";
    options.UseSqlite(connectionString);
});

var app = builder.Build();

// Świadome uproszczenie: brak migracji, baza powstaje przy pierwszym starcie.
// Rollback cofa kod aplikacji, nie schemat bazy (poza zakresem projektu).
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<EdytorDb>().Database.EnsureCreated();
}

app.UseDefaultFiles();
app.UseStaticFiles();

// Health check: skrypt wdrożeniowy pyta ten endpoint po wdrożeniu. Błąd = rollback.
app.MapGet("/health", async (EdytorDb db) =>
    await db.Database.CanConnectAsync()
        ? Results.Ok(new { status = "ok" })
        : Results.StatusCode(StatusCodes.Status503ServiceUnavailable));

// Wersja jest wpisywana w obraz podczas budowania, środowisko podawane przy uruchomieniu.
app.MapGet("/api/info", (IConfiguration config) => new
{
    version = config["APP_VERSION"] ?? "dev",
    environment = config["APP_ENVIRONMENT"] ?? "local"
});

var documents = app.MapGroup("/api/documents");

documents.MapGet("/", async (EdytorDb db) =>
    await db.Documents
        .OrderByDescending(d => d.UpdatedAt)
        .Select(d => new { d.Id, d.Title, d.UpdatedAt })
        .ToListAsync());

documents.MapGet("/{id:int}", async (int id, EdytorDb db) =>
    await db.Documents.FindAsync(id) is { } document
        ? Results.Ok(document)
        : Results.NotFound());

documents.MapPost("/", async (DocumentInput input, EdytorDb db) =>
{
    if (input.Validate() is { } error) return Results.BadRequest(new { error });

    var document = new Document { Title = input.Title.Trim(), Content = input.Content, UpdatedAt = DateTime.UtcNow };
    db.Documents.Add(document);
    await db.SaveChangesAsync();
    return Results.Created($"/api/documents/{document.Id}", document);
});

documents.MapPut("/{id:int}", async (int id, DocumentInput input, EdytorDb db) =>
{
    if (input.Validate() is { } error) return Results.BadRequest(new { error });
    if (await db.Documents.FindAsync(id) is not { } document) return Results.NotFound();

    document.Title = input.Title.Trim();
    document.Content = input.Content;
    document.UpdatedAt = DateTime.UtcNow;
    await db.SaveChangesAsync();
    return Results.Ok(document);
});

documents.MapDelete("/{id:int}", async (int id, EdytorDb db) =>
{
    if (await db.Documents.FindAsync(id) is not { } document) return Results.NotFound();

    db.Documents.Remove(document);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();

// Udostępnia klasę Program testom integracyjnym (WebApplicationFactory).
public partial class Program;
