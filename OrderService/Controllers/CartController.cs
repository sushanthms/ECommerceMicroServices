using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderService.Clients;
using OrderService.Data;
using OrderService.DTOs;
using OrderService.Models;

namespace OrderService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CartController : ControllerBase
{
    private readonly OrderDbContext _db;
    private readonly CatalogClient _catalog;
    private readonly ILogger<CartController> _logger;

    public CartController(OrderDbContext db, CatalogClient catalog, ILogger<CartController> logger)
    {
        _db = db; _catalog = catalog; _logger = logger;
    }

    private int GetCurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetCart()
    {
        var userId = GetCurrentUserId();
        var items = await _db.CartItems
            .Where(c => c.UserId == userId)
            .Select(c => new CartItemResponseDto
            {
                CartItemId = c.Id,
                ProductId = c.ProductId,
                Name = c.ProductName,
                ImageUrl = c.ImageUrl,
                Price = c.UnitPrice,
                Quantity = c.Quantity
            })
            .ToListAsync();
        return Ok(items);
    }

    [HttpPost("add")]
    public async Task<IActionResult> AddToCart(AddToCartDto dto)
    {
        var userId = GetCurrentUserId();

        if (dto.Quantity < 1)
            return BadRequest(new { message = "Quantity must be at least 1." });

        CatalogProduct? product;
        try { product = await _catalog.GetProductAsync(dto.ProductId); }
        catch (HttpRequestException)
        {
            return StatusCode(503, new { message = "Product service is unavailable. Try again shortly." });
        }

        if (product == null)
            return NotFound(new { message = "Product not found." });

        var existing = await _db.CartItems
            .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == dto.ProductId);

        var totalWanted = dto.Quantity + (existing?.Quantity ?? 0);
        if (totalWanted > product.Quantity)
            return BadRequest(new { message = $"Only {product.Quantity} in stock." });

        if (existing != null)
        {
            existing.Quantity = totalWanted;
            existing.UnitPrice = product.Price;// refresh snapshot
            existing.ProductName = product.Name;
            existing.ImageUrl = product.ImageUrl;
        }
        else
        {
            _db.CartItems.Add(new CartItem
            {
                UserId = userId,
                ProductId = dto.ProductId,
                ProductName = product.Name,
                ImageUrl = product.ImageUrl,
                UnitPrice = product.Price,
                Quantity = dto.Quantity
            });
        }

        await _db.SaveChangesAsync();
        _logger.LogInformation("User {UserId} added Product {ProductId} x{Qty}", userId, dto.ProductId, dto.Quantity);
        return Ok(new { message = "Added to cart." });
    }

    [HttpDelete("remove/{cartItemId}")]
    public async Task<IActionResult> RemoveFromCart(int cartItemId)
    {
        var userId = GetCurrentUserId();
        var item = await _db.CartItems.FirstOrDefaultAsync(c => c.Id == cartItemId && c.UserId == userId);
        if (item == null)
            return NotFound(new { message = "Cart item not found." });

        _db.CartItems.Remove(item);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Removed from cart." });
    }
}