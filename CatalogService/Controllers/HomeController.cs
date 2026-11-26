using CatalogService.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CatalogService.Clients;

namespace CatalogService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class HomeController : ControllerBase
    {
        private readonly CatalogDbContext _db;
        private readonly OrderClient _orders;
        private readonly ILogger<HomeController> _logger;

        public HomeController(CatalogDbContext db, OrderClient orders, ILogger<HomeController> logger)
        {
            _db = db;
            _orders = orders;
            _logger = logger;
        }

        [HttpGet("user")]
        public IActionResult UserHome()
        {
            var name = User.Identity?.Name;

            return Ok(new
            {
                message = $"Welcome, {name}! This is the user home page."
            });
        }

        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AdminHome([FromQuery] DateOnly? startDate)
        {
            var token = Request.Headers.Authorization.ToString();

            var stats = new OrderStats(0, 0, new List<DailySale>());// default if Order is down
            var salesAvailable = true;

            try
            {
                var result = await _orders.GetStatsAsync(token, startDate);
                if (result != null)
                    stats = result;
            }
            catch (HttpRequestException)
            {
                salesAvailable = false;// Order Service is down, we continue without it
            }

            var totalCustomers = await _db.Users.CountAsync(u => u.Role == "User");
            var totalProducts = await _db.Products.CountAsync();

            var lowStockProducts = await _db.Products
                .Where(p => p.Quantity <= 5)
                .OrderBy(p => p.Quantity)
                .Take(5)
                .Select(p => new { p.Id, p.Name, p.Quantity })
                .ToListAsync();

            return Ok(new
            {
                totalSales = stats.TotalSales,
                totalOrders = stats.TotalOrders,
                totalCustomers,
                totalProducts,
                lowStockProducts,
                dailySales = stats.DailySales,
                salesAvailable
            });
        }

    }
}