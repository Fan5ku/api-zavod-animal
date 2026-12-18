using PracticeApi.Contracts;

namespace PracticeApi.Services;

public interface IProductService
{
    IEnumerable<Product> GetAll();
    Product? GetById(int id);
    Product Create(CreateProductRequest request);
    Product? Update(int id, UpdateProductRequest request);
    bool Delete(int id);
    (Product? Product, string? ErrorCode) Buy(int id, int quantity);
    ProductStats GetStats();
}