using MySqlConnector;
using PayrollManagementSystemMVC.Models;
using PayrollManagementSystemMVC.Models.Database;

namespace PayrollManagementSystemMVC.Services
{
    public class CourseService
    {
        // READ: all courses, with a count of employees using each one
        public List<Course> GetAllCourses()
        {
            var list = new List<Course>();
            using var conn = DbConnection.GetConnection();
            conn.Open();

            string query = @"SELECT c.course_id, c.course_name, COUNT(e.employee_id) AS employee_count
                FROM courses c
                LEFT JOIN employees e ON e.course_id = c.course_id
                GROUP BY c.course_id, c.course_name
                ORDER BY c.course_name";
            using var cmd = new MySqlCommand(query, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Course
                {
                    CourseId = reader.GetInt32(reader.GetOrdinal("course_id")),
                    CourseName = reader.GetString(reader.GetOrdinal("course_name")),
                    EmployeeCount = Convert.ToInt32(reader.GetInt64(reader.GetOrdinal("employee_count")))
                });
            }
            return list;
        }

        // READ: one course
        public Course? GetCourseById(int id)
        {
            using var conn = DbConnection.GetConnection();
            conn.Open();

            string query = @"SELECT c.course_id, c.course_name,
                    (SELECT COUNT(*) FROM employees e WHERE e.course_id = c.course_id) AS employee_count
                FROM courses c WHERE c.course_id = @id";
            using var cmd = new MySqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@id", id);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new Course
                {
                    CourseId = reader.GetInt32(reader.GetOrdinal("course_id")),
                    CourseName = reader.GetString(reader.GetOrdinal("course_name")),
                    EmployeeCount = Convert.ToInt32(reader.GetInt64(reader.GetOrdinal("employee_count")))
                };
            }
            return null;
        }

        private bool CourseNameExists(string name, int excludeId)
        {
            using var conn = DbConnection.GetConnection();
            conn.Open();

            string query = "SELECT COUNT(*) FROM courses WHERE course_name = @name AND course_id != @excludeId";
            using var cmd = new MySqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@name", name);
            cmd.Parameters.AddWithValue("@excludeId", excludeId);
            long count = (long)cmd.ExecuteScalar()!;
            return count > 0;
        }

        // Returns an error message, or null when the course is valid
        public string? ValidateCourse(Course course)
        {
            if (string.IsNullOrWhiteSpace(course.CourseName)) return "Course name is required.";
            if (course.CourseName.Trim().Length > 100) return "Course name must be 100 characters or fewer.";
            if (CourseNameExists(course.CourseName.Trim(), course.CourseId))
                return $"Course '{course.CourseName.Trim()}' already exists.";
            return null;
        }

        // CREATE
        public void AddCourse(Course course)
        {
            using var conn = DbConnection.GetConnection();
            conn.Open();

            string query = "INSERT INTO courses (course_name) VALUES (@name)";
            using var cmd = new MySqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@name", course.CourseName.Trim());
            cmd.ExecuteNonQuery();
        }

        // UPDATE
        public void UpdateCourse(Course course)
        {
            using var conn = DbConnection.GetConnection();
            conn.Open();

            string query = "UPDATE courses SET course_name = @name WHERE course_id = @id";
            using var cmd = new MySqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@name", course.CourseName.Trim());
            cmd.Parameters.AddWithValue("@id", course.CourseId);
            cmd.ExecuteNonQuery();
        }

        // DELETE
        public void DeleteCourse(int id)
        {
            using var conn = DbConnection.GetConnection();
            conn.Open();

            string query = "DELETE FROM courses WHERE course_id = @id";
            using var cmd = new MySqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }
    }
}
