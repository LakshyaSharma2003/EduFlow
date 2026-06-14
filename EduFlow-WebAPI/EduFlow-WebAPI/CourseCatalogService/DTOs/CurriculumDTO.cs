namespace CourseCatalogService.DTOs
{
    public class CurriculumDTO
    {
        public int CurriculumID { get; set; }
        public int DepartmentID { get; set; }
        public string? DepartmentName { get; set; }
        public string ProgramName { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string? CoursesJSON { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class CreateCurriculumDTO
    {
        public int DepartmentID { get; set; }
        public string ProgramName { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string? CoursesJSON { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public string Status { get; set; } = "Active";
    }

    public class UpdateCurriculumDTO
    {
        public int DepartmentID { get; set; }
        public string ProgramName { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string? CoursesJSON { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
