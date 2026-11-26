using System.Net.Http.Json;

namespace CatalogService.Clients;

public record DailySale(string Date, string Day, decimal Sales);
public record OrderStats(decimal TotalSales, int TotalOrders, List<DailySale> DailySales);

public class OrderClient
{
    private readonly HttpClient _http;

    public OrderClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<OrderStats?> GetStatsAsync(string token, DateOnly? startDate)
    {
        var url = "api/order/admin/stats";
        if (startDate != null)
            url = url + "?startDate=" + startDate.Value.ToString("yyyy-MM-dd");

        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("Authorization", token);

        var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderStats>();
    }
}