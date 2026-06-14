namespace CourseCatalogService.Clients
{
    /// <summary>
    /// HTTP client for calling Member 1's User/Identity Service.
    /// Used to verify that users referenced in this service (e.g. HOD on Department)
    /// actually exist in the external User database.
    /// </summary>
    public interface IUserServiceClient
    {
        Task<bool> UserExistsAsync(int userId);
        Task<UserInfo?> GetUserAsync(int userId);
    }

    /// <summary>
    /// Minimal user representation returned by the User Service.
    /// Keep this small — only fields we actually need.
    /// </summary>
    public class UserInfo
    {
        public int UserID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}
