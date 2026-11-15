using Microsoft.AspNetCore.Mvc;
using PayrollManagementSystemMVC.Services;

namespace PayrollManagementSystemMVC.Controllers
{
    public class ReportController : Controller
    {
        private readonly ReportService _reportService = new ReportService();
        private readonly EmployeeService _employeeService = new EmployeeService();

        public IActionResult Index()
        {
            return View();
        }

        // Lab 22: Employee payroll report
        public IActionResult EmployeePayroll(int? employeeId, string? status, DateTime? periodFrom, DateTime? periodTo)
        {
            var employees = _employeeService.GetAllEmployees();
            ViewBag.Employees = employees;
            ViewBag.EmployeeId = employeeId;
            ViewBag.Status = status;
            SetPeriod(periodFrom, periodTo);

            if (!employeeId.HasValue)
            {
                return View(new List<Models.Payroll>());
            }

            ViewBag.SelectedEmployee = employees.FirstOrDefault(e => e.EmployeeId == employeeId.Value);
            return View(_reportService.GetEmployeePayrollReport(employeeId.Value, status, periodFrom, periodTo));
        }

        // Lab 23: Payroll summary report
        public IActionResult PayrollSummary(string? status, DateTime? periodFrom, DateTime? periodTo)
        {
            ViewBag.Status = status;
            SetPeriod(periodFrom, periodTo);
            return View(_reportService.GetPayrollSummary(status, periodFrom, periodTo));
        }

        // Lab 24: Attendance report
        public IActionResult Attendance(int? employeeId, DateTime? periodFrom, DateTime? periodTo)
        {
            ViewBag.Employees = _employeeService.GetAllEmployees();
            ViewBag.EmployeeId = employeeId;
            SetPeriod(periodFrom, periodTo);
            return View(_reportService.GetAttendanceReport(employeeId, periodFrom, periodTo));
        }

        // Lab 24: Deduction report
        public IActionResult Deductions(int? employeeId)
        {
            ViewBag.Employees = _employeeService.GetAllEmployees();
            ViewBag.EmployeeId = employeeId;
            return View(_reportService.GetDeductionReport(employeeId));
        }

        private void SetPeriod(DateTime? periodFrom, DateTime? periodTo)
        {
            ViewBag.From = periodFrom?.ToString("yyyy-MM-dd");
            ViewBag.To = periodTo?.ToString("yyyy-MM-dd");

            string text = "All dates";
            if (periodFrom.HasValue && periodTo.HasValue)
                text = periodFrom.Value.ToString("MMM d, yyyy") + " - " + periodTo.Value.ToString("MMM d, yyyy");
            else if (periodFrom.HasValue)
                text = "From " + periodFrom.Value.ToString("MMM d, yyyy");
            else if (periodTo.HasValue)
                text = "Up to " + periodTo.Value.ToString("MMM d, yyyy");
            ViewBag.PeriodText = text;
        }
    }
}
