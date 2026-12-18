using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using MinimalApi.Data;
using MinimalApi.Features.Todos.Endpoints;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(); // documnetation generator for openApi
builder.Services.AddValidation(); // validation using built in DataModel Annotations
builder.Services.AddHealthChecks(); // built-in health checks

// output cache, not the same as IMemoryCache which we can inject and check cache hit/miss
// output cache , caches whole http responses, if missed then pipeline run endpoint -> service -> db
builder.Services.AddOutputCache(); 

// use RFC 9110 problem responses
builder.Services.AddProblemDetails(opt =>
{
    // customize problem details response
    opt.CustomizeProblemDetails = ctx => ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
});

builder.Services.AddDbContext<TodoDbContext>(opt =>
{
    opt.UseSqlite(builder.Configuration.GetConnectionString("Todos") ?? "DataSource=todos.db");
});

// configure authentication with default Jwt berare scheme
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(o =>
                {
                    o.Authority = builder.Configuration["Auth:Authority"];
                    o.Audience = builder.Configuration["Auth:Audience"];
                });

// add authroization policies
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("TodoScope", p => p.RequireAuthenticatedUser().RequireClaim("permission", "todos:rw"));

// throttling / rate-limiter
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // it means in 1 minute allow up to 60 requests, 61 request will receive 429
    // currently this is GLOBAL FOR ALL USERS, if we want to get 60 request in 1 minute per user for example
    // we need to use partitionKey
    o.AddFixedWindowLimiter("todos", w =>
    {
        w.PermitLimit = 60;
        w.Window = TimeSpan.FromMinutes(1);
        w.QueueLimit = 0;
    });

    // here we have partitionkey, so per single ip address we allow up to 60 requests withtin 1 minute
    o.AddPolicy("todosThrottlingPerIpAddress", ctx =>
        RateLimitPartition.GetFixedWindowLimiter(partitionKey: ctx.Connection.RemoteIpAddress,
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 60,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

var app = builder.Build();

app.UseExceptionHandler(); // default error handling middleware
app.UseStatusCodePages(); // fill empty body for 400-599 status codes with ProblemDetails

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").DisableRateLimiting();

app.MapTodosEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // generates /openapi/v1.json documentation
    app.MapScalarApiReference(); // instead of swagger, use /scalar/v1
}

app.Run();