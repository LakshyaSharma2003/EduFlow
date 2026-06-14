using StudentService.Clients;
using StudentService.DTOs;
using StudentService.Models;
using StudentService.Repositories.Interfaces;
using StudentService.Services.Interfaces;

namespace StudentService.Services.Implementations
{
    public class StudentService : IStudentService
    {
        private readonly IStudentRepository _studentRepo;
        private readonly IIdentityClient _identityClient;
        private readonly IDepartmentClient _departmentClient;
        private readonly ILogger<StudentService> _logger;

        private static readonly string[] AllowedStatuses = { "Active", "Suspended", "Graduated" };

        public StudentService(
            IStudentRepository studentRepo,
            IIdentityClient identityClient,
            IDepartmentClient departmentClient,
            ILogger<StudentService> logger)
        {
            _studentRepo = studentRepo;
            _identityClient = identityClient;
            _departmentClient = departmentClient;
            _logger = logger;
        }

        // ── Read operations ──

        public async Task<IEnumerable<StudentDTO>> GetAllStudentsAsync()
        {
            var students = await _studentRepo.GetAllAsync();
            return students.Select(MapToDto);
        }

        public async Task<StudentDTO?> GetStudentByIdAsync(int studentID)
        {
            var student = await _studentRepo.GetByIdAsync(studentID);
            return student == null ? null : MapToDto(student);
        }

        public async Task<StudentDTO?> GetStudentByUserIdAsync(int userID)
        {
            var student = await _studentRepo.GetByUserIdAsync(userID);
            return student == null ? null : MapToDto(student);
        }

        public async Task<StudentDTO?> GetStudentByRollNumberAsync(string rollNumber)
        {
            var student = await _studentRepo.GetByRollNumberAsync(rollNumber);
            return student == null ? null : MapToDto(student);
        }

        public async Task<IEnumerable<StudentDTO>> GetStudentsByDepartmentAsync(int departmentID)
        {
            var students = await _studentRepo.GetByDepartmentAsync(departmentID);
            return students.Select(MapToDto);
        }

        // ── Write operations ──

        public async Task<(bool Success, string Message, StudentDTO? Data)> CreateStudentAsync(CreateStudentDTO dto)
        {
            // 1. Verify UserID exists in IdentityService (M1) with Role = "Student"
            var userExists = await _identityClient.UserExistsWithRoleAsync(dto.UserID, "Student");
            if (!userExists)
                return (false,
                    $"UserID {dto.UserID} does not exist in IdentityService or does not have the 'Student' role.",
                    null);

            // 2. Verify DepartmentID exists and is Active in CourseCatalogService (M3)
            var deptExists = await _departmentClient.DepartmentExistsAndActiveAsync(dto.DepartmentID);
            if (!deptExists)
                return (false,
                    $"DepartmentID {dto.DepartmentID} does not exist or is not active in CourseCatalogService.",
                    null);

            // 3. Guard against duplicate UserID — one User → one Student profile
            if (await _studentRepo.UserIdExistsAsync(dto.UserID))
                return (false, $"A student profile already exists for UserID {dto.UserID}.", null);

            // 4. Guard against duplicate RollNumber
            if (await _studentRepo.RollNumberExistsAsync(dto.RollNumber))
                return (false, $"Roll number '{dto.RollNumber}' is already assigned to another student.", null);

            var student = new Student
            {
                UserID = dto.UserID,
                RollNumber = dto.RollNumber,
                Name = dto.Name,
                DOB = dto.DOB,
                Gender = dto.Gender,
                ContactInfoJSON = dto.ContactInfoJSON,
                AddressJSON = dto.AddressJSON,
                DepartmentID = dto.DepartmentID,
                AdmissionYear = dto.AdmissionYear,
                PassoutYear = dto.PassoutYear,
                Status = "Active",
                CreatedAt = DateTime.UtcNow
            };

            var created = await _studentRepo.CreateAsync(student);

            _logger.LogInformation(
                "Student profile created — StudentID {StudentID} RollNumber {RollNumber} UserID {UserID} DepartmentID {DepartmentID}",
                created.StudentID, created.RollNumber, created.UserID, created.DepartmentID);

            return (true, "Student profile created successfully.", MapToDto(created));
        }

        public async Task<(bool Success, string Message)> UpdateStudentAsync(int studentID, UpdateStudentDTO dto)
        {
            var student = await _studentRepo.GetByIdAsync(studentID);
            if (student == null) return (false, "Student not found.");

            if (!AllowedStatuses.Contains(dto.Status))
                return (false, $"Status must be one of: {string.Join(", ", AllowedStatuses)}");

            // If the department is being changed, re-validate the new one
            if (dto.DepartmentID != student.DepartmentID)
            {
                var deptExists = await _departmentClient.DepartmentExistsAndActiveAsync(dto.DepartmentID);
                if (!deptExists)
                    return (false, $"DepartmentID {dto.DepartmentID} does not exist or is not active.");
            }

            student.Name = dto.Name;
            student.DOB = dto.DOB;
            student.Gender = dto.Gender;
            student.ContactInfoJSON = dto.ContactInfoJSON;
            student.AddressJSON = dto.AddressJSON;
            student.DepartmentID = dto.DepartmentID;
            student.AdmissionYear = dto.AdmissionYear;
            student.PassoutYear = dto.PassoutYear;
            student.Status = dto.Status;

            await _studentRepo.UpdateAsync(student);

            _logger.LogInformation("Student {StudentID} updated", studentID);
            return (true, "Student profile updated successfully.");
        }

        public async Task<(bool Success, string Message)> SuspendStudentAsync(int studentID)
        {
            var student = await _studentRepo.GetByIdAsync(studentID);
            if (student == null) return (false, "Student not found.");

            if (student.Status == "Graduated")
                return (false, "Cannot suspend a student who has already graduated.");

            if (student.Status == "Suspended")
                return (false, "Student is already suspended.");

            student.Status = "Suspended";
            await _studentRepo.UpdateAsync(student);

            _logger.LogInformation("Student {StudentID} suspended", studentID);
            return (true, "Student suspended successfully.");
        }

        public async Task<(bool Success, string Message)> GraduateStudentAsync(int studentID)
        {
            var student = await _studentRepo.GetByIdAsync(studentID);
            if (student == null) return (false, "Student not found.");

            if (student.Status == "Graduated")
                return (false, "Student has already been marked as graduated.");

            student.Status = "Graduated";
            await _studentRepo.UpdateAsync(student);

            _logger.LogInformation("Student {StudentID} marked as Graduated", studentID);
            return (true, "Student graduated successfully.");
        }

        // ── Private helpers ──

        private static StudentDTO MapToDto(Student s) => new StudentDTO
        {
            StudentID = s.StudentID,
            UserID = s.UserID,
            RollNumber = s.RollNumber,
            Name = s.Name,
            DOB = s.DOB,
            Gender = s.Gender,
            ContactInfoJSON = s.ContactInfoJSON,
            AddressJSON = s.AddressJSON,
            DepartmentID = s.DepartmentID,
            AdmissionYear = s.AdmissionYear,
            PassoutYear = s.PassoutYear,
            Status = s.Status,
            CreatedAt = s.CreatedAt
        };
    }
}
