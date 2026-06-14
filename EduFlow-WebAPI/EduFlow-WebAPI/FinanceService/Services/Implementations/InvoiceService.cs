using EduFlow.Shared.Contracts;
using EduFlow.Shared.Errors;
using FinanceService.DTOs;
using FinanceService.Models;
using FinanceService.Repositories.Interfaces;
using FinanceService.Services.Interfaces;

namespace FinanceService.Services.Implementations
{
    public class InvoiceService : IInvoiceService
    {
        private readonly IInvoiceRepository _invoiceRepo;
        private readonly IPaymentRepository _paymentRepo;
        private readonly IScholarshipRepository _scholarshipRepo;
        private readonly FinanceService.Clients.StudentClient _studentClient;

        public InvoiceService(
            IInvoiceRepository invoiceRepo,
            IPaymentRepository paymentRepo,
            IScholarshipRepository scholarshipRepo,
            FinanceService.Clients.StudentClient studentClient)
        {
            _invoiceRepo = invoiceRepo;
            _paymentRepo = paymentRepo;
            _scholarshipRepo = scholarshipRepo;
            _studentClient = studentClient;
        }

        public async Task<Invoice?> GetByIdAsync(int id)
            => await _invoiceRepo.GetByIdAsync(id);

        public async Task<IEnumerable<Invoice>> GetAllAsync()
            => await _invoiceRepo.GetAllAsync();

        public async Task<IEnumerable<Invoice>> GetByStudentAsync(int studentId)
            => await _invoiceRepo.GetByStudentAsync(studentId);

        public async Task<IEnumerable<Invoice>> GetUnpaidAsync()
            => await _invoiceRepo.GetUnpaidAsync();

        public async Task<IEnumerable<Invoice>> GetOverdueAsync()
            => await _invoiceRepo.GetOverdueAsync(DateTime.UtcNow);

        public async Task<Invoice> CreateAsync(CreateInvoiceDto dto, int issuedBy)
        {
            var studentExists = await _studentClient.StudentExistsAsync(dto.StudentID);
            if (!studentExists)
                throw new NotFoundException("STUDENT_NOT_FOUND", "Student", dto.StudentID);

            if (dto.DueDate.Date < DateTime.UtcNow.Date)
                throw new ValidationException("DUE_DATE_IN_PAST", "DueDate must be today or a future date.");

            if (dto.Amount <= 0)
                throw new ValidationException("INVALID_AMOUNT", "Amount must be greater than zero.");

            var invoice = new Invoice
            {
                StudentID = dto.StudentID,
                Amount = dto.Amount,
                Currency = string.IsNullOrWhiteSpace(dto.Currency) ? "INR" : dto.Currency.ToUpperInvariant(),
                DueDate = dto.DueDate,
                IssuedAt = DateTime.UtcNow,
                Status = "Issued",
                InvoiceURI = dto.InvoiceURI,
                IssuedBy = issuedBy,
                IsDeleted = false
            };

            return await _invoiceRepo.AddAsync(invoice);
        }

        /// <summary>
        /// Bulk invoice creation with full per-row feedback.
        ///
        /// Validation order per row:
        ///   1. StudentID exists in M2 (pre-validated once per distinct ID).
        ///   2. Amount > 0.
        ///   3. DueDate is today or future.
        ///
        /// Distinct StudentIDs are verified against M2 ONCE, not once per row.
        /// A 500-row batch with 40 unique students makes 40 calls to M2 rather than 500.
        /// </summary>
        public async Task<BulkInvoiceResult> CreateBulkAsync(BulkInvoiceDto dto, int issuedBy)
        {
            var result = new BulkInvoiceResult();
            var now = DateTime.UtcNow;

            if (dto.Invoices == null || dto.Invoices.Count == 0)
                return result;

            // Step 1: pre-validate distinct StudentIDs against M2
            var distinctStudentIds = dto.Invoices.Select(i => i.StudentID).Distinct().ToList();
            var validStudentIds = new HashSet<int>();

            foreach (var sid in distinctStudentIds)
            {
                bool exists;
                try { exists = await _studentClient.StudentExistsAsync(sid); }
                catch { exists = false; }
                if (exists) validStudentIds.Add(sid);
            }

            // Step 2: process each row
            var invoicesToInsert = new List<Invoice>();

            for (var i = 0; i < dto.Invoices.Count; i++)
            {
                var item = dto.Invoices[i];
                var rowRef = $"Row {i + 1} (StudentID {item.StudentID})";

                if (!validStudentIds.Contains(item.StudentID))
                {
                    result.Failures.Add($"{rowRef}: StudentID {item.StudentID} not found in StudentService (M2) or M2 is unreachable.");
                    continue;
                }
                if (item.Amount <= 0)
                {
                    result.Failures.Add($"{rowRef}: Amount must be greater than zero (got {item.Amount}).");
                    continue;
                }
                if (item.DueDate.Date < now.Date)
                {
                    result.Failures.Add($"{rowRef}: DueDate {item.DueDate:yyyy-MM-dd} is in the past. DueDate must be today or a future date.");
                    continue;
                }

                invoicesToInsert.Add(new Invoice
                {
                    StudentID = item.StudentID,
                    Amount = item.Amount,
                    Currency = string.IsNullOrWhiteSpace(item.Currency) ? "INR" : item.Currency.ToUpperInvariant(),
                    DueDate = item.DueDate,
                    IssuedAt = now,
                    Status = "Issued",
                    InvoiceURI = item.InvoiceURI,
                    IssuedBy = issuedBy,
                    IsDeleted = false
                });
            }

            // Step 3: persist valid rows
            if (invoicesToInsert.Count > 0)
            {
                await _invoiceRepo.AddRangeAsync(invoicesToInsert);
                result.IssuedCount = invoicesToInsert.Count;
            }

            if (result.IssuedCount == 0 && result.SkippedCount == 0 && result.Failures.Count > 0)
            {
                throw new ValidationException(
                    "ALL_ROWS_REJECTED",
                    $"No invoices were created — all {result.Failures.Count} rows failed validation. See the Failures list for details.");
            }

            return result;
        }

        public async Task<Invoice> UpdateAsync(int id, UpdateInvoiceDto dto, int updatedBy = 0)
        {
            var invoice = await _invoiceRepo.GetByIdAsync(id)
                ?? throw new NotFoundException("INVOICE_NOT_FOUND", "Invoice", id);

            if (invoice.Status == "Paid" && dto.Amount.HasValue && dto.Amount.Value != invoice.Amount)
                throw new ConflictException(
                    "INVOICE_ALREADY_PAID",
                    $"Invoice {id} is already paid in full and its amount cannot be modified.");

            if (dto.Amount.HasValue)
            {
                if (dto.Amount.Value <= 0)
                    throw new ValidationException("INVALID_AMOUNT", "Amount must be greater than zero.");
                invoice.Amount = dto.Amount.Value;
            }

            if (dto.DueDate.HasValue)
                invoice.DueDate = dto.DueDate.Value;

            // ── KEY FIX ────────────────────────────────────────────────────────
            // When a finance officer manually sets status → Paid (cash / cheque /
            // DD / bank transfer), create a payment record so it appears in the
            // student's Payment History tab. Without this, only portal payments
            // (POST /payment) produced a record; offline payments were invisible.
            if (!string.IsNullOrWhiteSpace(dto.Status) &&
                dto.Status == "Paid" &&
                invoice.Status != "Paid")
            {
                var alreadyPaid = await _paymentRepo.GetTotalPaidForInvoiceAsync(invoice.InvoiceID);
                var remaining = invoice.Amount - alreadyPaid;

                if (remaining > 0)
                {
                    var payment = new Payment
                    {
                        InvoiceID = invoice.InvoiceID,
                        StudentID = invoice.StudentID,
                        Amount = remaining,
                        Method = dto.PaymentMethod ?? "Cash",
                        PaidAt = DateTime.UtcNow,
                        Status = "Completed",
                        RefundedAmount = 0m,
                        RecordedBy = updatedBy,
                        IsDeleted = false
                    };
                    await _paymentRepo.AddAsync(payment);
                }
            }
            // ──────────────────────────────────────────────────────────────────

            if (!string.IsNullOrWhiteSpace(dto.Status))
                invoice.Status = dto.Status;

            if (dto.InvoiceURI != null)
                invoice.InvoiceURI = dto.InvoiceURI;

            await _invoiceRepo.UpdateAsync(invoice);
            return invoice;
        }

        public async Task DeleteAsync(int id)
        {
            var invoice = await _invoiceRepo.GetByIdAsync(id)
                ?? throw new NotFoundException("INVOICE_NOT_FOUND", "Invoice", id);

            await _invoiceRepo.SoftDeleteAsync(invoice.InvoiceID);
        }

        public async Task RecalculateStatusAsync(int invoiceId)
        {
            var invoice = await _invoiceRepo.GetByIdAsync(invoiceId);
            if (invoice == null) return;

            if (invoice.Status == "Cancelled" || invoice.Status == "Refunded")
                return;

            var paid = await _paymentRepo.GetTotalPaidForInvoiceAsync(invoiceId);
            string newStatus;

            if (paid >= invoice.Amount)
                newStatus = "Paid";
            else if (paid > 0)
                newStatus = "PartiallyPaid";
            else if (invoice.DueDate < DateTime.UtcNow && invoice.Status != "Paid")
                newStatus = "Overdue";
            else
                newStatus = "Issued";

            if (invoice.Status != newStatus)
            {
                invoice.Status = newStatus;
                await _invoiceRepo.UpdateAsync(invoice);
            }
        }

        public async Task<FinanceSummaryDto> GetSummaryAsync(DateTime? from, DateTime? to)
        {
            var allInvoices = (await _invoiceRepo.GetAllAsync()).ToList();
            var allPayments = (await _paymentRepo.GetAllAsync()).ToList();
            var allScholarships = (await _scholarshipRepo.GetAllAsync()).ToList();

            if (from.HasValue)
            {
                allInvoices = allInvoices.Where(i => i.IssuedAt >= from.Value).ToList();
                allPayments = allPayments.Where(p => p.PaidAt >= from.Value).ToList();
                allScholarships = allScholarships.Where(s => s.AwardedAt >= from.Value).ToList();
            }

            if (to.HasValue)
            {
                allInvoices = allInvoices.Where(i => i.IssuedAt <= to.Value).ToList();
                allPayments = allPayments.Where(p => p.PaidAt <= to.Value).ToList();
                allScholarships = allScholarships.Where(s => s.AwardedAt <= to.Value).ToList();
            }

            var totalInvoiced = allInvoices.Sum(i => i.Amount);
            var totalCollected = allPayments
                .Where(p => p.Status == "Completed" || p.Status == "Refunded")
                .Sum(p => p.Amount - p.RefundedAmount);
            var totalRefunded = allPayments.Sum(p => p.RefundedAmount);
            var totalOutstanding = totalInvoiced - totalCollected;
            var totalScholarshipAwarded = allScholarships
                .Where(s => s.Status == "Active" || s.Status == "Awarded")
                .Sum(s => s.Amount);

            var now = DateTime.UtcNow;
            var paidCount = allInvoices.Count(i => i.Status == "Paid");
            var overdueCount = allInvoices.Count(i =>
                i.DueDate < now &&
                i.Status != "Paid" &&
                i.Status != "Cancelled" &&
                i.Status != "Refunded");

            var currency = allInvoices.FirstOrDefault()?.Currency ?? "INR";

            var byStatus = allInvoices
                .GroupBy(i => i.Status)
                .Select(g => new InvoiceStatusBucketDto
                {
                    Status = g.Key,
                    Count = g.Count(),
                    Amount = g.Sum(i => i.Amount)
                })
                .OrderByDescending(b => b.Amount)
                .ToList();

            return new FinanceSummaryDto
            {
                TotalInvoiced = totalInvoiced,
                TotalCollected = totalCollected,
                TotalOutstanding = totalOutstanding,
                TotalRefunded = totalRefunded,
                TotalScholarshipAwarded = totalScholarshipAwarded,
                InvoiceCount = allInvoices.Count,
                PaidInvoiceCount = paidCount,
                OverdueInvoiceCount = overdueCount,
                Currency = currency,
                ByStatus = byStatus
            };
        }
    }
}
