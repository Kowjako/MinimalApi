using System.ComponentModel.DataAnnotations;

namespace MinimalApi.Features.Todos.Dtos;

public record UpdateTodoRequest(
    [Required, StringLength(120)] string Title, bool IsDone);