namespace CourseCatalogService.DTOs
{
    public class DepartmentDTO
    {
        public int DeptID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public int HOD { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class CreateDepartmentDTO
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public int HOD { get; set; }
        public string Status { get; set; } = "Active";
    }

    public class UpdateDepartmentDTO
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public int HOD { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
