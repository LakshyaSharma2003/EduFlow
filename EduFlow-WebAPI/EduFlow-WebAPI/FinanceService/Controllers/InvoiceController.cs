using FinanceService.Clients;
using EduFlow.Shared.Audit;
using EduFlow.Shared.Auth;
using EduFlow.Shared.Errors;
using FinanceService.DTOs;
using FinanceService.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FinanceService.Controllers
{
    [ApiController]
    [Route("api/invoice")]
    [Authorize]
    public class InvoiceController : ControllerBase
    {
        private readonly IInvoiceService _service;
        private readonly AuditClient _audit;
        private readonly StudentClient _studentClient;

        public InvoiceController(IInvoiceService service, AuditClient audit, StudentClient studentClient)
        {
            _service = service;
            _audit = audit;
            _studentClient = studentClient;
        }

        private int CurrentUserID => User.GetUserId();

        // =============================================
        //  POST: api/invoice
        // =============================================
        [HttpPost]
        [Authorize(Roles = "FinanceOfficer,Administrator")]
        public async Task<IActionResult> Create([FromBody] CreateInvoiceDto dto)
        {
            if (!ModelState.IsValid)
                throw new ValidationException("VALIDATION_FAILED", "One or more fields are invalid.", ToFieldErrors(ModelState));

            var invoice = await _service.CreateAsync(dto, CurrentUserID);

            await _audit.LogAsync(CurrentUserID, AuditActions.InvoiceCreated, "Invoice", invoice.InvoiceID,
                $"Invoice created for StudentID {invoice.StudentID}, " +
                $"Amount {invoice.Amount} {invoice.Currency}, DueDate {invoice.DueDate:yyyy-MM-dd}");

            return CreatedAtAction(nameof(GetById), new { id = invoice.InvoiceID }, invoice);
        }

        // =============================================
        //  POST: api/invoice/bulk
        // =============================================
        [HttpPost("bulk")]
        [Authorize(Roles = "FinanceOfficer,Administrator")]
        public async Task<IActionResult> CreateBulk([FromBody] BulkInvoiceDto dto)
        {
            if (!ModelState.IsValid)
                throw new ValidationException("VALIDATION_FAILED", "One or more fields are invalid.", ToFieldErrors(ModelState));

            var result = await _service.CreateBulkAsync(dto, CurrentUserID);

            await _audit.LogAsync(CurrentUserID, AuditActions.InvoiceBulk, "Invoice", null,
                $"Bulk invoice generation: {result.IssuedCount} issued, " +
                $"{result.SkippedCount} skipped, {result.Failures.Count} failed.");

            return Ok(new
            {
                issuedCount = result.IssuedCount,
                skippedCount = result.SkippedCount,
                failures = result.Failures,
                message = BuildSummaryMessage(result)
            });
        }

        // =============================================
        //  GET: api/invoice
        // =============================================
        [HttpGet]
        [Authorize(Roles = "FinanceOfficer,Administrator,ComplianceOfficer")]
        public async Task<IActionResult> GetAll()
            => Ok(await _service.GetAllAsync());

        // =============================================
        //  GET: api/invoice/{id}
        // =============================================
        [HttpGet("{id:int}")]
        [Authorize(Roles = "FinanceOfficer,Administrator,ComplianceOfficer")]
        public async Task<IActionResult> GetById(int id)
        {
            var invoice = await _service.GetByIdAsync(id)
                ?? throw new NotFoundException("INVOICE_NOT_FOUND", "Invoice", id);
            return Ok(invoice);
        }

        // =============================================
        //  GET: api/invoice/student/{studentId}
        // =============================================
        [HttpGet("student/{studentId:int}")]
        [Authorize(Roles = "FinanceOfficer,Administrator,Registrar,Student")]
        public async Task<IActionResult> GetByStudent(int studentId)
        {
            if (User.IsInRole("Student"))
            {
                var own = await _studentClient.GetMyStudentIdAsync();
                if (own == null || own.Value != studentId)
                    throw new ForbiddenException("ACCESS_DENIED", "You may only view your own invoice data.");
            }
            return Ok(await _service.GetByStudentAsync(studentId));
        }

        // =============================================
        //  GET: api/invoice/unpaid
        // =============================================
        [HttpGet("unpaid")]
        [Authorize(Roles = "FinanceOfficer,Administrator")]
        public async Task<IActionResult> GetUnpaid()
            => Ok(await _service.GetUnpaidAsync());

        // =============================================
        //  GET: api/invoice/overdue
        // =============================================
        [HttpGet("overdue")]
        [Authorize(Roles = "FinanceOfficer,Administrator")]
        public async Task<IActionResult> GetOverdue()
            => Ok(await _service.GetOverdueAsync());

        // =============================================
        //  PATCH: api/invoice/{id}
        // =============================================
        [HttpPatch("{id:int}")]
        [Authorize(Roles = "FinanceOfficer,Administrator")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateInvoiceDto dto)
        {
            if (!ModelState.IsValid)
                throw new ValidationException("VALIDATION_FAILED", "One or more fields are invalid.", ToFieldErrors(ModelState));

            // Pass CurrentUserID so the auto-created payment record has RecordedBy stamped correctly
            var updated = await _service.UpdateAsync(id, dto, CurrentUserID);

            await _audit.LogAsync(CurrentUserID, AuditActions.InvoiceUpdated, "Invoice", id,
                $"Invoice updated. New status: {updated.Status}, Amount: {updated.Amount}" +
                (dto.Status == "Paid" && dto.PaymentMethod != null
                    ? $", PaymentMethod: {dto.PaymentMethod}"
                    : string.Empty));

            return Ok(updated);
        }

        // =============================================
        //  DELETE: api/invoice/{id}
        // =============================================
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int id)
        {
            await _service.DeleteAsync(id);

            await _audit.LogAsync(CurrentUserID, AuditActions.InvoiceDeleted, "Invoice", id,
                $"Invoice {id} deleted (soft-delete) by UserID {CurrentUserID}");

            return NoContent();
        }

        // ── Private helpers ───────────────────────────────────────────────────

        private static string BuildSummaryMessage(BulkInvoiceResult result)
        {
            var parts = new List<string>();
            if (result.IssuedCount > 0) parts.Add($"{result.IssuedCount} issued");
            if (result.SkippedCount > 0) parts.Add($"{result.SkippedCount} skipped");
            if (result.Failures.Count > 0) parts.Add($"{result.Failures.Count} failed");
            return parts.Count > 0 ? string.Join(", ", parts) + "." : "No invoices processed.";
        }

        private static Dictionary<string, string[]> ToFieldErrors(ModelStateDictionary modelState)
            => modelState.Where(kvp => kvp.Value!.Errors.Count > 0)
                         .ToDictionary(
                             kvp => kvp.Key,
                             kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray());
    }
}
