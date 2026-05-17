using API.Data;
using API.DTOs;
using API.Models;
using Microsoft.EntityFrameworkCore;
using FeatureHubSDK;

namespace API.Services
{
    public class TodoListService : ITodoListService
    {
        private readonly TodoContext _context;
        private readonly ILogger<TodoListService> _logger;
        private readonly IClientContext? _featureHub;

        public TodoListService(TodoContext context, ILogger<TodoListService> logger, IClientContext? featureHub)
        {
            _context = context;
            _logger = logger;
            _featureHub = featureHub;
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
                Priority = todo.Priority.ToString()
            };
        }

        private static TodoListDto ToDto(TodoList list)
        {
            return new TodoListDto
            {
                Id = list.Id,
                Name = list.Name,
                Created = list.Created,
                DueDate = list.DueDate,
                Todos = list.Todos
                    .OrderBy(todo => todo.Id)
                    .Select(ToDto)
                    .ToList()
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
                await _context.SaveChangesAsync();
            }
        }

        public async Task<TodoListDto> AddListAsync(string name)
        {
            var list = new TodoList { Name = name, Created = DateTime.UtcNow };
            _context.TodoLists.Add(list);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Added new list '{Name}' with ID {Id}", name, list.Id);
            return ToDto(list);
        }

        public async Task<bool> DeleteListAsync(int listId)
        {
            if (_featureHub == null || !_featureHub.IsSet("enableListDeletion") || !_featureHub["enableListDeletion"].IsEnabled)
            {
                _logger.LogWarning("List deletion feature is disabled or FeatureHub not configured.");
                return false;
            }

            var list = await _context.TodoLists.FindAsync(listId);
            if (list == null)
            {
                _logger.LogWarning("No list was found with ID {ListId}.", listId);
                return false;
            }

            _context.TodoLists.Remove(list);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Successfully deleted list with ID {ListId}.", listId);
            return true;
        }

        public async Task<List<TodoListDto>> GetAllListsAsync()
        {
            _logger.LogInformation("Retrieving all lists from database");
            var lists = await _context.TodoLists
                .Include(l => l.Todos)
                .OrderBy(l => l.Id)
                .ToListAsync();

            await ApplyAutomaticPrioritiesAsync(lists.SelectMany(l => l.Todos));

            return lists.Select(ToDto).ToList();
        }

        public async Task<ListValidationResult> SetListDueDateAsync(int listId, DateTime? dueDate)
        {
            var list = await _context.TodoLists
                .Include(l => l.Todos)
                .FirstOrDefaultAsync(l => l.Id == listId);

            if (list == null)
            {
                _logger.LogWarning("No list was found with ID {ListId}.", listId);
                return ListValidationResult.Fail("List was not found.");
            }

            if (dueDate.HasValue && dueDate.Value.Date < DateTime.UtcNow.Date)
            {
                return ListValidationResult.Fail("Due date cannot be in the past.");
            }

            list.DueDate = dueDate;
            await _context.SaveChangesAsync();
            _logger.LogInformation("Updated due date for list ID {ListId}", listId);
            return ListValidationResult.Ok(ToDto(list));
        }

        public async Task<TodoDto> AddTodoAsync(int listId, string text)
        {
            var todo = new Todo { Text = text, Created = DateTime.UtcNow, TodoListId = listId };
            _context.Todos.Add(todo);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Added todo '{Text}' to list {ListId}", text, listId);
            return ToDto(todo);
        }

        public async Task<TodoValidationResult> UpdateTodoAsync(int todoId, string newText)
        {
            var todo = await _context.Todos.FindAsync(todoId);
            if (todo == null)
            {
                _logger.LogWarning("Todo with ID {Id} not found for update", todoId);
                return TodoValidationResult.Fail("Todo was not found.");
            }

            if (todo.IsCompleted)
            {
                return TodoValidationResult.Fail("Completed todos cannot be edited.");
            }

            todo.Text = newText;
            await _context.SaveChangesAsync();
            _logger.LogInformation("Updated todo ID {Id} with new text", todoId);
            return TodoValidationResult.Ok(ToDto(todo));
        }

        public async Task<TodoValidationResult> SetPriorityAsync(int todoId, string priority)
        {
            var todo = await _context.Todos.FindAsync(todoId);
            if (todo == null)
            {
                _logger.LogWarning("Todo with ID {Id} not found for priority update", todoId);
                return TodoValidationResult.Fail("Todo was not found.");
            }

            if (todo.IsCompleted)
            {
                return TodoValidationResult.Fail("Completed todo priority cannot be changed.");
            }

            if (!Enum.TryParse<TodoPriority>(priority, true, out var parsedPriority))
            {
                return TodoValidationResult.Fail("Priority must be Low, Medium, High, or Critical.");
            }

            todo.Priority = parsedPriority;
            await _context.SaveChangesAsync();
            _logger.LogInformation("Updated priority for todo ID {Id}", todoId);
            return TodoValidationResult.Ok(ToDto(todo));
        }

        public async Task<TodoValidationResult> CompleteTodoAsync(int todoId)
        {
            var todo = await _context.Todos.FindAsync(todoId);
            if (todo == null)
            {
                _logger.LogWarning("Todo with ID {Id} not found for completion", todoId);
                return TodoValidationResult.Fail("Todo was not found.");
            }

            todo.IsCompleted = true;
            await _context.SaveChangesAsync();
            _logger.LogInformation("Completed todo ID {Id}", todoId);
            return TodoValidationResult.Ok(ToDto(todo));
        }

        public async Task<TodoValidationResult> DeleteTodoAsync(int todoId)
        {
            var todo = await _context.Todos.FindAsync(todoId);
            if (todo == null)
            {
                _logger.LogWarning("Todo with ID {Id} not found for deletion", todoId);
                return TodoValidationResult.Fail("Todo was not found.");
            }

            _context.Todos.Remove(todo);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Deleted todo with ID {Id}", todoId);
            return TodoValidationResult.Ok();
        }

        public async Task<List<TodoDto>> GetTodosAsync(int listId)
        {
            _logger.LogInformation("Fetching todos for list ID {Id}", listId);
            var todos = await _context.Todos
                .Where(t => t.TodoListId == listId)
                .OrderBy(t => t.Id)
                .ToListAsync();

            await ApplyAutomaticPrioritiesAsync(todos);

            return todos.Select(ToDto).ToList();
        }
    }
}
