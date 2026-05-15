namespace API.DTOs
{
    public class TodoDto
    {
        public int Id { get; set; }
        public string Text { get; set; } = "";
        public DateTime Created { get; set; }
        public DateTime? DueDate { get; set; }
        public bool IsCompleted { get; set; }
        public string Priority { get; set; } = "Medium";
        public int? DependsOnTodoId { get; set; }
    }
}
