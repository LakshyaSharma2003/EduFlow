using AttendanceTracking.Data;
using AttendanceTracking.Models;
using AttendanceTracking.Repositories.Interfaces;

namespace AttendanceTracking.Repositories.Implementations
{
    public class AttendanceRepository : IAttendanceRepository
    {
        private readonly AttendanceDbContext _context;

        public AttendanceRepository(AttendanceDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Attendance attendance)
        {
            _context.Attendances.Add(attendance);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Attendance attendance)
        {
            _context.Attendances.Update(attendance);
            await _context.SaveChangesAsync();
        }

        public Attendance? GetById(int id)
            => _context.Attendances.Find(id);

        public Attendance? GetByStudentCourseDate(int studentId, int courseId, DateTime date)
            => _context.Attendances.FirstOrDefault(a =>
                a.StudentID == studentId &&
                a.CourseID == courseId &&
                a.Date.Date == date.Date);

        public bool Exists(int studentId, int courseId, DateTime date)
            => _context.Attendances.Any(a =>
                a.StudentID == studentId &&
                a.CourseID == courseId &&
                a.Date.Date == date.Date);

        /// <summary>
        /// Returns the attendance percentage for a student in a course.
        ///
        /// Formula: present / (total - excused) × 100
        ///
        /// Excused absences are excluded from the denominator — an authorised
        /// absence (medical, institutional) should not penalise the student.
        /// This matches the formula used by:
        ///   - InternalAttendanceController.GetAtRiskStudents() (notification trigger)
        ///   - The student-facing attendance page (frontend courseSummary computed)
        ///
        /// If all classes are excused, returns 100 (no penalisable classes yet).
        /// If no records exist at all, returns 0.
        /// </summary>
        public double CalculateAttendancePercentage(int studentId, int courseId)
        {
            var total = _context.Attendances
                .Count(a => a.StudentID == studentId && a.CourseID == courseId);

            if (total == 0) return 0;

            var present = _context.Attendances
                .Count(a => a.StudentID == studentId &&
                            a.CourseID == courseId &&
                            a.Status == "Present");

            var excused = _context.Attendances
                .Count(a => a.StudentID == studentId &&
                            a.CourseID == courseId &&
                            a.Status == "Excused");

            var considered = total - excused;

            // All classes are excused — no penalisable classes yet.
            if (considered == 0) return 100;

            return (double)present / considered * 100;
        }

        public IEnumerable<Attendance> GetByStudentId(int studentId)
            => _context.Attendances.Where(a => a.StudentID == studentId).ToList();

        public IEnumerable<Attendance> GetByCourseId(int courseId)
            => _context.Attendances.Where(a => a.CourseID == courseId).ToList();

        public IEnumerable<Attendance> GetByDateRange(DateTime from, DateTime to)
            => _context.Attendances.Where(a =>
                a.Date.Date >= from.Date &&
                a.Date.Date <= to.Date).ToList();

        public IEnumerable<Attendance> GetAll()
            => _context.Attendances.ToList();
    }
}
