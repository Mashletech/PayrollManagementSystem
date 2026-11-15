using Microsoft.AspNetCore.Mvc;
using PayrollManagementSystemMVC.Models;
using PayrollManagementSystemMVC.Services;

namespace PayrollManagementSystemMVC.Controllers
{
    public class CourseController : Controller
    {
        private readonly CourseService _courseService = new CourseService();

        public IActionResult Index()
        {
            return View(_courseService.GetAllCourses());
        }

        public IActionResult Create()
        {
            return View(new Course());
        }

        [HttpPost]
        public IActionResult Create(Course course)
        {
            var error = _courseService.ValidateCourse(course);
            if (error != null)
            {
                ViewBag.Error = error;
                return View(course);
            }

            _courseService.AddCourse(course);
            return RedirectToAction("Index");
        }

        public IActionResult Edit(int id)
        {
            var course = _courseService.GetCourseById(id);
            if (course == null) return NotFound();
            return View(course);
        }

        [HttpPost]
        public IActionResult Edit(Course course)
        {
            var error = _courseService.ValidateCourse(course);
            if (error != null)
            {
                ViewBag.Error = error;
                return View(course);
            }

            _courseService.UpdateCourse(course);
            return RedirectToAction("Index");
        }

        public IActionResult Delete(int id)
        {
            var course = _courseService.GetCourseById(id);
            if (course == null) return NotFound();
            return View(course);
        }

        [HttpPost, ActionName("Delete")]
        public IActionResult DeleteConfirmed(int id)
        {
            var course = _courseService.GetCourseById(id);
            if (course == null) return NotFound();

            // A course that employees are still using can't be deleted
            if (course.EmployeeCount > 0)
            {
                ViewBag.Error = $"Cannot delete '{course.CourseName}' because {course.EmployeeCount} employee(s) are still using it. Change their course first.";
                return View(course);
            }

            _courseService.DeleteCourse(id);
            return RedirectToAction("Index");
        }
    }
}
