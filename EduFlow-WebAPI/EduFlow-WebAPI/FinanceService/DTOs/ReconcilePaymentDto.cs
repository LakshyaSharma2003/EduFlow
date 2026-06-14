using System.ComponentModel.DataAnnotations;

namespace FinanceService.DTOs
{
    /// <summary>
    /// Input for POST /api/payment/{id}/reconcile.
    ///
    /// Reconciling a payment means: a finance officer has visually compared
    /// the recorded Payment against the bank statement and confirmed the
    /// money actually arrived. The optional UTR/reference is stored in the
    /// audit log for traceability — auditors can later cross-check it back
    /// to the bank statement.
    /// </summary>
    public class ReconcilePaymentDto
    {
        /// <summary>
        /// Optional bank reference (UTR, NEFT/RTGS ref, UPI txn ID, cheque
        /// number, etc.). Not stored on Payment directly to avoid schema
        /// churn — captured in the audit log.
        /// </summary>
        [MaxLength(100)]
        public string? BankReference { get; set; }

        /// <summary>
        /// Optional free-text note explaining how the match was confirmed
        /// (e.g. "UPI ref matches bank statement row 12").
        /// </summary>
        [MaxLength(500)]
        public string? Note { get; set; }
    }
}
