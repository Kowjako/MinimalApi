using System.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using MinimalApi.Data;
using MinimalApi.Data.Entities;
using MinimalApi.Features.Todos.Dtos;

namespace MinimalApi.Features.Todos.Endpoints;

public static class TodosEndpoints
{
    public static void MapTodosEndpoints(this IEndpointRouteBuilder endpointRouteBuilder)
    {
        // groups share authorization, rate limiting, filters etc. so each endpoint in group will use the same
        var g = endpointRouteBuilder
            .MapGroup("api/v1/todos")
            .RequireAuthorization("TodoScope")
            .RequireRateLimiting("todos")
            .AddEndpointFilter(async (ctx, next) =>
            {
                var watch = Stopwatch.StartNew();
                try
                {
                    return await next(ctx);
                }
                finally
                {
                    var logger = ctx.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                    logger.LogInformation("Handler: {Ms} ms", watch.ElapsedMilliseconds);
                }
            })
            .WithTags("Todos"); // tags used for endpoints grouping

        g.MapGet("/", List)
         .WithSummary("Pobierz zadanie po ID")
         .WithDescription("Zwraca 404, gdy zadanie nie istnieje");

        g.MapGet("/{id:int}", Get).WithName("GetTodo")
            .CacheOutput(p => p.Expire(TimeSpan.FromMinutes(10)));

        g.MapPost("/", Create);

        g.MapPut("/{id:int}", Update);

        g.MapDelete("/{id:int}", Delete);
    }

    private static async Task<Ok<List<TodoDto>>> List(TodoDbContext ctx, CancellationToken ct, int afterId = 0, int limit = 20)
    {
        limit = Math.Clamp(limit, 1, 100);
        var items = await ctx.Todos.AsNoTracking()
                                   .Where(t => t.Id > afterId)
                                   .OrderBy(t => t.Id).Take(limit)
                                   .Select(t => new TodoDto(t.Id, t.Title, t.IsDone))
                                   .ToListAsync(ct);

        return TypedResults.Ok(items);
    }

    // Use Results<T1,T2> when multiple status codes can be returned
    private static async Task<Results<Ok<TodoDto>, NotFound>> Get(int id, TodoDbContext ctx, CancellationToken ct)
    {
        var item = await ctx.Todos.AsNoTracking()
                                  .Where(t => t.Id == id)
                                  .Select(t => new TodoDto(t.Id, t.Title, t.IsDone))
                                  .SingleOrDefaultAsync(ct);

        return item is null ? TypedResults.NotFound() : TypedResults.Ok(item);
    }

    private static async Task<Created<TodoDto>> Create(CreateTodoRequest request, TodoDbContext db, CancellationToken ct)
    {
        var todo = new Todo { Title = request.Title.Trim() };

        db.Todos.Add(todo);
        await db.SaveChangesAsync(ct);

        var dto = new TodoDto(todo.Id, todo.Title, todo.IsDone);

        return TypedResults.Created($"/api/v1/todos/{todo.Id}", dto);
    }
    private static async Task<Results<NoContent, NotFound>> Update(int id, UpdateTodoRequest request, TodoDbContext db, CancellationToken ct)
    {
        var todo = await db.Todos.FindAsync([id], ct);

        if (todo is null) return TypedResults.NotFound();

        todo.Title = request.Title.Trim();
        todo.IsDone = request.IsDone;
        await db.SaveChangesAsync(ct);

        return TypedResults.NoContent();
    }
    private static async Task<Results<NoContent, NotFound>> Delete(int id, TodoDbContext db, CancellationToken ct)
    {
        var todo = await db.Todos.FindAsync([id], ct);

        if (todo is null) return TypedResults.NotFound();

        db.Todos.Remove(todo);
        await db.SaveChangesAsync(ct);

        return TypedResults.NoContent();
    }
}
