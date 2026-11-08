namespace PMS.Models;

public class Position
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ICollection<PerformanceGoal> PerformanceGoals { get; set; }
        = new List<PerformanceGoal>();
}