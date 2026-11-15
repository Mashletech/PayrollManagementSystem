namespace PayrollManagementSystemMVC.Models
{
    public class Payslip
    {
        public int PayslipId { get; set; }
        public int PayrollId { get; set; }
        public DateTime GeneratedAt { get; set; }

        // Shown as PS-00001, PS-00002, ...
        public string PayslipNumber => $"PS-{PayslipId:D5}";

        // Copied from the payroll / employee records for display
        public int EmployeeId { get; set; }
        public string EmployeeNumber { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string? Position { get; set; }
        public string? Department { get; set; }
        public DateTime PayPeriodStart { get; set; }
        public DateTime PayPeriodEnd { get; set; }
        public decimal GrossPay { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay { get; set; }

        // Attendance summary for the pay period (filled in for the detail view)
        public int DaysWorked { get; set; }
        public int Absences { get; set; }
        public decimal OvertimeHours { get; set; }
        public decimal LateUndertimeHours { get; set; }

        // Itemized breakdown (filled in for the detail view)
        public List<PayslipLine> Earnings { get; set; } = new List<PayslipLine>();
        public List<PayslipLine> Deductions { get; set; } = new List<PayslipLine>();
    }

    public class PayslipLine
    {
        public string Description { get; set; } = string.Empty;
        public string? Detail { get; set; }
        public decimal Amount { get; set; }
    }
}
