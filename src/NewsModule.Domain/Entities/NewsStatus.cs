using System.ComponentModel.DataAnnotations;

namespace NewsModule.Domain.Entities;

/// <summary>Статус новини в життєвому циклі публікації.</summary>
public enum NewsStatus
{
    [Display(Name = "Чернетка")]
    Draft = 0,

    [Display(Name = "Опубліковано")]
    Published = 1,

    [Display(Name = "В архіві")]
    Archived = 2,
}
