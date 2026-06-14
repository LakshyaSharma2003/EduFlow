using FinanceService.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceService.Controllers
{
    // =========================================================================
    //  InternalFinanceController
    //  -------------------------------------------------------------------------
    //  Service-to-service endpoints for NotificationService's background
    //  worker. Auth: X-API-Key header (no user JWT).
    //
    //  GET api/invoice/internal/unpaid
    //     -> List of every Invoice whose status is not Paid/Cancelled, with
    //        StudentID + due date. Caller resolves StudentID -> UserID.
    // =========================================================================
    [ApiController]
    [Route("api/invoice/internal")]
    [AllowAnonymous]
    public class InternalFinanceController : ControllerBase
    {
        private readonly FinanceDbContext _db;
        private readonly IConfiguration _configuration;
        private readonly ILogger<InternalFinanceController> _logger;

        public InternalFinanceController(
            FinanceDbContext db,
            IConfiguration configuration,
            ILogger<InternalFinanceController> logger)
        {
            _db = db;
            _configuration = configuration;
            _logger = logger;
        }

        // =====================================================================
        //  GET: api/invoice/internal/unpaid
        //  Returns every invoice that has not been paid or cancelled.
        // =====================================================================
        [HttpGet("unpaid")]
        public async Task<IActionResult> GetUnpaidInvoices()
        {
            var keyCheck = ValidateApiKey();
            if (keyCheck != null) return keyCheck;

            // Anything not Paid/Cancelled is still owed.
            var unpaidStatuses = new[] { "Pending", "PartiallyPaid", "Overdue", "Issued" };

            var rows = await _db.Invoices
                .Where(i => unpaidStatuses.Contains(i.Status))
                .Select(i => new UnpaidInvoiceResponse
                {
                    InvoiceID = i.InvoiceID,
                    StudentID = i.StudentID,
                    Amount = i.Amount,
                    Currency = i.Currency,
                    DueDate = i.DueDate,
                    Status = i.Status
                })
                .ToListAsync();

            _logger.LogInformation(
                "Internal unpaid-invoices lookup returned {Count} rows.",
                rows.Count);

            return Ok(rows);
        }

        private IActionResult? ValidateApiKey()
        {
            var expectedKey = _configuration["InternalApi:Key"];
            if (string.IsNullOrEmpty(expectedKey))
            {
                _logger.LogError("InternalApi:Key not configured - refusing internal call.");
                return StatusCode(500, new
                {
                    error = "INTERNAL_API_KEY_NOT_CONFIGURED",
                    message = "Server is misconfigured. Contact an administrator."
                });
            }

            if (!Request.Headers.TryGetValue("X-API-Key", out var key) || key != expectedKey)
            {
                return Unauthorized(new
                {
                    error = "INVALID_API_KEY",
                    message = "This endpoint requires a valid X-API-Key header."
                });
            }
            return null;
        }

        public class UnpaidInvoiceResponse
        {
            public int InvoiceID { get; set; }
            public int StudentID { get; set; }
            public decimal Amount { get; set; }
            public string Currency { get; set; } = "INR";
            public DateTime DueDate { get; set; }
            public string Status { get; set; } = string.Empty;
        }
    }
}
