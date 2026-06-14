using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CourseCatalogService.Models
{
    public class Curriculum
    {
        [Key]
        public int CurriculumID { get; set; }

        [ForeignKey("Department")]
        public int DepartmentID { get; set; }

        [Required]
        [StringLength(100)]
        public string ProgramName { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Version { get; set; } = string.Empty;

        [Column(TypeName = "text")]
        public string? CoursesJSON { get; set; }

        public DateTime EffectiveFrom { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Active";

        // Navigation property
        public Department? Department { get; set; }
    }
}
