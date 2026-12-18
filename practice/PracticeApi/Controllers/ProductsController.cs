using Microsoft.AspNetCore.Mvc;
using PracticeApi.Contracts;
using PracticeApi.Services;

namespace PracticeApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _service;

    public ProductsController(IProductService service) => _service = service;

    [HttpGet]
    public ActionResult<IEnumerable<Product>> GetAll()
        => Ok(_service.GetAll());

    [HttpGet("{id:int}")]
    public ActionResult<Product> GetById(int id)
    {
        var product = _service.GetById(id);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpPost]
    public ActionResult<Product> Create([FromBody] CreateProductRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var created = _service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public ActionResult<Product> Update(int id, [FromBody] UpdateProductRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var updated = _service.Update(id, request);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        var deleted = _service.Delete(id);
        return deleted ? NoContent() : NotFound();
    }

    // Задание 5: покупка
    [HttpPost("{id:int}/buy")]
    public ActionResult<Product> Buy(int id, [FromBody] BuyProductRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var (product, errorCode) = _service.Buy(id, request.Quantity);

        return errorCode switch
        {
            "400" => BadRequest("Количество должно быть больше 0"),
            "404" => NotFound(),
            "409" => Conflict("Недостаточно товара на складе"),
            _ => Ok(product)
        };
    }

    [HttpGet("stats")]
    public ActionResult<ProductStats> GetStats()
        => Ok(_service.GetStats());
}