using EduFlow.Shared.Errors;
using FinanceService.DTOs;
using FinanceService.Models;
using FinanceService.Repositories.Interfaces;
using FinanceService.Services.Interfaces;

namespace FinanceService.Services.Implementations
{
    public class PaymentService : IPaymentService
    {
        private readonly IPaymentRepository _paymentRepo;
        private readonly IInvoiceRepository _invoiceRepo;
        private readonly IInvoiceService _invoiceService;

        public PaymentService(
            IPaymentRepository paymentRepo,
            IInvoiceRepository invoiceRepo,
            IInvoiceService invoiceService)
        {
            _paymentRepo = paymentRepo;
            _invoiceRepo = invoiceRepo;
            _invoiceService = invoiceService;
        }

        public async Task<Payment?> GetByIdAsync(int id)
            => await _paymentRepo.GetByIdAsync(id);

        public async Task<IEnumerable<Payment>> GetAllAsync()
            => await _paymentRepo.GetAllAsync();

        public async Task<IEnumerable<Payment>> GetByInvoiceAsync(int invoiceId)
            => await _paymentRepo.GetByInvoiceAsync(invoiceId);

        public async Task<IEnumerable<Payment>> GetByStudentAsync(int studentId)
            => await _paymentRepo.GetByStudentAsync(studentId);

        public async Task<Payment> CreateAsync(CreatePaymentDto dto, int recordedBy)
        {
            var invoice = await _invoiceRepo.GetByIdAsync(dto.InvoiceID)
                ?? throw new NotFoundException("INVOICE_NOT_FOUND", "Invoice", dto.InvoiceID);

            if (invoice.Status == "Cancelled")
            {
                throw new ConflictException(
                    "INVOICE_CANCELLED",
                    $"Invoice {invoice.InvoiceID} has been cancelled and cannot accept payments.");
            }

            if (invoice.Status == "Paid")
            {
                throw new ConflictException(
                    "INVOICE_ALREADY_PAID",
                    $"Invoice {invoice.InvoiceID} is already paid in full.");
            }

            if (dto.Amount <= 0)
            {
                throw new ValidationException(
                    "INVALID_AMOUNT",
                    "Amount must be greater than zero.");
            }

            // Don't allow overpayment — sum of paid + this attempt must not exceed invoice total.
            var alreadyPaid = await _paymentRepo.GetTotalPaidForInvoiceAsync(invoice.InvoiceID);
            if (alreadyPaid + dto.Amount > invoice.Amount)
            {
                var remaining = invoice.Amount - alreadyPaid;
                throw new ValidationException(
                    "INVALID_AMOUNT",
                    $"Payment exceeds invoice balance. Remaining balance is {remaining:0.00} {invoice.Currency}.");
            }

            var payment = new Payment
            {
                InvoiceID = invoice.InvoiceID,
                StudentID = invoice.StudentID,   // pulled from invoice — never trust client
                Amount = dto.Amount,
                Method = dto.Method,
                PaidAt = DateTime.UtcNow,
                Status = "Completed",
                RefundedAmount = 0m,
                RecordedBy = recordedBy,
                IsDeleted = false
            };

            var saved = await _paymentRepo.AddAsync(payment);

            // Trigger invoice status update (PartiallyPaid -> Paid lifecycle).
            await _invoiceService.RecalculateStatusAsync(invoice.InvoiceID);

            return saved;
        }

        public async Task<Payment> RefundAsync(int paymentId, RefundPaymentDto dto)
        {
            var payment = await _paymentRepo.GetByIdAsync(paymentId)
                ?? throw new NotFoundException("PAYMENT_NOT_FOUND", "Payment", paymentId);

            if (payment.Status == "Failed")
            {
                throw new ConflictException(
                    "PAYMENT_NOT_REFUNDABLE",
                    "Failed payments cannot be refunded.");
            }

            if (dto.Amount <= 0)
            {
                throw new ValidationException(
                    "INVALID_AMOUNT",
                    "Refund amount must be greater than zero.");
            }

            // Cumulative refund check — partial refunds allowed up to original amount.
            var refundable = payment.Amount - payment.RefundedAmount;
            if (dto.Amount > refundable)
            {
                throw new ValidationException(
                    "REFUND_EXCEEDS_PAYMENT",
                    $"Refund of {dto.Amount:0.00} exceeds the refundable balance ({refundable:0.00}).");
            }

            payment.RefundedAmount += dto.Amount;

            // Mark fully refunded if 100% reclaimed; otherwise stay Completed but with partial refund recorded.
            if (payment.RefundedAmount >= payment.Amount)
            {
                payment.Status = "Refunded";
            }

            await _paymentRepo.UpdateAsync(payment);

            // Recalculate invoice status — refund may shift Paid -> PartiallyPaid -> Issued.
            await _invoiceService.RecalculateStatusAsync(payment.InvoiceID);

            return payment;
        }

        // =====================================================================
        //  ReconcileAsync — finance officer confirms a payment vs bank record.
        //  ---------------------------------------------------------------------
        //  Status transitions allowed:
        //     Completed -> Reconciled
        //
        //  All other source states are rejected:
        //     Pending     -> "still in-flight, can't reconcile yet"
        //     Failed      -> "no money arrived, nothing to reconcile"
        //     Refunded    -> "money already returned, nothing to reconcile"
        //     Reconciled  -> "already done"
        //
        //  After reconciliation, the invoice may move Paid -> still-Paid
        //  (no state change for the invoice — payments and invoice statuses
        //  are independent concepts).
        // =====================================================================
        public async Task<Payment> ReconcileAsync(int paymentId, ReconcilePaymentDto dto)
        {
            var payment = await _paymentRepo.GetByIdAsync(paymentId)
                ?? throw new NotFoundException("PAYMENT_NOT_FOUND", "Payment", paymentId);

            if (payment.Status == "Reconciled")
            {
                throw new ConflictException(
                    "PAYMENT_ALREADY_RECONCILED",
                    $"Payment {payment.PaymentID} has already been reconciled.");
            }

            if (payment.Status != "Completed")
            {
                throw new ConflictException(
                    "PAYMENT_NOT_RECONCILABLE",
                    $"Only Completed payments can be reconciled. Current status: {payment.Status}.");
            }

            payment.Status = "Reconciled";
            await _paymentRepo.UpdateAsync(payment);

            // No invoice recalculation needed — Reconciled does not affect the
            // amount-paid total. The invoice was already set to Paid (or
            // PartiallyPaid) at the time the original Completed payment was
            // recorded. Reconciliation is purely an audit-trail confirmation.

            return payment;
        }
    }
}
