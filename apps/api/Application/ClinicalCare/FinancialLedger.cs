using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

public sealed class AccountAmounts { public Guid Id { get; set; } public decimal Total { get; set; } public decimal Paid { get; set; } }
public static class FinancialLedger
{
    public static IQueryable<AccountAmounts> Amounts(AppDbContext db) =>
        db.Set<TreatmentFinancialAccount>().AsNoTracking().Select(a => new AccountAmounts { Id=a.Id,
            Total=a.AgreedTotal + (db.Set<FinancialCorrection>().Where(c => c.FinancialAccountId == a.Id && c.TreatmentPaymentId == null).Sum(c => (decimal?)(c.CorrectedAmount - c.PreviousAmount)) ?? 0m),
            Paid=(db.Set<TreatmentPayment>().Where(p => p.FinancialAccountId == a.Id).Sum(p => (decimal?)p.Amount) ?? 0m) +
            (db.Set<FinancialCorrection>().Where(c => c.FinancialAccountId == a.Id && c.TreatmentPaymentId != null).Sum(c => (decimal?)(c.CorrectedAmount - c.PreviousAmount)) ?? 0m)});
}
