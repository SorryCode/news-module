namespace NewsModule.Domain.Entities;

/// <summary>Категорія новин.</summary>
public class Category
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;
}
