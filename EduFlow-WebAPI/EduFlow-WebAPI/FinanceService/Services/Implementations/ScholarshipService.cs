using EduFlow.Shared.Errors;
using FinanceService.DTOs;
using FinanceService.Models;
using FinanceService.Repositories.Interfaces;
using FinanceService.Services.Interfaces;

namespace FinanceService.Services.Implementations
{
    public class ScholarshipService : IScholarshipService
    {
        private readonly IScholarshipRepository _repo;
        private readonly FinanceService.Clients.StudentClient _studentClient;

        public ScholarshipService(
    IScholarshipRepository repo,
    FinanceService.Clients.StudentClient studentClient)
        {
            _repo = repo;
            _studentClient = studentClient;
        }

        public async Task<Scholarship?> GetByIdAsync(int id)
            => await _repo.GetByIdAsync(id);

        public async Task<IEnumerable<Scholarship>> GetAllAsync()
    => await _repo.GetAllAsync();

        public async Task<IEnumerable<Scholarship>> GetByStudentAsync(int studentId)
            => await _repo.GetByStudentAsync(studentId);

        public async Task<Scholarship> CreateAsync(CreateScholarshipDto dto, int awardedBy)
        {
            // Validate StudentID exists in M2 StudentService before awarding the scholarship.
            var studentExists = await _studentClient.StudentExistsAsync(dto.StudentID);
            if (!studentExists)
            {
                throw new NotFoundException("STUDENT_NOT_FOUND", "Student", dto.StudentID);
            }

            if (dto.Amount <= 0)
            {
                throw new ValidationException(
                    "INVALID_AMOUNT",
                    "Amount must be greater than zero.");
            }

            var scholarship = new Scholarship
            {
                StudentID   = dto.StudentID,
                ProgramName = dto.ProgramName,
                Amount      = dto.Amount,
                AwardedAt   = DateTime.UtcNow,
                Status      = "Active",
                AwardedBy   = awardedBy,
                IsDeleted   = false
            };

            return await _repo.AddAsync(scholarship);
        }

        public async Task<Scholarship> UpdateAsync(int id, UpdateScholarshipDto dto)
        {
            var scholarship = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException("SCHOLARSHIP_NOT_FOUND", "Scholarship", id);

            if (dto.Amount.HasValue)
            {
                if (dto.Amount.Value <= 0)
                {
                    throw new ValidationException(
                        "INVALID_AMOUNT",
                        "Amount must be greater than zero.");
                }
                scholarship.Amount = dto.Amount.Value;
            }

            if (!string.IsNullOrWhiteSpace(dto.ProgramName))
            {
                scholarship.ProgramName = dto.ProgramName;
            }

            if (!string.IsNullOrWhiteSpace(dto.Status))
            {
                scholarship.Status = dto.Status;
            }

            await _repo.UpdateAsync(scholarship);
            return scholarship;
        }

        public async Task DeleteAsync(int id)
        {
            var scholarship = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException("SCHOLARSHIP_NOT_FOUND", "Scholarship", id);

            await _repo.SoftDeleteAsync(scholarship.ScholarshipID);
        }
    }
}
