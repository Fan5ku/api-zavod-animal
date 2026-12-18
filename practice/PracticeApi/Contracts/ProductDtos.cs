using System.ComponentModel.DataAnnotations;

namespace PracticeApi.Contracts;

public record Product(int Id, string Name, decimal Price, int Stock);

public class CreateProductRequest
{
    [Required(ErrorMessage = "Name обязателен")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name: от 2 до 100 символов")]
    public string Name { get; set; } = string.Empty;

    [Range(0.01, 1000000, ErrorMessage = "Price: от 0.01 до 1 000 000")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Stock не может быть отрицательным")]
    public int Stock { get; set; }
}

public class UpdateProductRequest
{
    [Required(ErrorMessage = "Name обязателен")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name: от 2 до 100 символов")]
    public string Name { get; set; } = string.Empty;

    [Range(0.01, 1000000, ErrorMessage = "Price: от 0.01 до 1 000 000")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Stock не может быть отрицательным")]
    public int Stock { get; set; }
}

public class BuyProductRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "quantity должно быть > 0")]
    public int Quantity { get; set; }
}

public record ProductStats(int TotalCount, int TotalStock, decimal AvgPrice, decimal MaxPrice);