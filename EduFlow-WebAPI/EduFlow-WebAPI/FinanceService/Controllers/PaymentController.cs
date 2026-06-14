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
    [Route("api/payment")]
    [Authorize]
    public class PaymentController : ControllerBase
    {
        private readonly IPaymentService _service;
        private readonly AuditClient _audit;
        private readonly StudentClient _studentClient;

        public PaymentController(IPaymentService service, AuditClient audit, StudentClient studentClient)
        {
            _service = service;
            _audit = audit;
            _studentClient = studentClient;
        }

        private int CurrentUserID => User.GetUserId();

        [HttpPost]
        [Authorize(Roles = "FinanceOfficer,Administrator,Student")]
        public async Task<IActionResult> Create([FromBody] CreatePaymentDto dto)
        {
            if (!ModelState.IsValid)
                throw new ValidationException("VALIDATION_FAILED", "One or more fields are invalid.", ToFieldErrors(ModelState));

            var payment = await _service.CreateAsync(dto, CurrentUserID);

            await _audit.LogAsync(CurrentUserID, AuditActions.PaymentRecorded, "Payment", payment.PaymentID,
                $"Payment recorded: InvoiceID {payment.InvoiceID}, StudentID {payment.StudentID}, Amount {payment.Amount}, Method {payment.Method}");

            return CreatedAtAction(nameof(GetById), new { id = payment.PaymentID }, payment);
        }

        [HttpGet]
        [Authorize(Roles = "FinanceOfficer,Administrator,ComplianceOfficer")]
        public async Task<IActionResult> GetAll()
    => Ok(await _service.GetAllAsync());

        [HttpGet("{id:int}")]
        [Authorize(Roles = "FinanceOfficer,Administrator,ComplianceOfficer")]
        public async Task<IActionResult> GetById(int id)
        {
            var payment = await _service.GetByIdAsync(id)
                ?? throw new NotFoundException("PAYMENT_NOT_FOUND", "Payment", id);
            return Ok(payment);
        }

        [HttpGet("invoice/{invoiceId:int}")]
        [Authorize(Roles = "FinanceOfficer,Administrator,ComplianceOfficer")]
        public async Task<IActionResult> GetByInvoice(int invoiceId)
            => Ok(await _service.GetByInvoiceAsync(invoiceId));

        [HttpGet("student/{studentId:int}")]
        [Authorize(Roles = "FinanceOfficer,Administrator,Registrar,Student")]
        public async Task<IActionResult> GetByStudent(int studentId)
        {
            // Student may only view their own data
            if (User.IsInRole("Student"))
            {
                var own = await _studentClient.GetMyStudentIdAsync();
                if (own == null || own.Value != studentId)
                    throw new ForbiddenException("ACCESS_DENIED", "You may only view your own payment data.");
            }
            return Ok(await _service.GetByStudentAsync(studentId));
        }

        [HttpPost("{id:int}/refund")]
        [Authorize(Roles = "FinanceOfficer,Administrator")]
        public async Task<IActionResult> Refund(int id, [FromBody] RefundPaymentDto dto)
        {
            if (!ModelState.IsValid)
                throw new ValidationException("VALIDATION_FAILED", "One or more fields are invalid.", ToFieldErrors(ModelState));

            var refunded = await _service.RefundAsync(id, dto);

            await _audit.LogAsync(CurrentUserID, AuditActions.PaymentRefunded, "Payment", id,
                $"Payment {id} refunded. Refund amount: {dto.Amount}");

            return Ok(refunded);
        }

        private static Dictionary<string, string[]> ToFieldErrors(ModelStateDictionary modelState)
            => modelState.Where(kvp => kvp.Value!.Errors.Count > 0)
                         .ToDictionary(kvp => kvp.Key, kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

        // File: FinanceService/Controllers/PaymentController.cs
        //
        // Insert this new endpoint AFTER the existing `Refund` action and BEFORE
        // the `ToFieldErrors` helper at the bottom of the class.
        // =============================================================================

        // =====================================================================
        //  POST: api/payment/{id}/reconcile
        //
        //  Finance officer marks a completed payment as bank-confirmed.
        //  Auditors later use this status to confirm books balance.
        //
        //  Roles allowed: FinanceOfficer, Administrator.
        //  Source-state allowed: only "Completed". See PaymentService.ReconcileAsync.
        // =====================================================================
        [HttpPost("{id:int}/reconcile")]
        [Authorize(Roles = "FinanceOfficer,Administrator")]
        public async Task<IActionResult> Reconcile(int id, [FromBody] ReconcilePaymentDto? dto)
        {
            // Body is optional — empty body means "reconcile with no UTR/note".
            dto ??= new ReconcilePaymentDto();

            var reconciled = await _service.ReconcileAsync(id, dto);

            // Audit log captures the bank reference + free-text note so an
            // auditor can later trace this match back to the bank statement.
            var details = string.IsNullOrWhiteSpace(dto.BankReference)
                ? $"Payment {id} reconciled. Invoice: {reconciled.InvoiceID}"
                : $"Payment {id} reconciled. Invoice: {reconciled.InvoiceID}, UTR/Ref: {dto.BankReference}"
                  + (string.IsNullOrWhiteSpace(dto.Note) ? "" : $", Note: {dto.Note}");

            await _audit.LogAsync(CurrentUserID, AuditActions.PaymentReconciled, "Payment", id, details);

            return Ok(reconciled);
        }
    }
}
