using IdentityService.Models;

namespace IdentityService.Repositories.Interfaces
{
    public interface IOtpRepository
    {
        Task<OtpRecord?> GetByUserIdAsync(int userId);
        Task UpsertAsync(OtpRecord record);   // insert or replace existing row
        Task SaveChangesAsync();
    }
}
