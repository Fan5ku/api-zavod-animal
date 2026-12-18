using PracticeApi.Contracts;

namespace PracticeApi.Services;

public class ProductService : IProductService
{
    private readonly List<Product> _products = new();
    private readonly object _lock = new();
    private int _nextId = 1;

    public IEnumerable<Product> GetAll()
    {
        lock (_lock)
            return _products.ToList();
    }

    public Product? GetById(int id)
    {
        lock (_lock)
            return _products.FirstOrDefault(p => p.Id == id);
    }

    public Product Create(CreateProductRequest request)
    {
        lock (_lock)
        {
            var product = new Product(
                _nextId++,
                request.Name.Trim(),
                request.Price,
                request.Stock);
            _products.Add(product);
            return product;
        }
    }

    public Product? Update(int id, UpdateProductRequest request)
    {
        lock (_lock)
        {
            var index = _products.FindIndex(p => p.Id == id);
            if (index == -1) return null;

            var updated = new Product(
                id,
                request.Name.Trim(),
                request.Price,
                request.Stock);
            _products[index] = updated;
            return updated;
        }
    }

    public bool Delete(int id)
    {
        lock (_lock)
        {
            var product = _products.FirstOrDefault(p => p.Id == id);
            if (product is null) return false;
            _products.Remove(product);
            return true;
        }
    }

    public (Product? Product, string? ErrorCode) Buy(int id, int quantity)
    {
        lock (_lock)
        {
            if (quantity <= 0)
                return (null, "400");

            var index = _products.FindIndex(p => p.Id == id);
            if (index == -1)
                return (null, "404");

            var product = _products[index];
            if (quantity > product.Stock)
                return (null, "409");

            var updated = product with { Stock = product.Stock - quantity };
            _products[index] = updated;
            return (updated, null);
        }
    }

    public ProductStats GetStats()
    {
        lock (_lock)
        {
            if (_products.Count == 0)
                return new ProductStats(0, 0, 0m, 0m);

            var totalCount = _products.Count;
            var totalStock = _products.Sum(p => p.Stock);
            var avgPrice = _products.Average(p => p.Price);
            var maxPrice = _products.Max(p => p.Price);

            return new ProductStats(totalCount, totalStock, avgPrice, maxPrice);
        }
    }
}