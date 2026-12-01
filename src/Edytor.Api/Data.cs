using Microsoft.EntityFrameworkCore;

namespace Edytor.Api;

public class Document
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime UpdatedAt { get; set; }
}

public record DocumentInput(string Title, string Content)
{
    public const int MaxTitleLength = 200;
    public const int MaxContentLength = 1_000_000;

    // Zwraca opis błędu albo null, gdy dane są poprawne.
    public string? Validate()
    {
        if (string.IsNullOrWhiteSpace(Title)) return "Tytuł jest wymagany.";
        if (Title.Length > MaxTitleLength) return $"Tytuł może mieć najwyżej {MaxTitleLength} znaków.";
        if (Content is null) return "Treść jest wymagana.";
        if (Content.Length > MaxContentLength) return "Treść jest za długa.";
        return null;
    }
}

public class EdytorDb(DbContextOptions<EdytorDb> options) : DbContext(options)
{
    public DbSet<Document> Documents => Set<Document>();
}
