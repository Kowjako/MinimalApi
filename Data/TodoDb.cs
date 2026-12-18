using Microsoft.EntityFrameworkCore;
using MinimalApi.Data.Entities;

namespace MinimalApi.Data;

public sealed class TodoDbContext(DbContextOptions<TodoDbContext> options) : DbContext(options)
{
    public DbSet<Todo> Todos => Set<Todo>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Todo>().Property(t => t.Title).HasMaxLength(120).IsRequired();
    }
}