using PayrollManagementSystemMVC.Models;

namespace PayrollManagementSystemMVC.Services
{
    // Builds the data for the reports. It reuses the existing services so the reports
    // follow exactly the same rules as the rest of the system.
    public class ReportService
    {
        // Lab 22: all payroll records of one employee
        public List<Payroll> GetEmployeePayrollReport(int employeeId, string? status, DateTime? fromDate, DateTime? toDate)
        {
            return new PayrollService()
                .SearchPayrolls(null, status, fromDate, toDate)
                .Where(p => p.EmployeeId == employeeId)
                .OrderBy(p => p.PayPeriodStart)
                .ToList();
        }

        // Lab 23: totals for all payrolls, by status and by employee
        public PayrollSummaryReport GetPayrollSummary(string? status, DateTime? fromDate, DateTime? toDate)
        {
            var payrolls = new PayrollService().SearchPayrolls(null, status, fromDate, toDate);

            var report = new PayrollSummaryReport
            {
                TotalPayrolls = payrolls.Count,
                TotalGross = payrolls.Sum(p => p.GrossPay),
                TotalDeductions = payrolls.Sum(p => p.TotalDeductions),
                TotalNet = payrolls.Sum(p => p.NetPay)
            };

            report.ByStatus = payrolls
                .GroupBy(p => p.Status)
                .Select(g => new PayrollStatusRow
                {
                    Status = g.Key,
                    Count = g.Count(),
                    GrossPay = g.Sum(p => p.GrossPay),
                    TotalDeductions = g.Sum(p => p.TotalDeductions),
                    NetPay = g.Sum(p => p.NetPay)
                })
                .OrderBy(r => r.Status)
                .ToList();

            report.ByEmployee = payrolls
                .GroupBy(p => p.EmployeeId)
                .Select(g => new PayrollEmployeeRow
                {
                    EmployeeName = g.First().EmployeeName ?? "",
                    Count = g.Count(),
                    GrossPay = g.Sum(p => p.GrossPay),
                    TotalDeductions = g.Sum(p => p.TotalDeductions),
                    NetPay = g.Sum(p => p.NetPay)
                })
                .OrderBy(r => r.EmployeeName)
                .ToList();

            return report;
        }

        // Lab 24: attendance totals per employee
        public List<AttendanceReportRow> GetAttendanceReport(int? employeeId, DateTime? fromDate, DateTime? toDate)
        {
            IEnumerable<Attendance> records = new AttendanceService().GetAllAttendance();

            if (employeeId.HasValue)
                records = records.Where(a => a.EmployeeId == employeeId.Value);
            if (fromDate.HasValue)
                records = records.Where(a => a.AttendanceDate.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                records = records.Where(a => a.AttendanceDate.Date <= toDate.Value.Date);

            return records
                .GroupBy(a => a.EmployeeId)
                .Select(g => new AttendanceReportRow
                {
                    EmployeeId = g.Key,
                    EmployeeName = g.First().EmployeeName ?? "",
                    DaysPresent = g.Count(a => a.Status != "Absent"),
                    Absences = g.Count(a => a.Status == "Absent"),
                    LateDays = g.Count(a => a.LateHours > 0),
                    LateHours = g.Sum(a => a.LateHours),
                    UndertimeHours = g.Sum(a => a.UndertimeHours),
                    OvertimeHours = g.Sum(a => a.OvertimeHours),
                    TotalHoursWorked = g.Sum(a => a.HoursWorked ?? 0)
                })
                .OrderBy(r => r.EmployeeName)
                .ToList();
        }

        // Lab 24: every active deduction per employee, plus totals per deduction type
        public DeductionReport GetDeductionReport(int? employeeId)
        {
            var employees = new EmployeeService().GetAllEmployees();
            if (employeeId.HasValue)
                employees = employees.Where(e => e.EmployeeId == employeeId.Value).ToList();

            var salaryService = new SalaryService();
            var deductionService = new DeductionService();
            var report = new DeductionReport();

            foreach (var emp in employees)
            {
                decimal basicSalary = salaryService.GetCurrentSalaryForEmployee(emp.EmployeeId)?.BasicSalary ?? 0;

                foreach (var d in deductionService.ComputeDeductionsForEmployee(emp.EmployeeId, basicSalary))
                {
                    report.Rows.Add(new DeductionReportRow
                    {
                        EmployeeName = emp.FirstName + " " + emp.LastName,
                        EmployeeNumber = emp.EmployeeNumber,
                        DeductionName = d.DeductionName ?? "",
                        DeductionType = d.DeductionType ?? "",
                        Rate = d.Amount,
                        IsCustom = d.CustomAmount.HasValue,
                        ComputedAmount = Math.Round(d.ComputedAmount, 2)
                    });
                }
            }

            report.ByType = report.Rows
                .GroupBy(r => new { r.DeductionName, r.DeductionType })
                .Select(g => new DeductionTypeSummaryRow
                {
                    DeductionName = g.Key.DeductionName,
                    DeductionType = g.Key.DeductionType,
                    EmployeesAssigned = g.Count(),
                    TotalAmount = g.Sum(r => r.ComputedAmount)
                })
                .OrderBy(r => r.DeductionName)
                .ToList();

            report.GrandTotal = report.Rows.Sum(r => r.ComputedAmount);
            return report;
        }
    }
}
