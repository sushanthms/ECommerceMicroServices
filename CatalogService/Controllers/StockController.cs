using CatalogService.Data;
using CatalogService.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Controllers;

[ApiController]
[Route("api/stock")]
[AllowAnonymous]// no user login here. We check our own key instead.
public class StockController : ControllerBase
{
    private readonly CatalogDbContext _db;
    private readonly IConfiguration _config;

    public StockController(CatalogDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }
    private bool KeyIsValid()
    {
        var sent = Request.Headers["X-Internal-Key"].ToString();
        var expected = _config["Internal:ApiKey"];
        return !string.IsNullOrEmpty(expected) && sent == expected;
    }

    // take the stock. All items or none.
    [HttpPost("reserve")]
    public async Task<IActionResult> Reserve(StockRequestDto dto)
    {
        if (!KeyIsValid())
            return Unauthorized();

        if (dto.Items.Count == 0 || dto.Items.Any(i => i.Quantity <= 0))
            return BadRequest(new { message = "Invalid items." });

        await using var transaction = await _db.Database.BeginTransactionAsync();

        foreach (var item in dto.Items)
        {
            // subtract ONLY IF enough stock. 0 rows changed = sold out.
            var rows = await _db.Products
                .Where(p => p.Id == item.ProductId && p.Quantity >= item.Quantity)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Quantity, p => p.Quantity - item.Quantity));

            if (rows == 0)
            {
                await transaction.RollbackAsync();// undo items reserved earlier in this loop
                var name = await _db.Products.Where(p => p.Id == item.ProductId)
                    .Select(p => p.Name).FirstOrDefaultAsync();
                return Conflict(new { message = $"Not enough stock for {name ?? "a product"}." });
            }
        }

        await transaction.CommitAsync();
        return Ok(new { message = "Stock reserved." });
    }

    // give the stock back
    [HttpPost("release")]
    public async Task<IActionResult> Release(StockRequestDto dto)
    {
        if (!KeyIsValid())
            return Unauthorized();

        if (dto.Items.Count == 0 || dto.Items.Any(i => i.Quantity <= 0))
            return BadRequest(new { message = "Invalid items." });

        foreach (var item in dto.Items)
        {
            await _db.Products.Where(p => p.Id == item.ProductId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Quantity, p => p.Quantity + item.Quantity));
        }

        return Ok(new { message = "Stock released." });
    }
}