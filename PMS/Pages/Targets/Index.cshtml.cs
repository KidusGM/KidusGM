using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PMS.Data;
using PMS.Models;

namespace PMS.Pages.Targets;

public class IndexModel : PageModel
{
    private readonly PmsDbContext _db;

    public IndexModel(PmsDbContext db)
    {
        _db = db;
    }

    public List<PerformanceTarget> Targets { get; set; } = new();

    public List<PerformanceGoal> Goals { get; set; } = new();

    [BindProperty]
    public int GoalId { get; set; }

    [BindProperty]
    public string? Target { get; set; }

    [BindProperty]
    public string? TargetDefinition { get; set; }

    [BindProperty]
    public string? KPI { get; set; }

    [BindProperty]
    public decimal Weight { get; set; }

    [BindProperty]
    public string TargetRule { get; set; } = "CanExceed";

    [BindProperty]
    public int CalculateTargetId { get; set; }

    [BindProperty]
    public decimal ActualValue { get; set; }

    public async Task OnGetAsync()
    {
        await LoadDataAsync();
    }

    public async Task<IActionResult> OnPostAddAsync()
    {
        if (GoalId <= 0)
        {
            ModelState.AddModelError(nameof(GoalId), "Please select a goal.");
        }

        if (string.IsNullOrWhiteSpace(Target))
        {
            ModelState.AddModelError(nameof(Target), "Target is required.");
        }

        if (string.IsNullOrWhiteSpace(KPI))
        {
            ModelState.AddModelError(nameof(KPI), "KPI is required.");
        }

        if (Weight <= 0 || Weight > 100)
        {
            ModelState.AddModelError(
                nameof(Weight),
                "Weight must be greater than 0 and not more than 100.");
        }

        if (TargetRule != "CanExceed" && TargetRule != "CannotExceed")
        {
            ModelState.AddModelError(
                nameof(TargetRule),
                "Invalid target rule.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDataAsync();
            return Page();
        }

        var target = new PerformanceTarget
        {
            GoalId = GoalId,
            Target = string.IsNullOrWhiteSpace(Target)
                ? null
                : Target.Trim(),
            TargetDefinition = string.IsNullOrWhiteSpace(TargetDefinition)
                ? null
                : TargetDefinition.Trim(),
            KPI = string.IsNullOrWhiteSpace(KPI)
                ? null
                : KPI.Trim(),
            Weight = Weight,
            TargetRule = TargetRule
        };

        _db.PerformanceTargets.Add(target);

        await _db.SaveChangesAsync();

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCalculateAsync()
    {
        var target = await _db.PerformanceTargets
            .FirstOrDefaultAsync(x => x.Id == CalculateTargetId);

        if (target == null)
        {
            return NotFound();
        }

        if (!decimal.TryParse(target.Target, out var targetValue))
        {
            TempData["Error"] =
                "This target cannot be calculated because its Target value is not numeric.";

            return RedirectToPage();
        }

        if (targetValue <= 0)
        {
            TempData["Error"] =
                "The target value must be greater than zero.";

            return RedirectToPage();
        }

        if (ActualValue < 0)
        {
            TempData["Error"] =
                "Actual Value cannot be negative.";

            return RedirectToPage();
        }

        var achievementPercent =
            (ActualValue / targetValue) * 100;

        if (target.TargetRule == "CannotExceed")
        {
            achievementPercent =
                Math.Min(achievementPercent, 100);
        }

        var score =
            achievementPercent * target.Weight / 100;

        target.ActualValue = ActualValue;
        target.AchievementPercent = achievementPercent;
        target.Score = score;

        await _db.SaveChangesAsync();

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var target = await _db.PerformanceTargets.FindAsync(id);

        if (target != null)
        {
            _db.PerformanceTargets.Remove(target);
            await _db.SaveChangesAsync();
        }

        return RedirectToPage();
    }

    private async Task LoadDataAsync()
    {
        Goals = await _db.PerformanceGoals
            .Include(x => x.Position)
            .OrderBy(x => x.Position.Name)
            .ThenBy(x => x.Id)
            .ToListAsync();

        Targets = await _db.PerformanceTargets
            .Include(x => x.Goal)
                .ThenInclude(x => x.Position)
            .OrderBy(x => x.Goal.Position.Name)
            .ThenBy(x => x.GoalId)
            .ThenBy(x => x.Id)
            .ToListAsync();
    }
}