namespace StudentService.Clients
{
    /// <summary>
    /// Abstraction over the HTTP call to IdentityService (M1).
    /// Used when creating a Student profile to verify that the UserID exists
    /// in M1 and carries Role = "Student".
    /// </summary>
    public interface IIdentityClient
    {
        /// <summary>
        /// Returns true if a User with the given UserID exists in M1 and carries the expected role.
        /// Returns false if the user doesn't exist, has the wrong role, or M1 is unreachable.
        /// </summary>
        Task<bool> UserExistsWithRoleAsync(int userID, string expectedRole);
    }

    /// <summary>
    /// Abstraction over the HTTP call to CourseCatalogService (M3).
    /// Used before creating an enrollment to verify the CourseID is active
    /// and to fetch its prerequisite list.
    /// </summary>
    public interface ICourseClient
    {
        /// <summary>
        /// Returns true if a Course with the given CourseID exists in M3 and has Status = "Active".
        /// </summary>
        Task<bool> CourseExistsAndActiveAsync(int courseID);

        /// <summary>
        /// Returns the list of prerequisite CourseIDs for the given course, or an empty list
        /// if the course has no prerequisites. Returns null only when M3 is unreachable or
        /// returns an unexpected response — callers must decide whether to hard-fail or skip
        /// the prerequisite check.
        /// </summary>
        Task<List<int>?> GetPrerequisitesAsync(int courseID);
    }

    /// <summary>
    /// Abstraction over the HTTP call to CourseCatalogService (M3) for Department validation.
    /// Used when creating a Student profile to verify the DepartmentID exists and is Active.
    /// </summary>
    public interface IDepartmentClient
    {
        /// <summary>
        /// Returns true if a Department with the given DeptID exists in M3 and has Status = "Active".
        /// Returns false if not found, inactive, or M3 is unreachable.
        /// </summary>
        Task<bool> DepartmentExistsAndActiveAsync(int departmentID);

        /// <summary>
        /// Returns the department name for display in DTOs, or null if not found.
        /// </summary>
        Task<string?> GetDepartmentNameAsync(int departmentID);
    }
}
