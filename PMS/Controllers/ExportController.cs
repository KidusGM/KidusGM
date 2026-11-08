using Microsoft.AspNetCore.Mvc;
using PMS.Services;

namespace PMS.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExportController : ControllerBase
{
    private readonly ExportFieldService _exportFieldService;

    public ExportController(ExportFieldService exportFieldService)
    {
        _exportFieldService = exportFieldService;
    }

    [HttpGet("fields")]
    public IActionResult GetFields()
    {
        var fields = _exportFieldService.GetFields();

        return Ok(fields);
    }
}