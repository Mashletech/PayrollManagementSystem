namespace PayrollManagementSystemMVC.Models
{
    // ----- Lab 23: payroll summary -----
    public class PayrollStatusRow
    {
        public string Status { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal GrossPay { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay { get; set; }
    }

    public class PayrollEmployeeRow
    {
        public string EmployeeName { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal GrossPay { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay { get; set; }
    }

    public class PayrollSummaryReport
    {
        public int TotalPayrolls { get; set; }
        public decimal TotalGross { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal TotalNet { get; set; }
        public List<PayrollStatusRow> ByStatus { get; set; } = new List<PayrollStatusRow>();
        public List<PayrollEmployeeRow> ByEmployee { get; set; } = new List<PayrollEmployeeRow>();
    }

    // ----- Lab 24: attendance report -----
    public class AttendanceReportRow
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public int DaysPresent { get; set; }
        public int Absences { get; set; }
        public int LateDays { get; set; }
        public decimal LateHours { get; set; }
        public decimal UndertimeHours { get; set; }
        public decimal OvertimeHours { get; set; }
        public decimal TotalHoursWorked { get; set; }
    }

    // ----- Lab 24: deduction report -----
    public class DeductionReportRow
    {
        public string EmployeeName { get; set; } = string.Empty;
        public string EmployeeNumber { get; set; } = string.Empty;
        public string DeductionName { get; set; } = string.Empty;
        public string DeductionType { get; set; } = string.Empty;
        public decimal Rate { get; set; }          // the fixed amount or the percentage
        public bool IsCustom { get; set; }         // a custom amount was set for this employee
        public decimal ComputedAmount { get; set; }
    }

    public class DeductionTypeSummaryRow
    {
        public string DeductionName { get; set; } = string.Empty;
        public string DeductionType { get; set; } = string.Empty;
        public int EmployeesAssigned { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class DeductionReport
    {
        public List<DeductionReportRow> Rows { get; set; } = new List<DeductionReportRow>();
        public List<DeductionTypeSummaryRow> ByType { get; set; } = new List<DeductionTypeSummaryRow>();
        public decimal GrandTotal { get; set; }
    }
}
