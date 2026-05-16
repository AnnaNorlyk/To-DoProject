using API.Data;
using API.DTOs;
using API.Models;
using Microsoft.EntityFrameworkCore;
using FeatureHubSDK;

namespace API.Services
{
    public class TodoListService : ITodoListService
    {
        private readonly TodoContext _ctx;
        private readonly ILogger<TodoListService> _logger;
        private readonly IClientContext? _fh;

        public TodoListService(TodoContext ctx, ILogger<TodoListService> logger, IClientContext? fh)
        {
            _ctx = ctx;
            _logger = logger;
            _fh = fh;
        }

        private static TodoDto ToDto(Todo todo)
        {
            return new TodoDto
            {
                Id = todo.Id,
                Text = todo.Text,
                Created = todo.Created,
                DueDate = todo.DueDate,
                IsCompleted = todo.IsCompleted,
                Priority = todo.Priority.ToString(),
                DependsOnTodoId = todo.DependsOnTodoId
            };
        }

        private async Task ApplyAutomaticPrioritiesAsync(IEnumerable<Todo> todos)
        {
            var now = DateTime.UtcNow;
            var changed = false;

            foreach (var todo in todos)
            {
                if (todo.ApplyAutomaticPriority(now))
                {
                    changed = true;
                }
            }

            if (changed)
            {
                await _ctx.SaveChangesAsync();
            }
        }

        private async Task<bool> CreatesCircularDependencyAsync(int todoId, int dependsOnTodoId)
        {
            var currentId = dependsOnTodoId;

            while (true)
            {
                if (currentId == todoId)
                {
                    return true;
                }

                var nextId = await _ctx.Todos
                    .Where(t => t.Id == currentId)
                    .Select(t => t.DependsOnTodoId)
                    .FirstOrDefaultAsync();

                if (nextId is null)
                {
                    return false;
                }

                currentId = nextId.Value;
            }
        }

        public async Task<TodoListDto> AddListAsync(string name)
        {
            var list = new TodoList { Name = name, Created = DateTime.UtcNow };
            _ctx.TodoLists.Add(list);
            await _ctx.SaveChangesAsync();
            _logger.LogInformation("Added new list '{Name}' with ID {Id}", name, list.Id);
            return new TodoListDto
            {
                Id = list.Id,
                Name = list.Name,
                Created = list.Created,
                Todos = new List<TodoDto>()
            };
        }

        public async Task<bool> DeleteListAsync(int listId)
        {
            if (_fh == null || !_fh.IsSet("enableListDeletion") || !_fh["enableListDeletion"].IsEnabled)
            {
                _logger.LogWarning("List deletion feature is disabled or FeatureHub not configured.");
                return false;
            }

            var list = await _ctx.TodoLists.FindAsync(listId);
            if (list == null)
            {
                _logger.LogWarning("No list was found with ID {ListId}.", listId);
                return false;
            }

            _ctx.TodoLists.Remove(list);
            await _ctx.SaveChangesAsync();
            _logger.LogInformation("Successfully deleted list with ID {ListId}.", listId);
            return true;
        }

        public async Task<List<TodoListDto>> GetAllListsAsync()
        {
            _logger.LogInformation("Retrieving all lists from database");
            var lists = await _ctx.TodoLists
                .Include(l => l.Todos)
                .OrderBy(l => l.Id)
                .ToListAsync();

            await ApplyAutomaticPrioritiesAsync(lists.SelectMany(l => l.Todos));

            return lists.Select(l => new TodoListDto
            {
                Id = l.Id,
                Name = l.Name,
                Created = l.Created,
                Todos = l.Todos.Select(ToDto).ToList()
            }).ToList();
        }

        public async Task<TodoDto> AddTodoAsync(int listId, string text)
        {
            var todo = new Todo { Text = text, Created = DateTime.UtcNow, TodoListId = listId };
            _ctx.Todos.Add(todo);
            await _ctx.SaveChangesAsync();
            _logger.LogInformation("Added todo '{Text}' to list {ListId}", text, listId);
            return ToDto(todo);
        }

        public async Task<TodoDto?> UpdateTodoAsync(int todoId, string newText)
        {
            var todo = await _ctx.Todos.FindAsync(todoId);
            if (todo == null)
            {
                _logger.LogWarning("Todo with ID {Id} not found for update", todoId);
                return null;
            }

            todo.Text = newText;
            await _ctx.SaveChangesAsync();
            _logger.LogInformation("Updated todo ID {Id} with new text", todoId);
            return ToDto(todo);
        }

        public async Task<TodoValidationResult> CompleteTodoAsync(int todoId)
        {
            var todo = await _ctx.Todos
                .Include(t => t.DependsOnTodo)
                .FirstOrDefaultAsync(t => t.Id == todoId);

            if (todo == null)
            {
                _logger.LogWarning("Todo with ID {Id} not found for completion", todoId);
                return TodoValidationResult.Fail("Todo was not found.");
            }

            if (todo.DependsOnTodo != null && !todo.DependsOnTodo.IsCompleted)
            {
                return TodoValidationResult.Fail("Todo cannot be completed until its dependency is completed.");
            }

            todo.IsCompleted = true;
            await _ctx.SaveChangesAsync();
            _logger.LogInformation("Completed todo ID {Id}", todoId);
            return TodoValidationResult.Ok(ToDto(todo));
        }

        public async Task<TodoValidationResult> SetDependencyAsync(int todoId, int? dependsOnTodoId)
        {
            var todo = await _ctx.Todos.FindAsync(todoId);
            if (todo == null)
            {
                _logger.LogWarning("Todo with ID {Id} not found for dependency update", todoId);
                return TodoValidationResult.Fail("Todo was not found.");
            }

            if (todo.IsCompleted)
            {
                return TodoValidationResult.Fail("Completed todo dependencies cannot be changed.");
            }

            if (dependsOnTodoId is null)
            {
                todo.DependsOnTodoId = null;
                await _ctx.SaveChangesAsync();
                return TodoValidationResult.Ok(ToDto(todo));
            }

            if (dependsOnTodoId == todoId)
            {
                return TodoValidationResult.Fail("Todo cannot depend on itself.");
            }

            var dependency = await _ctx.Todos.FindAsync(dependsOnTodoId.Value);
            if (dependency == null)
            {
                return TodoValidationResult.Fail("Dependency todo was not found.");
            }

            if (dependency.TodoListId != todo.TodoListId)
            {
                return TodoValidationResult.Fail("Todo can only depend on another todo in the same list.");
            }

            if (await CreatesCircularDependencyAsync(todoId, dependsOnTodoId.Value))
            {
                return TodoValidationResult.Fail("Dependency would create a circular dependency.");
            }

            todo.DependsOnTodoId = dependsOnTodoId;
            await _ctx.SaveChangesAsync();
            _logger.LogInformation("Set dependency for todo ID {Id} to {DependencyId}", todoId, dependsOnTodoId);
            return TodoValidationResult.Ok(ToDto(todo));
        }

        public async Task<bool> DeleteTodoAsync(int todoId)
        {
            var todo = await _ctx.Todos.FindAsync(todoId);
            if (todo == null)
            {
                _logger.LogWarning("Todo with ID {Id} not found for deletion", todoId);
                return false;
            }

            var hasDependents = await _ctx.Todos.AnyAsync(t => t.DependsOnTodoId == todoId);
            if (hasDependents)
            {
                _logger.LogWarning("Todo with ID {Id} cannot be deleted because other todos depend on it", todoId);
                return false;
            }

            _ctx.Todos.Remove(todo);
            await _ctx.SaveChangesAsync();
            _logger.LogInformation("Deleted todo with ID {Id}", todoId);
            return true;
        }

        public async Task<List<TodoDto>> GetTodosAsync(int listId)
        {
            _logger.LogInformation("Fetching todos for list ID {Id}", listId);
            var todos = await _ctx.Todos
                .Where(t => t.TodoListId == listId)
                .OrderBy(t => t.Id)
                .ToListAsync();

            await ApplyAutomaticPrioritiesAsync(todos);

            return todos.Select(ToDto).ToList();
        }
    }
}
