namespace PMS.Models;

public class PerformanceTarget
{
    public int Id { get; set; }

    public int GoalId { get; set; }

    public string? Target { get; set; }

    public string? TargetDefinition { get; set; }

    public string? KPI { get; set; }

    public decimal Weight { get; set; }

    public string TargetRule { get; set; } = "CanExceed";

    public decimal? ActualValue { get; set; }

    public decimal? AchievementPercent { get; set; }

    public decimal? Score { get; set; }

    public PerformanceGoal Goal { get; set; } = null!;
}