using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayrollManagementSystemMVC.Services;

namespace PayrollManagementSystemMVC.Controllers
{
    public class PayrollController : Controller
    {
        private readonly PayrollService _payrollService = new PayrollService();
        private readonly EmployeeService _employeeService = new EmployeeService();

        public IActionResult Index(string? search, string? status, DateTime? periodFrom, DateTime? periodTo)
        {
            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.From = periodFrom?.ToString("yyyy-MM-dd");
            ViewBag.To = periodTo?.ToString("yyyy-MM-dd");
            return View(_payrollService.SearchPayrolls(search, status, periodFrom, periodTo));
        }

        public IActionResult Create()
        {
            ViewBag.Employees = _employeeService.GetAllEmployees();
            return View();
        }

        [HttpPost]
        public IActionResult Create(int employeeId, DateTime payPeriodStart, DateTime payPeriodEnd)
        {
            var error = _payrollService.ValidatePayrollRun(employeeId, payPeriodStart, payPeriodEnd);
            if (error != null)
            {
                ViewBag.Error = error;
                ViewBag.Employees = _employeeService.GetAllEmployees();
                return View();
            }

            var payroll = _payrollService.ProcessPayroll(employeeId, payPeriodStart, payPeriodEnd);
            return RedirectToAction("Details", new { id = payroll.PayrollId });
        }

        public IActionResult Details(int id)
        {
            var payroll = _payrollService.GetPayrollById(id);
            if (payroll == null) return NotFound();

            // Lab 20: lets the page show "Generate Payslip" or "View Payslip"
            ViewBag.PayslipId = new PayslipService().GetPayslipIdForPayroll(id);
            return View(payroll);
        }

        // Approve / Reject change data, so they only accept POST (form buttons), not plain links.
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Approve(int id)
        {
            if (_payrollService.UpdateStatus(id, "Approved"))
                TempData["Success"] = "Payroll approved. The record is now locked.";
            else
                TempData["Error"] = "This payroll is already finalized (approved or rejected) and can no longer be changed.";
            return RedirectToAction("Details", new { id });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Reject(int id)
        {
            if (_payrollService.UpdateStatus(id, "Rejected"))
                TempData["Success"] = "Payroll rejected. The record is now locked.";
            else
                TempData["Error"] = "This payroll is already finalized (approved or rejected) and can no longer be changed.";
            return RedirectToAction("Details", new { id });
        }

        public IActionResult Edit(int id)
        {
            var payroll = _payrollService.GetPayrollById(id);
            if (payroll == null) return NotFound();

            if (payroll.Status != "Pending")
            {
                TempData["Error"] = "Only Pending payrolls can be edited. This record is locked.";
                return RedirectToAction("Details", new { id });
            }
            return View(payroll);
        }

        [HttpPost]
        public IActionResult Edit(int id, decimal grossPay, decimal totalDeductions)
        {
            var payroll = _payrollService.GetPayrollById(id);
            if (payroll == null) return NotFound();

            var error = _payrollService.ValidateAdjustment(grossPay, totalDeductions);
            if (error != null)
            {
                ViewBag.Error = error;
                payroll.GrossPay = grossPay;
                payroll.TotalDeductions = totalDeductions;
                payroll.NetPay = grossPay - totalDeductions;
                return View(payroll);
            }

            if (!_payrollService.UpdatePayrollAmounts(id, grossPay, totalDeductions))
            {
                TempData["Error"] = "Only Pending payrolls can be edited. This record is locked.";
                return RedirectToAction("Details", new { id });
            }

            TempData["Success"] = "Payroll updated.";
            return RedirectToAction("Details", new { id });
        }
    }
}
