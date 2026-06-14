using EduFlow.Shared.Errors;
using Microsoft.AspNetCore.Http.HttpResults;
using TimetableSchedulingService.Clients;
using TimetableSchedulingService.DTOs;
using TimetableSchedulingService.Models;
using TimetableSchedulingService.Repositories;

namespace TimetableSchedulingService.Services
{
    public class TimetableService : ITimetableService
    {
        private readonly ITimetableRepository _timetableRepo;
        private readonly IRoomRepository _roomRepo;
        private readonly IIdentityClient _identityClient;
        private readonly ICourseClient _courseClient;
        private readonly ILogger<TimetableService> _logger;

        public TimetableService(
            ITimetableRepository timetableRepo,
            IRoomRepository roomRepo,
            IIdentityClient identityClient,
            ICourseClient courseClient,
            ILogger<TimetableService> logger)
        {
            _timetableRepo = timetableRepo;
            _roomRepo = roomRepo;
            _identityClient = identityClient;
            _courseClient = courseClient;
            _logger = logger;
        }

        // ── Read operations ───────────────────────────────────────────

        public async Task<IEnumerable<TimetableDTO>> GetAllAsync() =>
            await ToEnrichedDTOsAsync(await _timetableRepo.GetAllAsync());

        public async Task<TimetableDTO?> GetByIdAsync(int id) =>
            await ToEnrichedDTOAsync(await _timetableRepo.GetByIdAsync(id));

        public async Task<IEnumerable<TimetableDTO>> GetBySemesterAsync(string semester) =>
            await ToEnrichedDTOsAsync(await _timetableRepo.GetBySemesterAsync(semester));

        public async Task<IEnumerable<TimetableDTO>> GetByCourseAsync(int courseId, string? semester = null) =>
            await ToEnrichedDTOsAsync(await _timetableRepo.GetByCourseAsync(courseId, semester));

        public async Task<IEnumerable<TimetableDTO>> GetByFacultyAsync(int facultyId, string? semester = null) =>
            await ToEnrichedDTOsAsync(await _timetableRepo.GetByFacultyAsync(facultyId, semester));

        public async Task<IEnumerable<TimetableDTO>> GetByRoomAsync(int roomId, string? semester = null) =>
            await ToEnrichedDTOsAsync(await _timetableRepo.GetByRoomAsync(roomId, semester));

        // ── Write operations ──────────────────────────────────────────

        public async Task<TimetableDTO> CreateAsync(CreateTimetableDTO dto)
        {
            ValidateTimeWindow(dto.StartTime, dto.EndTime);
            ValidateDayOfWeek(dto.DayOfWeek);

            // 1. Room must exist and be Active.
            var room = await _roomRepo.GetByIdAsync(dto.RoomID)
                ?? throw new NotFoundException("ROOM_NOT_FOUND", "Room", dto.RoomID);

            if (!string.Equals(room.Status, "Active", StringComparison.OrdinalIgnoreCase))
                throw new ConflictException(
                    "ROOM_NOT_ACTIVE",
                    $"Room '{room.Name}' (ID {room.RoomID}) has status '{room.Status}' — only Active rooms can be scheduled.");

            // 2. Cross-service validation (Identity + CourseCatalog) — enforced, not just logged.
            await ValidateExternalReferencesAsync(dto.FacultyID, dto.CourseID);

            // 3. Conflict detection (faculty / room / course clashes).
            var conflicts = await CheckConflictsAsync(dto);
            if (conflicts.Any())
                throw new ConflictException(
                    "TIMETABLE_CONFLICT",
                    "Cannot create timetable entry: " +
                        string.Join("; ", conflicts.Select(c => c.Message)));

            // 4. Persist.
            var entity = new Timetable
            {
                CourseID = dto.CourseID,
                FacultyID = dto.FacultyID,
                RoomID = dto.RoomID,
                DayOfWeek = NormalizeDay(dto.DayOfWeek),
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                Semester = dto.Semester,
                Status = string.IsNullOrWhiteSpace(dto.Status) ? "Scheduled" : dto.Status
            };

            var created = await _timetableRepo.CreateAsync(entity);
            // Re-fetch with Room navigation populated for the DTO.
            return (await ToEnrichedDTOAsync(await _timetableRepo.GetByIdAsync(created.TimetableID)))!;
        }

        public async Task<TimetableDTO?> UpdateAsync(int id, UpdateTimetableDTO dto)
        {
            ValidateTimeWindow(dto.StartTime, dto.EndTime);
            ValidateDayOfWeek(dto.DayOfWeek);

            var existing = await _timetableRepo.GetByIdAsync(id);
            if (existing == null) return null;

            var room = await _roomRepo.GetByIdAsync(dto.RoomID)
                ?? throw new NotFoundException("ROOM_NOT_FOUND", "Room", dto.RoomID);

            if (!string.Equals(room.Status, "Active", StringComparison.OrdinalIgnoreCase))
                throw new ConflictException(
                    "ROOM_NOT_ACTIVE",
                    $"Room '{room.Name}' (ID {room.RoomID}) has status '{room.Status}' — only Active rooms can be scheduled.");

            await ValidateExternalReferencesAsync(dto.FacultyID, dto.CourseID);

            // Reuse the conflict checker but exclude the row being updated.
            var checkDto = new CreateTimetableDTO
            {
                CourseID = dto.CourseID,
                FacultyID = dto.FacultyID,
                RoomID = dto.RoomID,
                DayOfWeek = dto.DayOfWeek,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                Semester = dto.Semester,
                Status = dto.Status
            };
            var conflicts = await CheckConflictsAsync(checkDto, excludeTimetableId: id);
            if (conflicts.Any())
                throw new ConflictException(
                    "TIMETABLE_CONFLICT",
                    "Cannot update timetable entry: " +
                        string.Join("; ", conflicts.Select(c => c.Message)));

            var entity = new Timetable
            {
                CourseID = dto.CourseID,
                FacultyID = dto.FacultyID,
                RoomID = dto.RoomID,
                DayOfWeek = NormalizeDay(dto.DayOfWeek),
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                Semester = dto.Semester,
                Status = dto.Status
            };

            var updated = await _timetableRepo.UpdateAsync(id, entity);
            if (updated == null) return null;

            return (await ToEnrichedDTOAsync(await _timetableRepo.GetByIdAsync(updated.TimetableID)))!;
        }

        public Task<bool> DeleteAsync(int id) => _timetableRepo.DeleteAsync(id);

        // ── Conflict detection ────────────────────────────────────────

        public async Task<IEnumerable<TimetableConflictDTO>> CheckConflictsAsync(
            CreateTimetableDTO dto, int? excludeTimetableId = null)
        {
            var conflicts = new List<TimetableConflictDTO>();
            var day = NormalizeDay(dto.DayOfWeek);

            var overlapping = await _timetableRepo.GetOverlappingSlotsAsync(
                day, dto.Semester, dto.StartTime, dto.EndTime, excludeTimetableId);

            foreach (var slot in overlapping)
            {
                if (slot.RoomID == dto.RoomID)
                {
                    conflicts.Add(new TimetableConflictDTO
                    {
                        ConflictType = "RoomClash",
                        Message = $"Room {slot.RoomID} is already booked on {slot.DayOfWeek} " +
                                  $"{slot.StartTime:hh\\:mm}-{slot.EndTime:hh\\:mm} ({slot.Semester}).",
                        ConflictingTimetableID = slot.TimetableID
                    });
                }

                if (slot.FacultyID == dto.FacultyID)
                {
                    conflicts.Add(new TimetableConflictDTO
                    {
                        ConflictType = "FacultyClash",
                        Message = $"Faculty {slot.FacultyID} is already teaching on {slot.DayOfWeek} " +
                                  $"{slot.StartTime:hh\\:mm}-{slot.EndTime:hh\\:mm} ({slot.Semester}).",
                        ConflictingTimetableID = slot.TimetableID
                    });
                }

                if (slot.CourseID == dto.CourseID)
                {
                    conflicts.Add(new TimetableConflictDTO
                    {
                        ConflictType = "CourseClash",
                        Message = $"Course {slot.CourseID} already has a session on {slot.DayOfWeek} " +
                                  $"{slot.StartTime:hh\\:mm}-{slot.EndTime:hh\\:mm} ({slot.Semester}).",
                        ConflictingTimetableID = slot.TimetableID
                    });
                }
            }

            return conflicts;
        }

        // ── Semester publishing ───────────────────────────────────────

        public async Task<int> PublishSemesterAsync(string semester)
        {
            if (string.IsNullOrWhiteSpace(semester))
                throw new ValidationException("VALIDATION_FAILED", "Semester is required.");

            var rows = (await _timetableRepo.GetBySemesterAsync(semester)).ToList();
            var count = 0;
            foreach (var row in rows)
            {
                if (string.Equals(row.Status, "Cancelled", StringComparison.OrdinalIgnoreCase)) continue;
                row.Status = "Published";
                await _timetableRepo.UpdateAsync(row.TimetableID, row);
                count++;
            }
            _logger.LogInformation("Published {Count} timetable rows for semester {Semester}", count, semester);
            return count;
        }

        // ── Auto-generation ───────────────────────────────────────────

        public async Task<GenerateTimetableResponseDTO> GenerateAsync(GenerateTimetableRequestDTO request)
        {
            var response = new GenerateTimetableResponseDTO();

            if (string.IsNullOrWhiteSpace(request.Semester))
                throw new ValidationException("VALIDATION_FAILED", "Semester is required.");

            if (!request.AvailableRoomIDs.Any())
                throw new ValidationException("VALIDATION_FAILED", "At least one available room is required.");

            if (!request.DaysOfWeek.Any())
                throw new ValidationException("VALIDATION_FAILED", "At least one day of week is required.");

            if (request.SlotDurationMinutes <= 0)
                throw new ValidationException("VALIDATION_FAILED", "Slot duration must be positive.");

            // Pre-load the rooms once.
            var rooms = new List<Room>();
            foreach (var id in request.AvailableRoomIDs)
            {
                var r = await _roomRepo.GetByIdAsync(id);
                if (r != null && string.Equals(r.Status, "Active", StringComparison.OrdinalIgnoreCase)) rooms.Add(r);
            }

            if (!rooms.Any())
                throw new ConflictException(
                    "NO_ACTIVE_ROOMS",
                    "No active rooms among the supplied AvailableRoomIDs.");

            // Build the candidate slot list: (day, start, end).
            var slotDuration = TimeSpan.FromMinutes(request.SlotDurationMinutes);
            var candidateSlots = new List<(string Day, TimeSpan Start, TimeSpan End)>();
            foreach (var day in request.DaysOfWeek.Select(NormalizeDay))
            {
                for (var t = request.DayStartTime; t + slotDuration <= request.DayEndTime; t += slotDuration)
                {
                    candidateSlots.Add((day, t, t + slotDuration));
                }
            }

            foreach (var load in request.CourseLoads)
            {
                var sessionsToBook = Math.Max(1, load.SessionsPerWeek);
                var booked = 0;

                foreach (var slot in candidateSlots)
                {
                    if (booked >= sessionsToBook) break;

                    foreach (var room in rooms)
                    {
                        if (load.ExpectedStudents > 0 && room.Capacity < load.ExpectedStudents)
                            continue;

                        var dto = new CreateTimetableDTO
                        {
                            CourseID = load.CourseID,
                            FacultyID = load.FacultyID,
                            RoomID = room.RoomID,
                            DayOfWeek = slot.Day,
                            StartTime = slot.Start,
                            EndTime = slot.End,
                            Semester = request.Semester,
                            Status = "Scheduled"
                        };

                        var conflicts = await CheckConflictsAsync(dto);
                        if (conflicts.Any()) continue;

                        try
                        {
                            var created = await CreateAsync(dto);
                            response.Scheduled.Add(created);
                            booked++;
                            break;
                        }
                        catch (EduFlowException ex)
                        {
                            // Faculty/course validation failed, or a race produced a conflict —
                            // skip this slot+room combo and try the next.
                            _logger.LogWarning(
                                "Auto-generation skipped a slot for course {CourseId}: {Reason}",
                                load.CourseID, ex.Message);
                        }
                    }
                }

                if (booked < sessionsToBook)
                {
                    response.Unscheduled.Add(new UnscheduledCourseDTO
                    {
                        CourseID = load.CourseID,
                        FacultyID = load.FacultyID,
                        Reason = $"Only {booked}/{sessionsToBook} sessions could be placed " +
                                 "without faculty/room/course conflicts."
                    });
                }
            }

            return response;
        }

        // ── Cross-service validation helper ───────────────────────────

        /// <summary>
        /// Verifies (against IdentityService and CourseCatalogService) that the
        /// FacultyID and CourseID are real, active references. Throws a typed
        /// EduFlow exception if either fails.
        /// </summary>
        private async Task ValidateExternalReferencesAsync(int facultyId, int courseId)
        {
            // Faculty must exist in IdentityService AND have role 'Faculty' AND be Active.
            var facultyOk = await _identityClient.UserExistsWithRoleAsync(facultyId, "Faculty");
            if (!facultyOk)
                throw new ValidationException(
                    "FACULTY_INVALID",
                    $"FacultyID {facultyId} could not be verified in IdentityService. " +
                    "Either the user does not exist, is not Active, or does not have role 'Faculty'.");

            // Course must exist in CourseCatalogService AND be Active.
            var courseOk = await _courseClient.CourseExistsAndActiveAsync(courseId);
            if (!courseOk)
                throw new ValidationException(
                    "COURSE_INVALID",
                    $"CourseID {courseId} could not be verified in CourseCatalogService. " +
                    "Either the course does not exist or is not Active.");
        }

        // ── Local validation helpers ──────────────────────────────────

        private static void ValidateTimeWindow(TimeSpan start, TimeSpan end)
        {
            if (start >= end)
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "StartTime must be earlier than EndTime.");
            if (start < TimeSpan.Zero || end > TimeSpan.FromHours(24))
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    "Times must lie within a single 24-hour day.");
        }

        private static readonly HashSet<string> ValidDays = new(StringComparer.OrdinalIgnoreCase)
        {
            "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"
        };

        private static void ValidateDayOfWeek(string day)
        {
            if (string.IsNullOrWhiteSpace(day) || !ValidDays.Contains(day.Trim()))
                throw new ValidationException(
                    "VALIDATION_FAILED",
                    $"DayOfWeek must be one of: {string.Join(", ", ValidDays)}.");
        }

        private static string NormalizeDay(string day)
        {
            var trimmed = day.Trim().ToLowerInvariant();
            return char.ToUpperInvariant(trimmed[0]) + trimmed[1..];
        }

        // ── Enrichment helpers ────────────────────────────────────────
        //
        // Enrichment fans out distinct CourseIDs and FacultyIDs to CourseCatalogService
        // and IdentityService in parallel so a list of N timetable rows takes
        // (distinct courses + distinct faculty) HTTP calls, not N + N.

        private async Task<List<TimetableDTO>> ToEnrichedDTOsAsync(IEnumerable<Timetable> entities)
        {
            var dtos = entities.Select(MapToDTO).ToList();
            await EnrichAsync(dtos);
            return dtos;
        }

        private async Task<TimetableDTO?> ToEnrichedDTOAsync(Timetable? entity)
        {
            if (entity == null) return null;
            var dto = MapToDTO(entity);
            await EnrichAsync(new[] { dto });
            return dto;
        }

        private async Task EnrichAsync(IList<TimetableDTO> rows)
        {
            if (rows.Count == 0) return;

            var distinctCourseIds = rows.Select(r => r.CourseID).Distinct().ToList();
            var distinctFacultyIds = rows.Select(r => r.FacultyID).Distinct().ToList();

            var courseTasks = distinctCourseIds.ToDictionary(
                id => id,
                id => _courseClient.GetCourseInfoAsync(id));

            var facultyTasks = distinctFacultyIds.ToDictionary(
                id => id,
                id => _identityClient.GetUserInfoAsync(id));

            await Task.WhenAll(courseTasks.Values.Cast<Task>().Concat(facultyTasks.Values));

            foreach (var row in rows)
            {
                if (courseTasks.TryGetValue(row.CourseID, out var ct) && ct.Result is { } course)
                {
                    row.CourseCode = course.Code;
                    row.CourseTitle = course.Title;
                }
                if (facultyTasks.TryGetValue(row.FacultyID, out var ft) && ft.Result is { } user)
                {
                    row.FacultyName = user.Name;
                }
            }
        }

        private static TimetableDTO MapToDTO(Timetable t) => new()
        {
            TimetableID = t.TimetableID,
            CourseID = t.CourseID,
            FacultyID = t.FacultyID,
            RoomID = t.RoomID,
            RoomName = t.Room?.Name,
            RoomBuilding = t.Room?.Building,
            RoomCapacity = t.Room?.Capacity,
            DayOfWeek = t.DayOfWeek,
            StartTime = t.StartTime,
            EndTime = t.EndTime,
            Semester = t.Semester,
            Status = t.Status,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt
        };
    }
}
