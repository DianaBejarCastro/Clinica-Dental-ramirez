using ClinicaRamirez.Api.Application.DentalCharting;
using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.DTOs;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

public sealed partial class ClinicalCareService
{
    private IQueryable<TreatmentPlan> BillingPlans(Guid patientId) => db.Set<TreatmentPlan>()
        .Where(p => db.Set<TreatmentEpisode>().Any(e => e.Id == p.TreatmentEpisodeId && e.PatientProfileId == patientId));

    private async Task<(Guid Doctor, bool Finance)> BillingAccess(Guid patientId)
    {
        if (!await Can("treatments.view")) throw new ApiException(403, "No tienes permiso para consultar planes.");
        var doctor = await new ChartingAccess(db, support).SharedPatient(patientId);
        var finance = await Can("payments.view") && await db.Appointments.AnyAsync(a => a.PatientId == patientId && a.DoctorId == doctor)
            && await db.DoctorCenters.AnyAsync(c => c.DoctorId == doctor && c.IsActive && c.Center.IsActive && c.Center.Clinic.IsActive);
        return (doctor, finance);
    }

    private static string? BillingImage(byte[]? value) => value is null ? null : "data:image/png;base64," + Convert.ToBase64String(value);
    private static PatientTreatmentBillingMetadata BillingMetadata(PatientTreatmentBillingVersion version, bool finance) => new(
        version.Id, version.Revision, version.PlanDate, version.Diagnosis, version.Extractions, version.Description,
        version.SignatureName, BillingImage(version.SignatureImage), finance ? version.Installments.OrderBy(i => i.Number)
            .Select(i => new PatientTreatmentInstallmentInput(i.Number, i.Amount, i.DueDate)).ToArray() : []);

    public async Task<PatientTreatmentBillingContext> GetPatientTreatmentBilling(Guid patientId)
    {
        var access = await BillingAccess(patientId);
        var context = await consultationScope.Resolve(patientId);
        var query = BillingPlans(patientId);
        if (context != null) query = query.Where(p => p.TreatmentEpisodeId == context.TreatmentEpisodeId);
        var plans = await query.AsNoTracking().OrderByDescending(p => p.CreatedAt).ToArrayAsync();
        var result = new List<PatientTreatmentBillingPlan>();
        foreach (var plan in plans) result.Add(await BillingPlanDto(patientId, plan, access.Doctor, access.Finance));
        return new(result.ToArray());
    }

    private async Task<PatientTreatmentBillingPlan> BillingPlanDto(Guid patientId, TreatmentPlan plan, Guid doctorId, bool finance)
    {
        var episode = await db.Set<TreatmentEpisode>().AsNoTracking().SingleAsync(e => e.Id == plan.TreatmentEpisodeId && e.PatientProfileId == patientId);
        var doctor = await db.DoctorProfiles.AsNoTracking().Include(d => d.User).SingleAsync(d => d.Id == episode.PrimaryDoctorProfileId);
        var metadata = await db.Set<PatientTreatmentBillingVersion>().AsNoTracking().Include(v => v.Installments)
            .Where(v => v.TreatmentPlanId == plan.Id).OrderByDescending(v => v.Revision).FirstOrDefaultAsync();
        var active = await db.PatientProfiles.AnyAsync(p => p.Id == patientId && p.IsActive && p.User.IsActive);
        var own = doctorId == episode.PrimaryDoctorProfileId;
        var canEdit = active && own && await Can("treatments.update");
        var account = finance ? await db.Set<TreatmentFinancialAccount>().AsNoTracking().SingleOrDefaultAsync(a => a.TreatmentPlanId == plan.Id) : null;
        PatientTreatmentFinance? accountDto = null;
        if (account is not null)
        {
            var amounts = await FinancialLedger.Amounts(db).SingleAsync(a => a.Id == account.Id);
            var original = await db.Set<TreatmentPayment>().AsNoTracking().Where(p => p.FinancialAccountId == account.Id)
                .OrderBy(p => p.PaidAt).ThenBy(p => p.Id).ToArrayAsync();
            var corrections = await db.Set<FinancialCorrection>().AsNoTracking().Where(c => c.FinancialAccountId == account.Id && c.TreatmentPaymentId != null).ToArrayAsync();
            var ids = original.Select(p => p.Id).ToArray();
            var signatures = await db.Set<TreatmentPaymentSignature>().AsNoTracking().Where(s => ids.Contains(s.TreatmentPaymentId)).ToDictionaryAsync(s => s.TreatmentPaymentId);
            var paymentDtos = original.Select(p => {
                signatures.TryGetValue(p.Id, out var signature);
                return new PatientTreatmentPaymentDto(p.Id, p.Amount, p.Amount + corrections.Where(c => c.TreatmentPaymentId == p.Id).Sum(c => c.CorrectedAmount - c.PreviousAmount),
                    p.PaidAt, p.PaymentMethod, p.Reference, signature?.SignatureName, BillingImage(signature?.SignatureImage));
            }).ToArray();
            var installments = new List<PatientTreatmentInstallmentDto>();
            decimal scheduledBefore = 0, cumulative = 0;
            foreach (var row in metadata?.Installments.OrderBy(i => i.Number) ?? Enumerable.Empty<PatientTreatmentInstallment>())
            {
                var paid = Math.Clamp(amounts.Paid - scheduledBefore, 0, row.Amount);
                var contributing = new List<PatientTreatmentPaymentDto>(); decimal paymentBefore = 0;
                foreach (var payment in paymentDtos)
                {
                    if (payment.EffectiveAmount > 0 && paymentBefore < scheduledBefore + row.Amount && paymentBefore + payment.EffectiveAmount > scheduledBefore)
                        contributing.Add(payment);
                    paymentBefore += payment.EffectiveAmount;
                }
                cumulative += paid;
                installments.Add(new(row.Number, row.Amount, row.DueDate, paid, cumulative,
                    contributing.Select(p => p.Id).ToArray(), contributing.Where(p => p.SignatureName is not null).Select(p => p.SignatureName!).Distinct().ToArray()));
                scheduledBefore += row.Amount;
            }
            var next = installments.FirstOrDefault(i => i.PaidAmount < i.Amount)?.DueDate;
            accountDto = new(account.Id, amounts.Total, amounts.Paid, amounts.Total - amounts.Paid,
                amounts.Paid >= amounts.Total ? "PAID" : amounts.Paid > 0 ? "IN_PROGRESS" : "PENDING", next, installments.ToArray(), paymentDtos);
        }
        return new(plan.Id, plan.Title, plan.Status, episode.Id, episode.Title, doctor.Id, doctor.User.FirstName + " " + doctor.User.LastName,
            doctor.ProfessionalLicense, canEdit, active && own && accountDto is not null && await Can("payments.create"),
            metadata is null ? null : BillingMetadata(metadata, finance), accountDto);
    }

    public async Task<PatientTreatmentBillingMetadata[]> GetPatientTreatmentBillingHistory(Guid patientId, Guid planId)
    {
        var access = await BillingAccess(patientId);
        if (!await BillingPlans(patientId).AnyAsync(p => p.Id == planId)) throw new ApiException(404, "Plan no disponible para este paciente.");
        return (await db.Set<PatientTreatmentBillingVersion>().AsNoTracking().Include(v => v.Installments)
            .Where(v => v.TreatmentPlanId == planId).OrderByDescending(v => v.Revision).ToArrayAsync())
            .Select(v => BillingMetadata(v, access.Finance)).ToArray();
    }

    private async Task<TreatmentPlan> BillingWritePlan(Guid patientId, Guid planId, string permission)
    {
        if (!await Can(permission)) throw new ApiException(403, "No tienes permiso para esta operación.");
        var access = await BillingAccess(patientId);
        var plan = await BillingPlans(patientId).SingleOrDefaultAsync(p => p.Id == planId)
            ?? throw new ApiException(404, "Plan no disponible para este paciente.");
        var encounterScope = await consultationScope.Resolve(patientId, writing: true);
        if (encounterScope is not null && encounterScope.TreatmentEpisodeId != plan.TreatmentEpisodeId)
            throw new ApiException(409, "Selecciona el tratamiento de este plan antes de modificarlo.");
        if (!await db.Set<TreatmentEpisode>().AnyAsync(e => e.Id == plan.TreatmentEpisodeId && e.PrimaryDoctorProfileId == access.Doctor))
            throw new ApiException(403, "Solo el profesional responsable puede modificar este plan.");
        if (!await db.PatientProfiles.AnyAsync(p => p.Id == patientId && p.IsActive && p.User.IsActive))
            throw new ApiException(409, "El paciente está inactivo.");
        return plan;
    }

    public async Task<PatientTreatmentBillingPlan> SavePatientTreatmentBilling(Guid patientId, Guid planId, PatientTreatmentBillingInput input)
    {
        if (input.Installments is null || input.Installments.Length > 240 || input.Installments.Any(i => i is null))
            throw new ApiException(400, "Calendario de cuotas inválido.");
        var image = ImplantSignatureImage(input.SignatureImageData);
        var signer = Optional(input.SignatureName);
        if (image is not null && signer is null) throw new ApiException(400, "Registra el nombre de quien firma.");
        if (input.PlanDate > LocalBirthDateAttribute.Today) throw new ApiException(400, "La fecha del plan no puede ser futura.");
        var ordered = input.Installments.OrderBy(i => i.Number).ToArray();
        for (var index = 0; index < ordered.Length; index++)
        {
            var row = ordered[index];
            if (row.Number != index + 1 || row.Amount <= 0 || row.Amount > 9999999999.99m || decimal.Round(row.Amount, 2) != row.Amount
                || row.DueDate == DateOnly.MinValue || index > 0 && row.DueDate < ordered[index - 1].DueDate)
                throw new ApiException(400, "Las cuotas requieren numeración consecutiva, fechas ordenadas e importes positivos con dos decimales.");
        }
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(820030)");
        var plan = await BillingWritePlan(patientId, planId, "treatments.update");
        var latest = await db.Set<PatientTreatmentBillingVersion>().AsNoTracking().Include(v => v.Installments).Where(v => v.TreatmentPlanId == planId)
            .OrderByDescending(v => v.Revision).FirstOrDefaultAsync();
        if (input.ExpectedRevision != latest?.Revision) throw new ApiException(409, "El plan cambió. Recarga antes de guardar; tus cambios se conservan.");
        var access = await BillingAccess(patientId);
        if (!access.Finance)
        {
            if (ordered.Length != 0) throw new ApiException(403, "No tienes permiso para consultar ni modificar cuotas.");
            ordered = latest?.Installments.OrderBy(i => i.Number).Select(i => new PatientTreatmentInstallmentInput(i.Number, i.Amount, i.DueDate)).ToArray() ?? [];
        }
        else if (ordered.Length != 0)
        {
            var account = await db.Set<TreatmentFinancialAccount>().AsNoTracking().SingleOrDefaultAsync(a => a.TreatmentPlanId == planId)
                ?? throw new ApiException(409, "Acepta el plan desde Consulta actual antes de registrar cuotas.");
            var amounts = await FinancialLedger.Amounts(db).SingleAsync(a => a.Id == account.Id);
            if (ordered.Sum(i => i.Amount) != amounts.Total) throw new ApiException(400, "La suma de las cuotas debe coincidir con el total vigente de la cuenta.");
        }
        var scope = await consultationScope.Resolve(patientId, writing: true);
        var version = new PatientTreatmentBillingVersion { ClinicalEncounterId = scope?.Id, TreatmentPlanId = planId, Revision = (latest?.Revision ?? 0) + 1,
            PreviousVersionId = latest?.Id, PlanDate = input.PlanDate, Diagnosis = Optional(input.Diagnosis), Extractions = input.Extractions,
            Description = Optional(input.Description), SignatureName = signer, SignatureImage = image, UpdatedByUserId = Actor,
            Installments = ordered.Select(i => new PatientTreatmentInstallment { Number = i.Number, Amount = i.Amount, DueDate = i.DueDate }).ToList() };
        db.Add(version); support.Audit("patient_treatment_billing_saved", "PatientTreatmentBillingVersion", version.Id, Actor, metadata: new { TreatmentPlanId = planId, version.Revision });
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return await BillingPlanDto(patientId, plan, access.Doctor, access.Finance);
    }

    public async Task<PatientTreatmentPaymentResult> PayPatientTreatmentBilling(Guid patientId, Guid planId, PatientTreatmentPaymentInput input)
    {
        var image = ImplantSignatureImage(input.SignatureImageData); var signer = Optional(input.SignatureName);
        if (image is not null && signer is null) throw new ApiException(400, "Registra el nombre de quien firma.");
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(820030)");
        var plan = await BillingWritePlan(patientId, planId, "payments.create");
        var access = await BillingAccess(patientId);
        if (!access.Finance) throw new ApiException(403, "No tienes acceso financiero directo a este paciente.");
        var account = await db.Set<TreatmentFinancialAccount>().AsNoTracking().SingleOrDefaultAsync(a => a.TreatmentPlanId == planId)
            ?? throw new ApiException(409, "Primero acepta el plan desde Consulta actual para habilitar los pagos.");
        var previous = await db.Set<TreatmentPayment>().AsNoTracking().SingleOrDefaultAsync(p => p.FinancialAccountId == account.Id && p.IdempotencyKey == input.IdempotencyKey);
        if (previous is not null)
        {
            var signature = await db.Set<TreatmentPaymentSignature>().AsNoTracking().SingleOrDefaultAsync(s => s.TreatmentPaymentId == previous.Id);
            if (signature?.SignatureName != signer || !(signature?.SignatureImage ?? []).SequenceEqual(image ?? []))
                throw new ApiException(409, "La clave ya pertenece a un pago con otra firma.");
        }
        await payments.Record(planId, new PaymentInput(input.IdempotencyKey, input.Amount, input.PaymentMethod, input.Reference, input.Notes));
        await db.SaveChangesAsync();
        var saved = await db.Set<TreatmentPayment>().AsNoTracking().SingleAsync(p => p.FinancialAccountId == account.Id && p.IdempotencyKey == input.IdempotencyKey);
        if (previous is null && (signer is not null || image is not null))
        {
            var signature = new TreatmentPaymentSignature { TreatmentPaymentId = saved.Id, SignatureName = signer, SignatureImage = image };
            db.Add(signature); support.Audit("payment_signature_recorded", "TreatmentPaymentSignature", signature.Id, Actor, metadata: new { PaymentId = saved.Id });
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        var result = await BillingPlanDto(patientId, plan, access.Doctor, true);
        return new(result, result.Finance!.Payments.Single(p => p.Id == saved.Id));
    }
}
