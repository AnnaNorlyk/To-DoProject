using API.DTOs;

namespace API.Services
{
    public class TodoValidationResult
    {
        public bool Success { get; }
        public string? Error { get; }
        public TodoDto? Todo { get; }

        private TodoValidationResult(bool success, TodoDto? todo, string? error)
        {
            Success = success;
            Todo = todo;
            Error = error;
        }

        public static TodoValidationResult Ok(TodoDto? todo = null) => new(true, todo, null);

        public static TodoValidationResult Fail(string error) => new(false, null, error);
    }
}
