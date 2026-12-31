using IdentityLab.Api.Data;
using IdentityLab.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IdentityLab.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(AppDbContext db) : ControllerBase
{
    // Any authenticated user can read products.
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var products = await db.Products
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);
        return Ok(products);
    }

    // Only users with the Keycloak realm role "admin" can create products.
    [HttpPost]
    [Authorize(Policy = "CanManageProducts")]
    public async Task<IActionResult> Create(
        CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 160)
            return ValidationProblem("Name is required and must be at most 160 characters.");
        if (request.Price < 0)
            return ValidationProblem("Price cannot be negative.");

        var product = new Product { Name = request.Name.Trim(), Price = request.Price };
        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);

        return Created($"/api/products/{product.Id}", product);
    }
}

public sealed record CreateProductRequest(string Name, decimal Price);
