namespace TimetableSchedulingService.Clients
{
    public interface IIdentityClient
    {
        Task<bool> UserExistsWithRoleAsync(int userID, string expectedRole);

        /// <summary>
        /// Fetches user info (name, role) for display enrichment on read paths.
        /// Returns null if the user doesn't exist or IdentityService is unreachable.
        /// </summary>
        Task<UserInfoDto?> GetUserInfoAsync(int userID);
    }

    public interface ICourseClient
    {
        Task<bool> CourseExistsAndActiveAsync(int courseID);

        /// <summary>
        /// Fetches course info (code, title) for display enrichment on read paths.
        /// Returns null if the course doesn't exist or CourseCatalogService is unreachable.
        /// </summary>
        Task<CourseInfoDto?> GetCourseInfoAsync(int courseID);
    }

    /// <summary>Lightweight projection used for enriching TimetableDTOs on read.</summary>
    public class UserInfoDto
    {
        public int UserID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }

    /// <summary>Lightweight projection used for enriching TimetableDTOs on read.</summary>
    public class CourseInfoDto
    {
        public int CourseID { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
    }
}
