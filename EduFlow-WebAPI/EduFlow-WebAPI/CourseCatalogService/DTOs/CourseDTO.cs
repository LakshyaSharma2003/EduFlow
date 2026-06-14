namespace CourseCatalogService.DTOs
{
    public class CourseDTO
    {
        public int CourseID { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int Credits { get; set; }
        public int DepartmentID { get; set; }
        public string? DepartmentName { get; set; }
        public string? PrerequisitesJSON { get; set; }
        public string? SyllabusURI { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class CreateCourseDTO
    {
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int Credits { get; set; }
        public int DepartmentID { get; set; }
        public string? PrerequisitesJSON { get; set; }
        public string? SyllabusURI { get; set; }
        public string Status { get; set; } = "Active";
    }

    public class UpdateCourseDTO
    {
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int Credits { get; set; }
        public int DepartmentID { get; set; }
        public string? PrerequisitesJSON { get; set; }
        public string? SyllabusURI { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
