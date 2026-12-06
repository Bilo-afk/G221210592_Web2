using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VetKlinik.Controllers;

/// <summary>
/// Rapor ekranı. Sayfa verileri sunucuda hazırlamaz; jQuery ile /api/raporlar/* REST uçlarından
/// JSON (DTO) olarak çeker ve Chart.js ile grafik çizer.
/// </summary>
[Authorize(Roles = Models.Roller.Admin)]
public class RaporlarController : Controller
{
    public IActionResult Index() => View();
}
