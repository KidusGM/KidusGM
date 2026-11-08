using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PMS.Data;
using PMS.Models;

namespace PMS.Pages.Positions;

public class IndexModel : PageModel
{
    private readonly PmsDbContext _db;

    public IndexModel(PmsDbContext db)
    {
        _db = db;
    }

    public List<Position> Positions { get; set; } = new();

    [BindProperty]
    public string NewPositionName { get; set; } = string.Empty;

    public async Task OnGetAsync()
    {
        Positions = await _db.Positions
            .OrderBy(x => x.Name)
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostAddAsync()
    {
        if (string.IsNullOrWhiteSpace(NewPositionName))
        {
            ModelState.AddModelError(nameof(NewPositionName), "Position name is required.");
            await OnGetAsync();
            return Page();
        }

        var name = NewPositionName.Trim();

        var exists = await _db.Positions
            .AnyAsync(x => x.Name.ToLower() == name.ToLower());

        if (exists)
        {
            ModelState.AddModelError(nameof(NewPositionName), "This position already exists.");
            await OnGetAsync();
            return Page();
        }

        _db.Positions.Add(new Position
        {
            Name = name
        });

        await _db.SaveChangesAsync();

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var position = await _db.Positions.FindAsync(id);

        if (position != null)
        {
            _db.Positions.Remove(position);
            await _db.SaveChangesAsync();
        }

        return RedirectToPage();
    }
}