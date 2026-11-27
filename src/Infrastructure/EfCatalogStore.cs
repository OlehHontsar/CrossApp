using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfCatalogStore(AppDbContext db) : ICatalogStore
{
    private static Product ToDomain(ProductRow row) =>
        Product.Create(row.Id, row.Sku, row.Name, row.Unit, row.Quantity);

    private static ProductRow ToRow(Product product) => new()
    {
        Id = product.Id,
        Sku = product.Sku,
        Name = product.Name,
        Unit = product.Unit,
        Quantity = product.Quantity
    };

    public IReadOnlyList<Product> List() =>
        db.Products
            .AsNoTracking()
            .OrderBy(x => x.Sku)
            .AsEnumerable()
            .Select(ToDomain)
            .ToList();

    public Product? GetById(string id) =>
        db.Products
            .AsNoTracking()
            .SingleOrDefault(x => x.Id == id) is { } row
            ? ToDomain(row)
            : null;

    public void Add(Product item)
    {
        ArgumentNullException.ThrowIfNull(item);

        db.Products.Add(ToRow(item));
        db.SaveChanges();
    }

    public void Update(Product item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var row = db.Products.SingleOrDefault(x => x.Id == item.Id)
            ?? throw new KeyNotFoundException($"Товар з id={item.Id} не знайдено.");

        row.Sku = item.Sku;
        row.Name = item.Name;
        row.Unit = item.Unit;
        row.Quantity = item.Quantity;

        db.SaveChanges();
    }

    public bool Remove(string id)
    {
        var row = db.Products.SingleOrDefault(x => x.Id == id);
        if (row is null)
        {
            return false;
        }

        db.Products.Remove(row);
        db.SaveChanges();
        return true;
    }
}