using MySqlConnector;
using PayrollManagementSystemMVC.Models;
using PayrollManagementSystemMVC.Models.Database;

namespace PayrollManagementSystemMVC.Services
{
    public class PayslipService
    {
        private const string Peso = "₱"; // peso sign

        private const string SelectBase = @"
            SELECT s.payslip_id, s.payroll_id, s.generated_at,
                   p.employee_id, p.pay_period_start, p.pay_period_end,
                   p.gross_pay, p.total_deductions, p.net_pay,
                   e.employee_number, e.first_name, e.last_name, e.position, e.department
            FROM payslip s
            INNER JOIN payroll p ON s.payroll_id = p.payroll_id
            INNER JOIN employees e ON p.employee_id = e.employee_id";

        // Lab 20: id of the payslip already generated for a payroll (null if none yet)
        public int? GetPayslipIdForPayroll(int payrollId)
        {
            using var conn = DbConnection.GetConnection();
            conn.Open();

            string query = "SELECT payslip_id FROM payslip WHERE payroll_id = @id ORDER BY payslip_id LIMIT 1";
            using var cmd = new MySqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@id", payrollId);
            object? result = cmd.ExecuteScalar();
            if (result == null || result == DBNull.Value) return null;
            return Convert.ToInt32(result);
        }

        // Lab 20: generate a payslip from an approved payroll.
        // Returns the payslip id, or null with an error message when it can't be generated.
        public int? GeneratePayslip(int payrollId, out string? error)
        {
            error = null;

            var payroll = new PayrollService().GetPayrollById(payrollId);
            if (payroll == null)
            {
                error = "Payroll record not found.";
                return null;
            }
            if (payroll.Status != "Approved")
            {
                error = "A payslip can only be generated from an approved payroll.";
                return null;
            }

            // One payslip per payroll: if it already exists, just return it
            int? existing = GetPayslipIdForPayroll(payrollId);
            if (existing.HasValue) return existing;

            using var conn = DbConnection.GetConnection();
            conn.Open();

            string query = "INSERT INTO payslip (payroll_id) VALUES (@payrollId)";
            using var cmd = new MySqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@payrollId", payrollId);
            cmd.ExecuteNonQuery();
            return (int)cmd.LastInsertedId;
        }

        // Lab 21: payslip history, with search and a pay period filter
        public List<Payslip> SearchPayslips(string? keyword, DateTime? fromDate, DateTime? toDate)
        {
            var list = new List<Payslip>();
            using var conn = DbConnection.GetConnection();
            conn.Open();

            var conditions = new List<string>();
            using var cmd = new MySqlCommand();
            cmd.Connection = conn;

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                conditions.Add(@"(e.first_name LIKE @kw OR e.last_name LIKE @kw
                    OR CONCAT(e.first_name, ' ', e.last_name) LIKE @kw
                    OR e.employee_number LIKE @kw
                    OR CONCAT('PS-', LPAD(s.payslip_id, 5, '0')) LIKE @kw)");
                cmd.Parameters.AddWithValue("@kw", $"%{keyword.Trim()}%");
            }
            if (fromDate.HasValue)
            {
                conditions.Add("p.pay_period_end >= @fromDate");
                cmd.Parameters.AddWithValue("@fromDate", fromDate.Value.Date);
            }
            if (toDate.HasValue)
            {
                conditions.Add("p.pay_period_start <= @toDate");
                cmd.Parameters.AddWithValue("@toDate", toDate.Value.Date);
            }

            string where = conditions.Count > 0 ? " WHERE " + string.Join(" AND ", conditions) : "";
            cmd.CommandText = SelectBase + where + " ORDER BY s.generated_at DESC, s.payslip_id DESC";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(MapReaderToPayslip(reader));
            }
            return list;
        }

        // One payslip with its full earnings / deductions breakdown
        public Payslip? GetPayslipById(int payslipId)
        {
            Payslip? payslip = null;
            using (var conn = DbConnection.GetConnection())
            {
                conn.Open();
                string query = SelectBase + " WHERE s.payslip_id = @id";
                using var cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@id", payslipId);
                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    payslip = MapReaderToPayslip(reader);
                }
            }

            if (payslip == null) return null;
            BuildBreakdown(payslip);
            return payslip;
        }

        // Rebuilds the itemized lines from the same rules the payroll engine uses.
        // Gross pay, total deductions and net pay always come from the saved (and, once
        // approved, locked) payroll record, so the totals on the payslip never change.
        // If a line item no longer adds up exactly (for example the payroll was edited
        // before approval), the difference is shown as an "Adjustments" line.
        private void BuildBreakdown(Payslip s)
        {
            var salaryService = new SalaryService();
            var attendanceService = new AttendanceService();
            var deductionService = new DeductionService();

            // Salary that was in effect for this pay period
            var salaryHistory = salaryService.GetSalaryHistory(s.EmployeeId); // newest first
            var salary = salaryHistory.FirstOrDefault(x => x.EffectiveDate.Date <= s.PayPeriodEnd.Date)
                         ?? salaryHistory.LastOrDefault();
            decimal basicSalary = salary?.BasicSalary ?? 0;
            decimal dailyRate = basicSalary / PayrollService.StandardWorkingDaysPerMonth;
            decimal hourlyRate = dailyRate / 8m;

            var periodAttendance = attendanceService.GetAttendanceByEmployee(s.EmployeeId)
                .Where(a => a.AttendanceDate.Date >= s.PayPeriodStart.Date
                         && a.AttendanceDate.Date <= s.PayPeriodEnd.Date)
                .ToList();

            s.DaysWorked = periodAttendance.Count(a => a.Status != "Absent");
            s.Absences = periodAttendance.Count(a => a.Status == "Absent");
            s.OvertimeHours = periodAttendance.Sum(a => a.OvertimeHours);
            s.LateUndertimeHours = periodAttendance.Sum(a => a.LateHours + a.UndertimeHours);

            // ----- Earnings -----
            decimal basePay = Math.Round(dailyRate * s.DaysWorked, 2);
            decimal overtimePay = Math.Round(s.OvertimeHours * hourlyRate * PayrollService.OvertimeMultiplier, 2);
            decimal lateUndertime = Math.Round(s.LateUndertimeHours * hourlyRate, 2);

            s.Earnings.Add(new PayslipLine
            {
                Description = "Basic pay",
                Detail = $"{s.DaysWorked} day(s) x {Peso}{dailyRate:N2} per day",
                Amount = basePay
            });
            if (s.OvertimeHours > 0)
            {
                s.Earnings.Add(new PayslipLine
                {
                    Description = "Overtime pay",
                    Detail = $"{s.OvertimeHours:N2} hr(s) x {Peso}{hourlyRate:N2} x {PayrollService.OvertimeMultiplier}",
                    Amount = overtimePay
                });
            }
            if (s.LateUndertimeHours > 0)
            {
                s.Earnings.Add(new PayslipLine
                {
                    Description = "Late / undertime",
                    Detail = $"{s.LateUndertimeHours:N2} hr(s) x {Peso}{hourlyRate:N2}",
                    Amount = -lateUndertime
                });
            }

            decimal earningsDifference = Math.Round(s.GrossPay - s.Earnings.Sum(l => l.Amount), 2);
            if (earningsDifference != 0)
            {
                s.Earnings.Add(new PayslipLine
                {
                    Description = "Adjustments",
                    Detail = "Reviewer adjustment or rounding",
                    Amount = earningsDifference
                });
            }

            // ----- Deductions -----
            var assigned = deductionService.ComputeDeductionsForEmployee(s.EmployeeId, basicSalary);
            foreach (var d in assigned)
            {
                string detail = d.CustomAmount.HasValue
                    ? "Custom amount"
                    : (d.DeductionType == "Percentage" ? $"{d.Amount:0.##}% of basic salary" : "Fixed amount");

                s.Deductions.Add(new PayslipLine
                {
                    Description = d.DeductionName ?? "Deduction",
                    Detail = detail,
                    Amount = Math.Round(d.ComputedAmount, 2)
                });
            }

            decimal deductionsDifference = Math.Round(s.TotalDeductions - s.Deductions.Sum(l => l.Amount), 2);
            if (deductionsDifference != 0)
            {
                s.Deductions.Add(new PayslipLine
                {
                    Description = "Adjustments",
                    Detail = "Reviewer adjustment or rounding",
                    Amount = deductionsDifference
                });
            }
        }

        private Payslip MapReaderToPayslip(MySqlDataReader reader)
        {
            int positionOrdinal = reader.GetOrdinal("position");
            int departmentOrdinal = reader.GetOrdinal("department");
            int empNumberOrdinal = reader.GetOrdinal("employee_number");

            return new Payslip
            {
                PayslipId = reader.GetInt32(reader.GetOrdinal("payslip_id")),
                PayrollId = reader.GetInt32(reader.GetOrdinal("payroll_id")),
                GeneratedAt = reader.GetDateTime(reader.GetOrdinal("generated_at")),
                EmployeeId = reader.GetInt32(reader.GetOrdinal("employee_id")),
                EmployeeNumber = reader.IsDBNull(empNumberOrdinal) ? "" : reader.GetString(empNumberOrdinal),
                EmployeeName = reader.GetString(reader.GetOrdinal("first_name")) + " " +
                               reader.GetString(reader.GetOrdinal("last_name")),
                Position = reader.IsDBNull(positionOrdinal) ? null : reader.GetString(positionOrdinal),
                Department = reader.IsDBNull(departmentOrdinal) ? null : reader.GetString(departmentOrdinal),
                PayPeriodStart = reader.GetDateTime(reader.GetOrdinal("pay_period_start")),
                PayPeriodEnd = reader.GetDateTime(reader.GetOrdinal("pay_period_end")),
                GrossPay = reader.GetDecimal(reader.GetOrdinal("gross_pay")),
                TotalDeductions = reader.GetDecimal(reader.GetOrdinal("total_deductions")),
                NetPay = reader.GetDecimal(reader.GetOrdinal("net_pay"))
            };
        }
    }
}
