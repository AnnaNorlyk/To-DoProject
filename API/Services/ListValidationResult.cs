using API.DTOs;

namespace API.Services
{
    public class ListValidationResult
    {
        public bool Success { get; }
        public string? Error { get; }
        public TodoListDto? List { get; }

        private ListValidationResult(bool success, TodoListDto? list, string? error)
        {
            Success = success;
            List = list;
            Error = error;
        }

        public static ListValidationResult Ok(TodoListDto list) => new(true, list, null);

        public static ListValidationResult Fail(string error) => new(false, null, error);
    }
}
