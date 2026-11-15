using Microsoft.AspNetCore.Mvc;
using PayrollManagementSystemMVC.Services;

namespace PayrollManagementSystemMVC.Controllers
{
    public class PayslipController : Controller
    {
        private readonly PayslipService _payslipService = new PayslipService();

        // Lab 21: payslip history
        public IActionResult Index(string? search, DateTime? periodFrom, DateTime? periodTo)
        {
            ViewBag.Search = search;
            ViewBag.From = periodFrom?.ToString("yyyy-MM-dd");
            ViewBag.To = periodTo?.ToString("yyyy-MM-dd");
            return View(_payslipService.SearchPayslips(search, periodFrom, periodTo));
        }

        // Lab 20/21: view (and print / save as PDF) one payslip
        public IActionResult Details(int id)
        {
            var payslip = _payslipService.GetPayslipById(id);
            if (payslip == null) return NotFound();
            return View(payslip);
        }

        // Lab 20: generate a payslip from an approved payroll
        [HttpPost]
        public IActionResult Generate(int payrollId)
        {
            int? payslipId = _payslipService.GeneratePayslip(payrollId, out string? error);
            if (payslipId == null)
            {
                TempData["Error"] = error ?? "The payslip could not be generated.";
                return RedirectToAction("Details", "Payroll", new { id = payrollId });
            }

            TempData["Success"] = "Payslip generated.";
            return RedirectToAction("Details", new { id = payslipId.Value });
        }
    }
}
