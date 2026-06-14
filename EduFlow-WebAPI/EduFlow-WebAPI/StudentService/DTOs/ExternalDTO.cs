namespace StudentService.DTOs
{
    /// <summary>
    /// Local response shapes used when StudentService displays cross-service
    /// information inline in its own API responses.
    ///
    /// These are NOT used for HTTP deserialization — that uses the shared
    /// EduFlow.Shared.Contracts types (CourseDto, DepartmentDto, UserDto).
    /// These are only for embedding enriched data in StudentService responses
    /// when a caller asks for denormalised output.
    /// </summary>

    /// <summary>
    /// Slim course summary embedded in enrollment responses so callers
    /// don't need a second call to CourseCatalogService for basic info.
    /// </summary>
    public class CourseSummaryDTO
    {
        public int CourseID { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int Credits { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>
    /// Slim department summary embedded in student profile responses.
    /// </summary>
    public class DepartmentSummaryDTO
    {
        public int DeptID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
    }
}
