using System.Net;
using System.Text.Json;
using System.Net.Http.Json;

namespace OrderService.Clients;

public record CatalogProduct(int Id, string Name, string ImageUrl, decimal Price, int Quantity);
public record StockLine(int ProductId, int Quantity);
public record StockResult(bool Success, string Message);

public class CatalogClient
{
    private readonly HttpClient _http;
    public CatalogClient(HttpClient http) => _http = http;

    // returns null if the product doesn't exist
    public async Task<CatalogProduct?> GetProductAsync(int productId, CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"api/product/{productId}", ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();// if the status code is other than 200 related than it catches the error and says Product service is unavailable.
        return await response.Content.ReadFromJsonAsync<CatalogProduct>(ct);// converts that JSON into the C# record CatalogProduct(Id, Name, ImageUrl, Price, Quantity)
    }

    public async Task<StockResult> ReserveAsync(List<StockLine> items)
    {
        // PostAsJsonAsync builds the request and sends the body as JSON in one line.
        // before we were adding jwt and sending through http, now we are sending direct http, no jwt now, internal api is added by program.cs
        var response = await _http.PostAsJsonAsync("api/stock/reserve", new { items });

        if (response.IsSuccessStatusCode)
            return new StockResult(true, "");

        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            return new StockResult(false, body.GetProperty("message").GetString() ?? "Not enough stock.");
        }

        response.EnsureSuccessStatusCode();// any other error throws
        return new StockResult(false, "Unexpected response.");
    }

    public async Task ReleaseAsync(List<StockLine> items)
    {
        var response = await _http.PostAsJsonAsync("api/stock/release", new { items });
        response.EnsureSuccessStatusCode();
    }
}