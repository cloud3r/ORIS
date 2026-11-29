using System.Net;
using CustomHttpServer.Framework.Attributes;
using CustomHttpServer.Framework.Results;
using CustomHttpServer.Models;
using CustomHttpServer.ORM;

namespace CustomHttpServer.Controllers;

[Controller]
public class ProductController : BaseController
{
    private readonly IOrmContext _ormContext;

    public ProductController(IOrmContext ormContext)
    {
        _ormContext = ormContext;
    }

    [Get]
    public async Task<IHttpResult> List()
    {
        List<Product> products =
            await _ormContext.GetAllAsync<Product>("products");

        return Json(products);
    }

    [Get]
    public async Task<IHttpResult> GetById(int id)
    {
        Product? product =
            await _ormContext.GetByIdAsync<Product>("products", id);

        if (product == null)
            return Text("Товар не найден.", HttpStatusCode.NotFound);

        return Json(product);
    }

    [Post]
    public async Task<IHttpResult> Create(
        string name,
        decimal price,
        int quantity)
    {
        if (string.IsNullOrWhiteSpace(name) ||
            price < 0 ||
            quantity < 0)
        {
            return Text("Некорректные данные.", HttpStatusCode.BadRequest);
        }

        var product = new Product
        {
            Name = name,
            Price = price,
            Quantity = quantity
        };

        int affectedRows =
            await _ormContext.InsertAsync("products", product);

        return affectedRows > 0
            ? Text("Товар успешно добавлен!", HttpStatusCode.Created)
            : Text("Не удалось добавить товар.",
                HttpStatusCode.InternalServerError);
    }

    [Post]
    public async Task<IHttpResult> Update(
        int id,
        string name,
        decimal price,
        int quantity)
    {
        if (string.IsNullOrWhiteSpace(name) ||
            price < 0 ||
            quantity < 0)
        {
            return Text("Некорректные данные.", HttpStatusCode.BadRequest);
        }

        var product = new Product
        {
            Id = id,
            Name = name,
            Price = price,
            Quantity = quantity
        };

        int affectedRows =
            await _ormContext.UpdateAsync("products", id, product);

        return affectedRows > 0
            ? Text("Товар успешно обновлён!")
            : Text("Товар не найден.", HttpStatusCode.NotFound);
    }

    [Post]
    public async Task<IHttpResult> Delete(int id)
    {
        int affectedRows =
            await _ormContext.DeleteAsync("products", id);

        return affectedRows > 0
            ? Text("Товар успешно удалён!")
            : Text("Товар не найден.", HttpStatusCode.NotFound);
    }
}