using TimetableSchedulingService.DTOs;

namespace TimetableSchedulingService.Services
{
    public interface IRoomService
    {
        Task<IEnumerable<RoomDTO>> GetAllAsync();
        Task<RoomDTO?> GetByIdAsync(int id);
        Task<IEnumerable<RoomDTO>> GetByBuildingAsync(string building);
        Task<RoomDTO> CreateAsync(CreateRoomDTO dto);
        Task<RoomDTO?> UpdateAsync(int id, UpdateRoomDTO dto);
        Task<bool> DeleteAsync(int id);
    }
}
