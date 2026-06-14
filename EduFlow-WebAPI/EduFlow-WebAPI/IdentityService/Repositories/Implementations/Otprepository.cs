using IdentityService.Data;
using IdentityService.Models;
using IdentityService.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Repositories.Implementations
{
    public class OtpRepository : IOtpRepository
    {
        private readonly AppDbContext _context;

        public OtpRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<OtpRecord?> GetByUserIdAsync(int userId)
        {
            return await _context.OtpRecords
                .FirstOrDefaultAsync(o => o.UserID == userId);
        }

        /// <summary>
        /// Upsert: if a row already exists for this user, overwrite it;
        /// otherwise insert a new one. This keeps the table to exactly one
        /// active OTP per user.
        /// </summary>
        public async Task UpsertAsync(OtpRecord record)
        {
            var existing = await _context.OtpRecords
                .FirstOrDefaultAsync(o => o.UserID == record.UserID);

            if (existing == null)
            {
                _context.OtpRecords.Add(record);
            }
            else
            {
                // Overwrite every mutable field — EF tracks the entity
                existing.Code = record.Code;
                existing.IssuedAt = record.IssuedAt;
                existing.ExpiresAt = record.ExpiresAt;
                existing.ResendAllowedAt = record.ResendAllowedAt;
                existing.FailedAttempts = record.FailedAttempts;
                existing.LockedUntil = record.LockedUntil;
                existing.Used = record.Used;
            }

            await _context.SaveChangesAsync();
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
