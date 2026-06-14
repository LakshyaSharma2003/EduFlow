namespace EduFlow.Shared.Contracts;

/// <summary>
/// Public shape of a Department as returned by CourseCatalogService (M3) endpoints.
/// Used by StudentService (M2) to validate that a DepartmentID exists and is Active
/// before creating a Student profile.
///
/// Note: Department.DeptID is the PK in CourseCatalogService.
/// StudentService stores this as Student.DepartmentID (cross-service reference,
/// no DB-level FK — validated via HTTP at write time only).
/// </summary>
public class DepartmentDto
{
    public int DeptID { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int HOD { get; set; }

    /// <summary>Active | Inactive</summary>
    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
