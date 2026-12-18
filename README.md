# ASP.NET Core Minimal API — szybka ściąga

Przykładowe API listy zadań w .NET 10 z EF Core i SQLite. Kod pokazuje, jak grupować endpointy, zwracać typowane odpowiedzi przez `TypedResults`, walidować dane przez Data Annotations oraz dodać JWT, limit żądań i `ProblemDetails`.

- [`Program.cs`](Program.cs) — konfiguracja usług, middleware, OpenAPI i health check.
- [`TodosEndpoints.cs`](Features/Todos/Endpoints/TodosEndpoints.cs) — CRUD, paginacja po `afterId` i filtr mierzący czas obsługi żądania.

## Uruchomienie lokalne

Zainstaluj SDK .NET 10 i narzędzie `dotnet-ef` w wersji `10.0.16`. W katalogu projektu wykonaj:

```bash
dotnet ef database update
dotnet run --launch-profile http
```

- Scalar — `http://localhost:5039/scalar/v1`
- OpenAPI — `http://localhost:5039/openapi/v1.json`
- Health check — `http://localhost:5039/health`

## Endpointy zadań

| Metoda i ścieżka | Działanie |
| --- | --- |
| `GET /api/v1/todos?afterId=0&limit=20` | Lista zadań z paginacją |
| `GET /api/v1/todos/{id}` | Odczyt zadania |
| `POST /api/v1/todos` | Dodanie zadania, np. `{"title":"Przeczytać ściągę"}` |
| `PUT /api/v1/todos/{id}` | Aktualizacja pól `title` i `isDone` |
| `DELETE /api/v1/todos/{id}` | Usunięcie zadania |

Przed wywołaniem endpointów zadań ustaw `Auth__Authority` i `Auth__Audience` w zmiennych środowiskowych. Wysyłaj nagłówek `Authorization: Bearer <token>` z tokenem JWT zawierającym claim `permission` o wartości `todos:rw`.
