using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CourseCatalogService.Models
{
    public class Course
    {
        [Key]
        public int CourseID { get; set; }

        [Required]
        [StringLength(20)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Title { get; set; } = string.Empty;

        public int Credits { get; set; }

        [ForeignKey("Department")]
        public int DepartmentID { get; set; }

        [Column(TypeName = "text")]
        public string? PrerequisitesJSON { get; set; }

        [StringLength(255)]
        public string? SyllabusURI { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Active";

        // Navigation property
        public Department? Department { get; set; }
    }
}
