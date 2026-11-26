using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ReviewService.Services
{
    public class ReviewSummaryBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ReviewSummaryBackgroundService> _logger;

        public ReviewSummaryBackgroundService(IServiceScopeFactory scopeFactory, ILogger<ReviewSummaryBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // ReviewSummaryService and AppDbContext are Scoped.
                    using var scope = _scopeFactory.CreateScope();

                    var summaryService = scope.ServiceProvider.GetRequiredService<ReviewSummaryService>();

                    await summaryService.RefreshSummaryAsync();

                    _logger.LogInformation("Review summary refreshed successfully.");
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while refreshing review summary.");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
