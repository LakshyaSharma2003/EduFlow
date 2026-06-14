namespace TimetableSchedulingService.DTOs
{
    public class TimetableDTO
    {
        public int TimetableID { get; set; }
        public int CourseID { get; set; }
        public string? CourseCode { get; set; }
        public string? CourseTitle { get; set; }
        public int FacultyID { get; set; }
        public string? FacultyName { get; set; }
        public int RoomID { get; set; }
        public string? RoomName { get; set; }
        public string? RoomBuilding { get; set; }
        public int? RoomCapacity { get; set; }
        public string DayOfWeek { get; set; } = string.Empty;
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Semester { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class CreateTimetableDTO
    {
        public int CourseID { get; set; }
        public int FacultyID { get; set; }
        public int RoomID { get; set; }
        public string DayOfWeek { get; set; } = string.Empty;
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Semester { get; set; } = string.Empty;
        public string Status { get; set; } = "Scheduled";
    }

    public class UpdateTimetableDTO
    {
        public int CourseID { get; set; }
        public int FacultyID { get; set; }
        public int RoomID { get; set; }
        public string DayOfWeek { get; set; } = string.Empty;
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Semester { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>
    /// Returned by conflict detection endpoints to show why a slot can't be scheduled.
    /// </summary>
    public class TimetableConflictDTO
    {
        public string ConflictType { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public int? ConflictingTimetableID { get; set; }
    }

    /// <summary>
    /// Input for the auto-generation endpoint. Registrar provides the courses and
    /// available time slots; the service tries to assign rooms/times without clashes.
    /// </summary>
    public class GenerateTimetableRequestDTO
    {
        public string Semester { get; set; } = string.Empty;
        public List<CourseLoadDTO> CourseLoads { get; set; } = new();
        public List<int> AvailableRoomIDs { get; set; } = new();
        public List<string> DaysOfWeek { get; set; } = new() { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" };
        public TimeSpan DayStartTime { get; set; } = new TimeSpan(9, 0, 0);
        public TimeSpan DayEndTime { get; set; } = new TimeSpan(17, 0, 0);
        public int SlotDurationMinutes { get; set; } = 60;
    }

    public class CourseLoadDTO
    {
        public int CourseID { get; set; }
        public int FacultyID { get; set; }
        public int SessionsPerWeek { get; set; } = 1;
        public int ExpectedStudents { get; set; }
    }

    public class GenerateTimetableResponseDTO
    {
        public List<TimetableDTO> Scheduled { get; set; } = new();
        public List<UnscheduledCourseDTO> Unscheduled { get; set; } = new();
    }

    public class UnscheduledCourseDTO
    {
        public int CourseID { get; set; }
        public int FacultyID { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
