using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ReviewService.Data;
using ReviewService.Hubs;
using ReviewService.Services;
using MassTransit;
using ReviewService.Consumers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ReviewDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ReviewDb")));

builder.Services.AddStackExchangeRedisCache(options =>
{
    var redis = StackExchange.Redis.ConfigurationOptions.Parse(
        builder.Configuration["Redis"] ?? "localhost:6379");
    redis.AbortOnConnectFail = false;
    redis.ConnectTimeout = 1000;
    redis.AsyncTimeout = 1000;
    redis.SyncTimeout = 1000;
    options.ConfigurationOptions = redis;
});

builder.Services.AddControllers();

builder.Services.AddOutputCache(options =>
{
    options.AddPolicy("AdminReviewList", policy => policy
        .Cache()
        .Tag("AdminReviewList")
        .SetVaryByQuery("rating", "productId", "userId", "sortBy", "page", "hiddenOnly", "status", "reviewId")
        .Expire(TimeSpan.FromSeconds(60)),
        excludeDefaultPolicy: true);
});

builder.Services.AddSignalR();

var allowedOrigin = builder.Configuration["Cors:AllowedOrigin"] ?? "http://localhost:5173";
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
        policy.WithOrigins(allowedOrigin)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

var jwtKey = builder.Configuration["Jwt:Key"]!;
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };

    // SignalR sends the token in the query string
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var token = context.Request.Query["access_token"];
            if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs/reviews"))
            {
                context.Token = token;
            }
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddScoped<ReviewSummaryService>();
builder.Services.AddHostedService<ReviewSummaryBackgroundService>();

// registering and configuring the messaging system when the application starts.
// A consumer is a class that receives and processes a particular type of message.
builder.Services.AddMassTransit(x =>
{
    x.AddEntityFrameworkOutbox<ReviewDbContext>(o =>
    {
        o.UseSqlServer();
        o.UseBusOutbox();
    });

    // It tells MassTransit that ProductChangedConsumer is one of the consumers our application needs to use.
    x.AddConsumer<ProductChangedConsumer>();// registering the consumer
    x.AddConsumer<ProductDeletedConsumer>();
    x.AddConsumer<PurchaseRecordConsumer>();

// cfg is the RabbitMQ bus configuration object. We use it to configure the RabbitMQ connection and endpoints.
// cfg is the object through which we configure how MassTransit communicates with RabbitMQ.
    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host("localhost", "/", h => {h.Username("guest"); h.Password("guest");});
        cfg.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(5)));
        cfg.ConfigureEndpoints(context);// it configures which message should be routed to which consumer method. A ProductChanged message is routed to the endpoint for ProductChangedConsumer.
    });// configures its queue and the binding to the OrderPlaced(example only) exchange.
});

var app = builder.Build();

app.UseCors("AllowReactApp");
app.UseAuthentication();
app.UseAuthorization();
app.UseOutputCache();
app.MapHub<ReviewHub>("/hubs/reviews");
app.MapControllers();

app.Run();