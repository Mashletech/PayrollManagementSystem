namespace PayrollManagementSystemMVC.Models
{
    public class Course
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;

        // Filled in by CourseService for the Course list screen (how many employees use this course).
        public int EmployeeCount { get; set; }
    }
}
