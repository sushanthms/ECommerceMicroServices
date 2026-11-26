using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Primitives;

namespace ReviewService.Services;

public sealed class AdminReviewListCachePolicy : IOutputCachePolicy
{
    public static readonly AdminReviewListCachePolicy Instance = new();

    private AdminReviewListCachePolicy()
    {
    }

    public ValueTask CacheRequestAsync(OutputCacheContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;

        // Cache only GET requests from authenticated Admin users.
        bool shouldCache = HttpMethods.IsGet(httpContext.Request.Method) && httpContext.User.Identity?.IsAuthenticated == true && httpContext.User.IsInRole("Admin");

        context.EnableOutputCaching = true;
        context.AllowCacheLookup = shouldCache;
        context.AllowCacheStorage = shouldCache;
        context.AllowLocking = true;

        context.ResponseExpirationTimeSpan = TimeSpan.FromMinutes(2);

        // Create separate cache entries for these query parameters.
        context.CacheVaryByRules.QueryKeys = new StringValues(new[]
        {
            "rating",
            "productId",
            "userId",
            "sortBy",
            "page",
            "status",
            "hiddenOnly"
        });

        // Group these entries under one tag for invalidation.
        context.Tags.Add("AdminReviewList");

        return ValueTask.CompletedTask;
    }

    public ValueTask ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellationToken)
    {
        return ValueTask.CompletedTask;
    }

    public ValueTask ServeResponseAsync(OutputCacheContext context, CancellationToken cancellationToken)
    {
        var response = context.HttpContext.Response;

        // Do not store unsuccessful responses or responses with cookies.
        if (response.StatusCode != StatusCodes.Status200OK ||
            !StringValues.IsNullOrEmpty(response.Headers.SetCookie))
        {
            context.AllowCacheStorage = false;
        }

        return ValueTask.CompletedTask;
    }
}
