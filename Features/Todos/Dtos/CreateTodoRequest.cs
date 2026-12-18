using System.ComponentModel.DataAnnotations;

namespace MinimalApi.Features.Todos.Dtos;
public record CreateTodoRequest(
    [Required, StringLength(120, MinimumLength = 1)] string Title);