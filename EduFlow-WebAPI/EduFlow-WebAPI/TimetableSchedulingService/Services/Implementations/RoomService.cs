using EduFlow.Shared.Errors;
using TimetableSchedulingService.DTOs;
using TimetableSchedulingService.Models;
using TimetableSchedulingService.Repositories;

namespace TimetableSchedulingService.Services
{
    public class RoomService : IRoomService
    {
        private readonly IRoomRepository _repository;

        public RoomService(IRoomRepository repository) => _repository = repository;

        public async Task<IEnumerable<RoomDTO>> GetAllAsync()
        {
            var list = await _repository.GetAllAsync();
            return list.Select(MapToDTO);
        }

        public async Task<RoomDTO?> GetByIdAsync(int id)
        {
            var room = await _repository.GetByIdAsync(id);
            return room == null ? null : MapToDTO(room);
        }

        public async Task<IEnumerable<RoomDTO>> GetByBuildingAsync(string building)
        {
            var list = await _repository.GetByBuildingAsync(building);
            return list.Select(MapToDTO);
        }

        public async Task<RoomDTO> CreateAsync(CreateRoomDTO dto)
        {
            ValidateRoomInput(dto.Building, dto.Name, dto.Capacity);

            var room = new Room
            {
                Building = dto.Building,
                Name = dto.Name,
                Capacity = dto.Capacity,
                ResourcesJSON = dto.ResourcesJSON,
                Status = string.IsNullOrWhiteSpace(dto.Status) ? "Active" : dto.Status
            };
            return MapToDTO(await _repository.CreateAsync(room));
        }

        public async Task<RoomDTO?> UpdateAsync(int id, UpdateRoomDTO dto)
        {
            ValidateRoomInput(dto.Building, dto.Name, dto.Capacity);

            var room = new Room
            {
                Building = dto.Building,
                Name = dto.Name,
                Capacity = dto.Capacity,
                ResourcesJSON = dto.ResourcesJSON,
                Status = dto.Status
            };
            var updated = await _repository.UpdateAsync(id, room);
            return updated == null ? null : MapToDTO(updated);
        }

        public Task<bool> DeleteAsync(int id) => _repository.DeleteAsync(id);

        private static void ValidateRoomInput(string building, string name, int capacity)
        {
            var fieldErrors = new Dictionary<string, string[]>();

            if (string.IsNullOrWhiteSpace(building))
                fieldErrors["building"] = new[] { "Building is required." };

            if (string.IsNullOrWhiteSpace(name))
                fieldErrors["name"] = new[] { "Name is required." };

            if (capacity <= 0)
                fieldErrors["capacity"] = new[] { "Capacity must be greater than zero." };

            if (fieldErrors.Count > 0)
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "One or more room fields are invalid.",
                    fieldErrors);
        }

        private static RoomDTO MapToDTO(Room r) => new()
        {
            RoomID = r.RoomID,
            Building = r.Building,
            Name = r.Name,
            Capacity = r.Capacity,
            ResourcesJSON = r.ResourcesJSON,
            Status = r.Status
        };
    }
}
