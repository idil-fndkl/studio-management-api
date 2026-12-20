using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Tahsilat ve bekleyen aidat raporlarını ReportService'ten alıp döndürür.
[ApiController]
[Route("api/reports")]
public class ReportsController(ReportService service) : ControllerBase
{
    // date verilmezse bugün (İstanbul) kullanılır. Örnek: ?date=2026-12-20
    [HttpGet("getCollectionSummary")]
    public ActionResult<CollectionSummaryDto> GetSummary([FromQuery] DateOnly? date) => Ok(service.GetSummary(date));

    [HttpGet("getMonthlyCollections")]
    public ActionResult<IReadOnlyList<MonthlyCollectionDto>> GetMonthly([FromQuery] DateOnly? date, [FromQuery] int months = 6)
        => Ok(service.GetMonthly(date, months));

    [HttpGet("getPendingDues")]
    public ActionResult<IReadOnlyList<PendingDueDto>> GetPendingDues() => Ok(service.GetPendingDues());
}
