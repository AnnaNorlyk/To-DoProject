using System.Collections.Generic;
using System.Threading.Tasks;
using API.DTOs;


namespace API.Services
{
    public interface ITodoListService
    {
        // Lists
        Task<TodoListDto> AddListAsync(string name);
        Task<bool> DeleteListAsync(int listId);
        Task<List<TodoListDto>> GetAllListsAsync();
        Task<ListValidationResult> SetListDueDateAsync(int listId, DateTime? dueDate);

        // Todos within a list
        Task<TodoDto> AddTodoAsync(int listId, string text);
        Task<TodoValidationResult> UpdateTodoAsync(int todoId, string newText);
        Task<TodoValidationResult> SetPriorityAsync(int todoId, string priority);
        Task<TodoValidationResult> CompleteTodoAsync(int todoId);
        Task<TodoValidationResult> DeleteTodoAsync(int todoId);
        Task<List<TodoDto>> GetTodosAsync(int listId);
    }
}
