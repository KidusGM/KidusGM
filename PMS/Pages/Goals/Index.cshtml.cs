using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PMS.Data;
using PMS.Models;

namespace PMS.Pages.Goals;

public class IndexModel : PageModel
{
    private readonly PmsDbContext _db;

    public IndexModel(PmsDbContext db)
    {
        _db = db;
    }

    public List<PerformanceGoal> Goals { get; set; } = new();

    public List<Position> Positions { get; set; } = new();

    [BindProperty]
    public int PositionId { get; set; }

    [BindProperty]
    public string GoalObjective { get; set; } = string.Empty;

    [BindProperty]
    public string? TargetPeriod { get; set; }

    [BindProperty]
    public string? BudgetYear { get; set; }

    public async Task OnGetAsync()
    {
        await LoadDataAsync();
    }

    public async Task<IActionResult> OnPostAddAsync()
    {
        if (PositionId <= 0)
        {
            ModelState.AddModelError(nameof(PositionId), "Please select a position.");
        }

        if (string.IsNullOrWhiteSpace(GoalObjective))
        {
            ModelState.AddModelError(nameof(GoalObjective), "Goal / Objective is required.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDataAsync();
            return Page();
        }

        var goal = new PerformanceGoal
        {
            PositionId = PositionId,
            GoalObjective = GoalObjective.Trim(),
            TargetPeriod = string.IsNullOrWhiteSpace(TargetPeriod)
                ? null
                : TargetPeriod.Trim(),
            BudgetYear = BudgetYear
        };

        _db.PerformanceGoals.Add(goal);

        await _db.SaveChangesAsync();

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var goal = await _db.PerformanceGoals.FindAsync(id);

        if (goal != null)
        {
            _db.PerformanceGoals.Remove(goal);
            await _db.SaveChangesAsync();
        }

        return RedirectToPage();
    }

    private async Task LoadDataAsync()
    {
        Positions = await _db.Positions
            .OrderBy(x => x.Name)
            .ToListAsync();

        Goals = await _db.PerformanceGoals
            .Include(x => x.Position)
            .OrderBy(x => x.Position.Name)
            .ThenBy(x => x.Id)
            .ToListAsync();
    }
}