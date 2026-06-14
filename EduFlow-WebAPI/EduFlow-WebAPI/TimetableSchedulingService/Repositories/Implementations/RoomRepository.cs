using Microsoft.EntityFrameworkCore;
using TimetableSchedulingService.Data;
using TimetableSchedulingService.Models;

namespace TimetableSchedulingService.Repositories
{
    public class RoomRepository : IRoomRepository
    {
        private readonly AppDbContext _context;

        public RoomRepository(AppDbContext context) => _context = context;

        public async Task<IEnumerable<Room>> GetAllAsync() =>
            await _context.Rooms.ToListAsync();

        public async Task<Room?> GetByIdAsync(int id) =>
            await _context.Rooms.FindAsync(id);

        public async Task<IEnumerable<Room>> GetByBuildingAsync(string building) =>
            await _context.Rooms
                .Where(r => r.Building == building)
                .ToListAsync();

        public async Task<Room> CreateAsync(Room room)
        {
            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();
            return room;
        }

        public async Task<Room?> UpdateAsync(int id, Room room)
        {
            var existing = await _context.Rooms.FindAsync(id);
            if (existing == null) return null;

            existing.Building = room.Building;
            existing.Name = room.Name;
            existing.Capacity = room.Capacity;
            existing.ResourcesJSON = room.ResourcesJSON;
            existing.Status = room.Status;

            await _context.SaveChangesAsync();
            return existing;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room == null) return false;
            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
