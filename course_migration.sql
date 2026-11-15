-- Course Management module: run this ONCE on an EXISTING database
-- (your local payroll_db, or the Railway "railway" database).
-- Run the statements one at a time, in order.

-- 1. Courses table
CREATE TABLE courses (
    course_id    INT AUTO_INCREMENT PRIMARY KEY,
    course_name  VARCHAR(100) NOT NULL UNIQUE
);

-- 2. New Course field on the employee record
ALTER TABLE employees ADD COLUMN course_id INT NULL;

-- 3. Link employees.course_id to courses
ALTER TABLE employees ADD CONSTRAINT fk_employees_course
    FOREIGN KEY (course_id) REFERENCES courses(course_id);

-- 4. Starter courses for the dropdown
INSERT INTO courses (course_name) VALUES ('BSIT'), ('BSBA'), ('BSED'), ('BSN'), ('BEED');
