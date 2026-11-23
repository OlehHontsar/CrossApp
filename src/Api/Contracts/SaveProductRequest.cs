using System.ComponentModel.DataAnnotations;

namespace Api.Contracts;

public sealed record SaveProductRequest(
    [Required(ErrorMessage = "SKU є обов'язковим.")]
    [StringLength(32, MinimumLength = 1, ErrorMessage = "SKU має містити від 1 до 32 символів.")]
    string Sku,

    [Required(ErrorMessage = "Назва товару є обов'язковою.")]
    [StringLength(120, MinimumLength = 1, ErrorMessage = "Назва має містити від 1 до 120 символів.")]
    string Name,

    [Required(ErrorMessage = "Одиниця вимірювання є обов'язковою.")]
    [StringLength(20, MinimumLength = 1, ErrorMessage = "Одиниця вимірювання має містити від 1 до 20 символів.")]
    string Unit,

    [Range(0, int.MaxValue, ErrorMessage = "Кількість не може бути від'ємною.")]
    int Quantity
);