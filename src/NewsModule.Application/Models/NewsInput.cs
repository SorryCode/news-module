using System.ComponentModel.DataAnnotations;
using NewsModule.Domain.Entities;

namespace NewsModule.Application.Models;

/// <summary>Дані форми створення / редагування новини.</summary>
public class NewsInput
{
    [Required(ErrorMessage = "Вкажіть заголовок.")]
    [StringLength(200, ErrorMessage = "Заголовок — не більше 200 символів.")]
    [Display(Name = "Заголовок")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Вкажіть короткий опис.")]
    [StringLength(500, ErrorMessage = "Короткий опис — не більше 500 символів.")]
    [Display(Name = "Короткий опис")]
    public string Summary { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введіть основний текст.")]
    [Display(Name = "Основний текст")]
    public string Content { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Оберіть категорію.")]
    [Display(Name = "Категорія")]
    public int CategoryId { get; set; }

    [Display(Name = "Статус")]
    public NewsStatus Status { get; set; } = NewsStatus.Draft;

    /// <summary>Дата публікації в місцевому часі. Порожньо для опублікованої = «зараз».</summary>
    [Display(Name = "Дата публікації")]
    public DateTime? PublishAt { get; set; }

    /// <summary>Поточна обкладинка (лише для відображення у формі редагування).</summary>
    public string? CoverImageFile { get; set; }
}
