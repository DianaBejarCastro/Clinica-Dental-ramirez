
using System.ComponentModel.DataAnnotations;
using ClinicaRamirez.Api.Application.ClinicalCare;
using ClinicaRamirez.Api.Application.DentalCharting;
using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.Identity;
using ClinicaRamirez.Api.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Application.Cashier;

public sealed record OpenChargeInput(
    Guid PatientId,
    Guid IdempotencyKey,
    [Required, MaxLength(200)] string Concept,
    decimal Total,
    decimal Amount,
    [MaxLength(200)] string? PaymentMethod
);

public sealed record CorrectChargeInput(
    Guid IdempotencyKey,
    Guid? PaymentId,
    decimal PreviousAmount,
    decimal CorrectedAmount,
    [Required, MaxLength(2000)] string Reason,
    [Required, MaxLength(128)] string Password
);

public sealed class ChargeRow
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string Patient { get; set; } = "";
    public string Concept { get; set; } = "";
    public decimal Total { get; set; }
    public decimal Paid { get; set; }
    public decimal Balance { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Recorder { get; set; } = "";
}

public sealed record ChargePayment(
    Guid Id,
    decimal OriginalAmount,
    decimal EffectiveAmount,
    DateTime PaidAt,
    string? Method,
    string Recorder
);

public sealed record ChargeCorrection(
    Guid Id,
    Guid? PaymentId,
    decimal PreviousAmount,
    decimal CorrectedAmount,
    string Reason,
    DateTime At,
    string Doctor
);

public sealed record ChargeDetail(
    ChargeRow Charge,
    ChargePayment[] Payments,
    ChargeCorrection[] Corrections
);

public sealed class ChargeService(
    AppDbContext db,
    IdentitySupport support,
    ChartingAccess access,
    FinancialPayments payments,
    IPasswordHasher<User> hasher)
{
    private Guid Actor =>
        support.Actor
        ?? throw new ApiException(401, "Inicia sesión.");

    private async Task<Guid> Clinic()
    {
        var clinics = await db.Clinics
            .Select(x => x.Id)
            .Take(2)
            .ToArrayAsync();

        if (clinics.Length != 1)
        {
            throw new ApiException(
                403,
                "Se requiere un contexto de clínica inequívoco.");
        }

        return clinics[0];
    }

    private async Task Cashier()
    {
        var authorized = await db.UserRoles.AnyAsync(x =>
            x.UserId == Actor &&
            x.User.IsActive &&
            x.Role.IsActive &&
            (
                x.Role.Code == "CASHIER" ||
                x.Role.Code == "ADMINISTRATOR" ||
                x.Role.Code == "SECRETARY"
            ));

        if (!authorized)
        {
            throw new ApiException(
                403,
                "Acceso de caja requerido.");
        }
    }

    private static void Money(decimal value)
    {
        if (value < 0 ||
            value > 9999999999.99m ||
            decimal.Round(value, 2) != value)
        {
            throw new ApiException(
                400,
                "Importe inválido; usa hasta dos decimales.");
        }
    }

    private IQueryable<ChargeRow> Rows() =>
        from a in db.Set<TreatmentFinancialAccount>().AsNoTracking()

        join p0 in db.Set<TreatmentPlan>()
            on a.TreatmentPlanId equals p0.Id into plans
        from p in plans.DefaultIfEmpty()

        join e0 in db.Set<TreatmentEpisode>()
            on p.TreatmentEpisodeId equals e0.Id into episodes
        from e in episodes.DefaultIfEmpty()

        join patient in db.PatientProfiles
            on (a.PatientProfileId ?? e.PatientProfileId)
            equals patient.Id

        join totals in FinancialLedger.Amounts(db)
            on a.Id equals totals.Id

        select new ChargeRow
        {
            Id = a.Id,
            PatientId = patient.Id,
            Patient = patient.User.FirstName + " " +
                      patient.User.LastName,
            Concept = a.Concept ?? p.Title,
            Total = totals.Total,
            Paid = totals.Paid,
            Balance = totals.Total - totals.Paid,
            CreatedAt = a.CreatedAt,
            Recorder = db.Users
                .Where(u => u.Id == a.RecordedByUserId)
                .Select(u => u.FirstName + " " + u.LastName)
                .FirstOrDefault() ?? "Plan aceptado"
        };

    // SEGURIDAD:
    // La historia clínica compartida no concede automáticamente
    // acceso a los cobros de todos los pacientes.
    //
    // Para consultar o corregir un cobro, el doctor debe:
    // 1. Tener acceso autorizado al paciente.
    // 2. Pertenecer a una sucursal activa de la clínica.
    // 3. Tener una cita registrada con ese paciente.
    //
    // Para caja se conserva la verificación de roles existente.

    private async Task Scope(Guid patient, bool doctor)
    {
        var clinic = await Clinic();

        if (!doctor)
        {
            await Cashier();
            return;
        }

        var doctorId = await access.Patient(patient);

        var belongsToClinic = await db.DoctorCenters.AnyAsync(x =>
            x.DoctorId == doctorId &&
            x.IsActive &&
            x.Center.IsActive &&
            x.Center.ClinicId == clinic);

        var hasPatientRelationship = await db.Appointments.AnyAsync(x =>
            x.PatientId == patient &&
            x.DoctorId == doctorId);

        if (!belongsToClinic || !hasPatientRelationship)
        {
            throw new ApiException(
                404,
                "Cuenta no disponible.");
        }
    }

    public async Task<ChargeRow[]> List(
        Guid? patient,
        string? q,
        bool doctor,
        int page)
    {
        if (page < 1 || page > 100000 || q?.Length > 200)
        {
            throw new ApiException(
                400,
                "Búsqueda inválida.");
        }

        var clinic = await Clinic();
        var query = Rows();

        if (doctor)
        {
            var doctorId = await access.Doctor();

            var belongsToClinic = await db.DoctorCenters.AnyAsync(x =>
                x.DoctorId == doctorId &&
                x.IsActive &&
                x.Center.IsActive &&
                x.Center.ClinicId == clinic);

            if (!belongsToClinic)
            {
                throw new ApiException(
                    403,
                    "Sucursal profesional no disponible.");
            }

            query = query.Where(r =>
                db.Appointments.Any(a =>
                    a.PatientId == r.PatientId &&
                    a.DoctorId == doctorId));
        }
        else
        {
            await Cashier();
        }

        if (patient.HasValue)
        {
            query = query.Where(x => x.PatientId == patient.Value);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();

            query = query.Where(x =>
                x.Patient.ToLower().Contains(term) ||
                x.Concept.ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * 20)
            .Take(20)
            .ToArrayAsync();
    }

    public async Task<ChargeDetail> Detail(
        Guid id,
        bool doctor)
    {
        var row = await Rows()
            .SingleOrDefaultAsync(x => x.Id == id)
            ?? throw new ApiException(
                404,
                "Cuenta no disponible.");

        await Scope(row.PatientId, doctor);

        var entries = await (
            from p in db.Set<TreatmentPayment>().AsNoTracking()

            join u in db.Users
                on p.RecordedByUserId equals u.Id

            where p.FinancialAccountId == id

            orderby p.PaidAt

            select new ChargePayment(
                p.Id,
                p.Amount,
                p.Amount + (
                    db.Set<FinancialCorrection>()
                        .Where(c => c.TreatmentPaymentId == p.Id)
                        .Sum(c => (decimal?)(
                            c.CorrectedAmount -
                            c.PreviousAmount
                        )) ?? 0m
                ),
                p.PaidAt,
                p.PaymentMethod,
                u.FirstName + " " + u.LastName
            )
        ).ToArrayAsync();

        var corrections = await (
            from c in db.Set<FinancialCorrection>().AsNoTracking()

            join d in db.DoctorProfiles
                on c.DoctorProfileId equals d.Id

            where c.FinancialAccountId == id

            orderby c.CreatedAt

            select new ChargeCorrection(
                c.Id,
                c.TreatmentPaymentId,
                c.PreviousAmount,
                c.CorrectedAmount,
                c.Reason,
                c.CreatedAt,
                d.User.FirstName + " " + d.User.LastName
            )
        ).ToArrayAsync();

        return new ChargeDetail(
            row,
            entries,
            corrections);
    }

    public async Task<Guid> Open(OpenChargeInput input)
    {
        await Cashier();

        var clinic = await Clinic();

        Money(input.Total);
        Money(input.Amount);

        if (input.Total <= 0 ||
            input.Amount > input.Total ||
            input.IdempotencyKey == Guid.Empty ||
            string.IsNullOrWhiteSpace(input.Concept))
        {
            throw new ApiException(
                400,
                "Revisa concepto e importes.");
        }

        if (input.Amount > 0 &&
            string.IsNullOrWhiteSpace(input.PaymentMethod))
        {
            throw new ApiException(
                400,
                "Selecciona método de pago.");
        }

        var patientExists = await db.PatientProfiles.AnyAsync(x =>
            x.Id == input.PatientId &&
            x.IsActive &&
            x.User.IsActive);

        if (!patientExists)
        {
            throw new ApiException(
                404,
                "Paciente no disponible.");
        }

        await using var tx =
            await db.Database.BeginTransactionAsync();

        await db.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(820030)");

        var existing = await db.Set<TreatmentFinancialAccount>()
            .SingleOrDefaultAsync(x =>
                x.RecordedByUserId == Actor &&
                x.IdempotencyKey == input.IdempotencyKey);

        if (existing != null)
        {
            var first = await db.Set<TreatmentPayment>()
                .SingleOrDefaultAsync(x =>
                    x.FinancialAccountId == existing.Id &&
                    x.IdempotencyKey == input.IdempotencyKey);

            if (existing.PatientProfileId != input.PatientId ||
                existing.Concept != input.Concept.Trim() ||
                existing.AgreedTotal != input.Total ||
                (first?.Amount ?? 0m) != input.Amount ||
                first?.PaymentMethod != (
                    input.Amount > 0
                        ? input.PaymentMethod
                        : null))
            {
                throw new ApiException(
                    409,
                    "Clave usada con otros datos.");
            }

            return existing.Id;
        }

        var account = new TreatmentFinancialAccount
        {
            PatientProfileId = input.PatientId,
            ClinicId = clinic,
            Concept = input.Concept.Trim(),
            AgreedTotal = input.Total,
            RecordedByUserId = Actor,
            IdempotencyKey = input.IdempotencyKey
        };

        db.Add(account);
        await db.SaveChangesAsync();

        if (input.Amount > 0)
        {
            await payments.RecordAccount(
                account,
                new(
                    input.IdempotencyKey,
                    input.Amount,
                    input.PaymentMethod,
                    null,
                    null
                ));
        }

        support.Audit(
            "charge_opened",
            "TreatmentFinancialAccount",
            account.Id);

        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return account.Id;
    }

    public async Task Pay(
        Guid id,
        ClinicaRamirez.Api.DTOs.ClinicalCare.PaymentInput input)
    {
        // Únicamente personal autorizado de caja.
        await Detail(id, false);

        await using var tx =
            await db.Database.BeginTransactionAsync();

        await db.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(820030)");

        var account = await db.Set<TreatmentFinancialAccount>()
            .SingleAsync(x => x.Id == id);

        await payments.RecordAccount(account, input);

        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task Correct(
        Guid id,
        CorrectChargeInput input)
    {
        // Comprueba que el doctor pueda acceder
        // al cobro de ese paciente.
        var detail = await Detail(id, true);
        var doctor = await access.Doctor();

        Money(input.PreviousAmount);
        Money(input.CorrectedAmount);

        if (input.IdempotencyKey == Guid.Empty ||
            string.IsNullOrWhiteSpace(input.Reason))
        {
            throw new ApiException(
                400,
                "Indica un motivo de corrección.");
        }

        await using var tx =
            await db.Database.BeginTransactionAsync();

        await db.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(820030)");

        // Revalidación de contraseña por cada operación.
        await support.LockSessions(Actor);

        var since = DateTime.UtcNow.AddMinutes(-15);

        var failedAttempts = await db.AuditLogs.CountAsync(x =>
            x.UserId == Actor &&
            x.Action == "financial_reauth_failed" &&
            x.CreatedAt >= since);

        if (failedAttempts >= 5)
        {
            throw new ApiException(
                429,
                "Demasiados intentos. Espera 15 minutos.");
        }

        var user = await db.Users
            .SingleAsync(x => x.Id == Actor);

        var validPassword =
            user.IsActive &&
            user.CanLogin &&
            user.PasswordHash != null &&
            hasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                input.Password
            ) != PasswordVerificationResult.Failed;

        if (!validPassword)
        {
            support.Audit(
                "financial_reauth_failed",
                "User",
                Actor);

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            throw new ApiException(
                403,
                "No se pudo verificar la contraseña.");
        }

        var old = await db.Set<FinancialCorrection>()
            .SingleOrDefaultAsync(x =>
                x.DoctorProfileId == doctor &&
                x.IdempotencyKey == input.IdempotencyKey);

        if (old != null)
        {
            if (old.FinancialAccountId != id ||
                old.TreatmentPaymentId != input.PaymentId ||
                old.PreviousAmount != input.PreviousAmount ||
                old.CorrectedAmount != input.CorrectedAmount ||
                old.Reason != input.Reason.Trim())
            {
                throw new ApiException(
                    409,
                    "Clave utilizada con otros datos.");
            }

            return;
        }

        // Se relee el estado dentro de la transacción.
        detail = await Detail(id, true);

        decimal? current = input.PaymentId.HasValue
            ? detail.Payments
                .SingleOrDefault(x => x.Id == input.PaymentId.Value)
                ?.EffectiveAmount
            : detail.Charge.Total;

        if (current == null ||
            current.Value != input.PreviousAmount)
        {
            throw new ApiException(
                409,
                "Los importes cambiaron; vuelve a cargar.");
        }

        var total = input.PaymentId.HasValue
            ? detail.Charge.Total
            : input.CorrectedAmount;

        var paid = input.PaymentId.HasValue
            ? detail.Charge.Paid -
              current.Value +
              input.CorrectedAmount
            : detail.Charge.Paid;

        if (paid < 0 || paid > total)
        {
            throw new ApiException(
                409,
                "La corrección dejaría un saldo inconsistente.");
        }

        // Se agrega una corrección auditable.
        // NO se sobrescribe el pago original.
        var correction = new FinancialCorrection
        {
            FinancialAccountId = id,
            TreatmentPaymentId = input.PaymentId,
            DoctorProfileId = doctor,
            IdempotencyKey = input.IdempotencyKey,
            PreviousAmount = current.Value,
            CorrectedAmount = input.CorrectedAmount,
            Reason = input.Reason.Trim()
        };

        db.Add(correction);

        support.Audit(
            "financial_correction_recorded",
            "FinancialCorrection",
            correction.Id);

        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
