var builder = WebApplication.CreateBuilder(args);

// GetSection("ReverseProxy") gets the ReverseProxy section from appsettings.json.
// LoadFromConfig() loads the YARP route and cluster configuration from that section.
// YARP reads these routes and clusters to know where to forward incoming requests.
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// o is the options, AddPolicy adds a policy, the name of the policy is AllowReactPolicy, p represents the policy builder
var allowedOrigin = builder.Configuration["Cors:AllowedOrigin"] ?? "http://localhost:5173";// Looks for the AllowedOrigin value inside the Cors section in appsettings.json
builder.Services.AddCors(o => o.AddPolicy("AllowReactApp", p =>
    p.WithOrigins(allowedOrigin).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

var app = builder.Build();

app.UseCors("AllowReactApp");
app.MapReverseProxy();// makes YARP's reverse proxy endpoints available, maps the request to endpoint

app.Run();