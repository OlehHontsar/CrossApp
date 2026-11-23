using System.ComponentModel.DataAnnotations;
using Api.Contracts;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Api.Endpoints;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products")
            .WithTags("Products");

        group.MapGet("/", GetAll)
            .WithName("GetProducts")
            .WithSummary("Отримати список усіх товарів");

        group.MapGet("/{id}", GetById)
            .WithName("GetProductById")
            .WithSummary("Отримати товар за ідентифікатором");

        group.MapPost("/", Create)
            .WithName("CreateProduct")
            .WithSummary("Створити новий товар");

        group.MapPut("/{id}", Update)
            .WithName("UpdateProduct")
            .WithSummary("Оновити існуючий товар");

        group.MapDelete("/{id}", Delete)
            .WithName("DeleteProduct")
            .WithSummary("Видалити товар за ідентифікатором");

        return app;
    }

    private static Ok<IReadOnlyList<ProductDto>> GetAll(ICatalogStore store)
    {
        var items = store.List()
            .Select(p => p.ToDto())
            .ToList();

        return TypedResults.Ok<IReadOnlyList<ProductDto>>(items);
    }

    private static Results<Ok<ProductDto>, NotFound> GetById(string id, ICatalogStore store)
    {
        var product = store.GetById(id);
        return product is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(product.ToDto());
    }

    private static Results<Created<ProductDto>, ValidationProblem, Conflict<ProblemDetails>> Create(
        SaveProductRequest request,
        ICatalogStore store)
    {
        var errors = Validate(request);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var id = Guid.NewGuid().ToString("N")[..8];

        try
        {
            var product = Product.Create(id, request.Sku, request.Name, request.Unit, request.Quantity);
            store.Add(product);
            var dto = product.ToDto();

            return TypedResults.Created($"/api/products/{dto.Id}", dto);
        }
        catch (InvalidOperationException ex)
        {
            return TypedResults.Conflict(new ProblemDetails
            {
                Title = "Конфлікт стану каталогу",
                Detail = ex.Message,
                Status = StatusCodes.Status409Conflict
            });
        }
        catch (ArgumentException ex)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [ex.ParamName ?? "request"] = [ex.Message]
            });
        }
    }

    private static Results<Ok<ProductDto>, NotFound, ValidationProblem> Update(
        string id,
        SaveProductRequest request,
        ICatalogStore store)
    {
        var errors = Validate(request);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var existing = store.GetById(id);
        if (existing is null)
        {
            return TypedResults.NotFound();
        }

        try
        {
            var updated = Product.Create(existing.Id, request.Sku, request.Name, request.Unit, request.Quantity);
            store.Update(updated);

            return TypedResults.Ok(updated.ToDto());
        }
        catch (ArgumentException ex)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [ex.ParamName ?? "request"] = [ex.Message]
            });
        }
    }

    private static Results<NoContent, NotFound> Delete(string id, ICatalogStore store)
    {
        var removed = store.Remove(id);
        return removed
            ? TypedResults.NoContent()
            : TypedResults.NotFound();
    }

    private static Dictionary<string, string[]> Validate(SaveProductRequest request)
    {
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, context, results, validateAllProperties: true);

        return results
            .SelectMany(r => (r.MemberNames.Any() ? r.MemberNames : ["request"])
                .Select(member => (Member: member, Error: r.ErrorMessage ?? "Некоректне значення.")))
            .GroupBy(x => x.Member, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.Error).Distinct().ToArray(),
                StringComparer.OrdinalIgnoreCase);
    }
}