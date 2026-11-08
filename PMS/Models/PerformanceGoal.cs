namespace PMS.Models;

public class PerformanceGoal
{
    public int Id { get; set; }

    public int PositionId { get; set; }

    public string GoalObjective { get; set; } = string.Empty;

    public string? TargetPeriod { get; set; }

    public string? BudgetYear { get; set; }

    public Position Position { get; set; } = null!;

    public ICollection<PerformanceTarget> Targets { get; set; }
        = new List<PerformanceTarget>();
}