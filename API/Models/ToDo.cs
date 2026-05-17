using API.Models;
using System.ComponentModel.DataAnnotations.Schema;

public class Todo
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
    [Column("created")] 
    public DateTime Created { get; set; }
    [Column("due_date")]
    public DateTime? DueDate { get; set; }
    [Column("completed")]
    public bool IsCompleted { get; set; }
    public TodoPriority Priority { get; set; } = TodoPriority.Medium;
    [Column("todo_list_id")]
    public int TodoListId { get; set; }
    public TodoList? List { get; set; }

    public bool ApplyAutomaticPriority(DateTime now)
    {
        if (IsCompleted || DueDate is null || DueDate >= now || Priority == TodoPriority.Critical)
        {
            return false;
        }

        Priority = TodoPriority.Critical;
        return true;
    }
}
