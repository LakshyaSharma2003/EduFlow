using System.ComponentModel.DataAnnotations;

namespace CourseCatalogService.Models
{
    public class Department
    {
        [Key]
        public int DeptID { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Code { get; set; } = string.Empty;

        public int HOD { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Active";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public ICollection<Course> Courses { get; set; } = new List<Course>();
        public ICollection<Curriculum> Curricula { get; set; } = new List<Curriculum>();
    }
}
