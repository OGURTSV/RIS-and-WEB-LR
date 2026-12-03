namespace backend.Models;

public class TaskHistory
{
    public int Id { get; set; }
    public int TaskId { get; set; }
    public int ChangedByUserId { get; set; }
    public string Action { get; set; } = "";
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
}
