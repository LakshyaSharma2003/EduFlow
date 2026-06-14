namespace TimetableSchedulingService.DTOs
{
    public class RoomDTO
    {
        public int RoomID { get; set; }
        public string Building { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public string? ResourcesJSON { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class CreateRoomDTO
    {
        public string Building { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public string? ResourcesJSON { get; set; }
        public string Status { get; set; } = "Active";
    }

    public class UpdateRoomDTO
    {
        public string Building { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public string? ResourcesJSON { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
