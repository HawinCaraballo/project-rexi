using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Rexi.Domain.Residential;
using Rexi.Infrastructure.Identity;

namespace Rexi.Infrastructure.Persistence;

/// <summary>
/// Un esquema de PostgreSQL por módulo (docs/architecture/database.md): `identity` y `residential` por ahora;
/// los demás (people, finance, security, facilities, communication…) llegan con su módulo.
/// Los módulos no se enlazan con llaves foráneas entre esquemas (por ejemplo, residential guarda el id del usuario sin FK a identity).
/// Tablas y columnas en snake_case.
/// </summary>
public sealed class RexiDbContext(DbContextOptions<RexiDbContext> options)
    : IdentityDbContext<AppUser, AppRole, Guid>(options)
{
    public const string IdentitySchema = "identity";
    public const string ResidentialSchema = "residential";
    public const string FinanceSchema = "finance";
    public const string ParcelsSchema = "parcels";
    public const string BookingsSchema = "bookings";
    public const string AnnouncementsSchema = "announcements";
    public const string PqrsSchema = "pqrs";
    public const string FinesSchema = "fines";
    public const string ExpensesSchema = "expenses";
    public const string SurveysSchema = "surveys";
    public const string MaintenanceSchema = "maintenance";
    public const string NotificationsSchema = "notifications";
    public const string IncidentsSchema = "incidents";
    public const string KnowledgeSchema = "knowledge";
    /// <summary>Tamaño de los vectores del bot. Cambiarlo exige una migración.</summary>
    public const int EmbeddingSize = 768;
    public const string EmbeddingColumn = "Embedding";
    public const string RulesSchema = "rules";
    public const string VehiclesSchema = "vehicles";
    public const string VisitorsSchema = "visitors";
    public const string GateSchema = "gate";

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Complex> Complexes => Set<Complex>();
    public DbSet<ComplexManager> ComplexManagers => Set<ComplexManager>();
    public DbSet<StaffProfile> StaffProfiles => Set<StaffProfile>();
    public DbSet<UnitResident> UnitResidents => Set<UnitResident>();
    public DbSet<Resident> Residents => Set<Resident>();
    public DbSet<HouseholdMember> HouseholdMembers => Set<HouseholdMember>();
    public DbSet<Tower> Towers => Set<Tower>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<StructureImport> StructureImports => Set<StructureImport>();
    public DbSet<Rexi.Domain.Finance.Fee> Fees => Set<Rexi.Domain.Finance.Fee>();
    public DbSet<Rexi.Domain.Finance.ExtraordinaryCharge> ExtraordinaryCharges => Set<Rexi.Domain.Finance.ExtraordinaryCharge>();
    public DbSet<Rexi.Domain.Finance.ExtraordinaryChargeShare> ExtraordinaryChargeShares => Set<Rexi.Domain.Finance.ExtraordinaryChargeShare>();
    public DbSet<Rexi.Domain.Parcels.Parcel> Parcels => Set<Rexi.Domain.Parcels.Parcel>();
    public DbSet<Rexi.Domain.Parcels.ParcelDelivery> ParcelDeliveries => Set<Rexi.Domain.Parcels.ParcelDelivery>();
    public DbSet<Rexi.Domain.Parcels.ParcelPickupCode> ParcelPickupCodes => Set<Rexi.Domain.Parcels.ParcelPickupCode>();
    public DbSet<Rexi.Domain.Bookings.BookingZone> BookingZones => Set<Rexi.Domain.Bookings.BookingZone>();
    public DbSet<Rexi.Domain.Bookings.ZoneClosure> ZoneClosures => Set<Rexi.Domain.Bookings.ZoneClosure>();
    public DbSet<Rexi.Domain.Bookings.Booking> Bookings => Set<Rexi.Domain.Bookings.Booking>();
    public DbSet<Rexi.Domain.Announcements.Announcement> Announcements => Set<Rexi.Domain.Announcements.Announcement>();
    public DbSet<Rexi.Domain.Announcements.AnnouncementRead> AnnouncementReads => Set<Rexi.Domain.Announcements.AnnouncementRead>();
    public DbSet<Rexi.Domain.Fines.Fine> Fines => Set<Rexi.Domain.Fines.Fine>();
    public DbSet<Rexi.Domain.Fines.FineEvent> FineEvents => Set<Rexi.Domain.Fines.FineEvent>();
    public DbSet<Rexi.Domain.Surveys.Survey> Surveys => Set<Rexi.Domain.Surveys.Survey>();
    public DbSet<Rexi.Domain.Surveys.SurveyOption> SurveyOptions => Set<Rexi.Domain.Surveys.SurveyOption>();
    public DbSet<Rexi.Domain.Surveys.SurveyVote> SurveyVotes => Set<Rexi.Domain.Surveys.SurveyVote>();
    public DbSet<Rexi.Domain.Maintenance.Ticket> Tickets => Set<Rexi.Domain.Maintenance.Ticket>();
    public DbSet<Rexi.Domain.Maintenance.TicketEvent> TicketEvents => Set<Rexi.Domain.Maintenance.TicketEvent>();
    public DbSet<Rexi.Domain.Maintenance.MaintenanceProvider> MaintenanceProviders => Set<Rexi.Domain.Maintenance.MaintenanceProvider>();
    public DbSet<Rexi.Domain.Maintenance.PreventiveTask> PreventiveTasks => Set<Rexi.Domain.Maintenance.PreventiveTask>();
    public DbSet<Rexi.Domain.Knowledge.KnowledgeDocument> KnowledgeDocuments => Set<Rexi.Domain.Knowledge.KnowledgeDocument>();
    public DbSet<Rexi.Domain.Knowledge.DocumentVersion> DocumentVersions => Set<Rexi.Domain.Knowledge.DocumentVersion>();
    public DbSet<Rexi.Domain.Knowledge.DocumentChunk> DocumentChunks => Set<Rexi.Domain.Knowledge.DocumentChunk>();
    public DbSet<Rexi.Domain.Knowledge.UnansweredQuestion> UnansweredQuestions => Set<Rexi.Domain.Knowledge.UnansweredQuestion>();
    public DbSet<Rexi.Domain.Knowledge.AssistantUsage> AssistantUsages => Set<Rexi.Domain.Knowledge.AssistantUsage>();
    public DbSet<Rexi.Domain.Incidents.Incident> Incidents => Set<Rexi.Domain.Incidents.Incident>();
    public DbSet<Rexi.Domain.Incidents.IncidentEvent> IncidentEvents => Set<Rexi.Domain.Incidents.IncidentEvent>();
    public DbSet<Rexi.Domain.Notifications.Notification> Notifications => Set<Rexi.Domain.Notifications.Notification>();
    public DbSet<Rexi.Domain.Notifications.NotificationPreference> NotificationPreferences => Set<Rexi.Domain.Notifications.NotificationPreference>();
    public DbSet<Rexi.Domain.Notifications.NotificationDelivery> NotificationDeliveries => Set<Rexi.Domain.Notifications.NotificationDelivery>();
    public DbSet<Rexi.Domain.Notifications.PushDevice> PushDevices => Set<Rexi.Domain.Notifications.PushDevice>();
    public DbSet<Rexi.Domain.Expenses.ExpenseCategory> ExpenseCategories => Set<Rexi.Domain.Expenses.ExpenseCategory>();
    public DbSet<Rexi.Domain.Expenses.Expense> Expenses => Set<Rexi.Domain.Expenses.Expense>();
    public DbSet<Rexi.Domain.Expenses.ExpenseEvent> ExpenseEvents => Set<Rexi.Domain.Expenses.ExpenseEvent>();
    public DbSet<Rexi.Domain.Expenses.BudgetLine> BudgetLines => Set<Rexi.Domain.Expenses.BudgetLine>();
    public DbSet<Rexi.Domain.Expenses.ReserveFundSetting> ReserveFundSettings => Set<Rexi.Domain.Expenses.ReserveFundSetting>();
    public DbSet<Rexi.Domain.Pqrs.PqrsCase> PqrsCases => Set<Rexi.Domain.Pqrs.PqrsCase>();
    public DbSet<Rexi.Domain.Rules.ComplexRuleSetting> RuleSettings => Set<Rexi.Domain.Rules.ComplexRuleSetting>();
    public DbSet<Rexi.Domain.Rules.RuleChange> RuleChanges => Set<Rexi.Domain.Rules.RuleChange>();
    public DbSet<Rexi.Domain.Rules.ArrearsNotice> ArrearsNotices => Set<Rexi.Domain.Rules.ArrearsNotice>();
    public DbSet<Rexi.Domain.Pqrs.PqrsEvent> PqrsEvents => Set<Rexi.Domain.Pqrs.PqrsEvent>();
    public DbSet<Rexi.Domain.Finance.LateInterestSetting> LateInterestSettings => Set<Rexi.Domain.Finance.LateInterestSetting>();
    public DbSet<Rexi.Domain.Finance.LateInterestLine> LateInterestLines => Set<Rexi.Domain.Finance.LateInterestLine>();
    public DbSet<Rexi.Domain.Finance.PaymentReminder> PaymentReminders => Set<Rexi.Domain.Finance.PaymentReminder>();
    public DbSet<Rexi.Domain.Finance.PaymentIntent> PaymentIntents => Set<Rexi.Domain.Finance.PaymentIntent>();
    public DbSet<Rexi.Domain.Finance.Payment> Payments => Set<Rexi.Domain.Finance.Payment>();
    public DbSet<Rexi.Domain.Vehicles.Vehicle> Vehicles => Set<Rexi.Domain.Vehicles.Vehicle>();
    public DbSet<Rexi.Domain.Visitors.Visit> Visits => Set<Rexi.Domain.Visitors.Visit>();
    public DbSet<Rexi.Domain.Gate.GateEvent> GateEvents => Set<Rexi.Domain.Gate.GateEvent>();
    public DbSet<Rexi.Domain.Gate.GateShift> GateShifts => Set<Rexi.Domain.Gate.GateShift>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasPostgresExtension("vector");

        builder.Entity<AppUser>(b =>
        {
            b.ToTable("users", IdentitySchema);
            b.Property(u => u.FullName).HasMaxLength(200).IsRequired();
        });
        builder.Entity<AppRole>().ToTable("roles", IdentitySchema);
        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles", IdentitySchema);
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims", IdentitySchema);
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins", IdentitySchema);
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens", IdentitySchema);
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims", IdentitySchema);

        builder.Entity<RefreshToken>(b =>
        {
            b.ToTable("refresh_tokens", IdentitySchema);
            b.HasKey(t => t.Id);
            b.Property(t => t.TokenHash).HasMaxLength(128).IsRequired();
            b.Property(t => t.ReplacedByHash).HasMaxLength(128);
            b.HasIndex(t => t.TokenHash).IsUnique();
            b.HasIndex(t => t.UserId);
            b.HasOne<AppUser>().WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        ConfigureResidential(builder);
    }

    private static void ConfigureResidential(ModelBuilder builder)
    {
        builder.Entity<Complex>(b =>
        {
            b.ToTable("complexes", ResidentialSchema);
            b.HasKey(c => c.Id);
            b.Property(c => c.Name).HasMaxLength(200).IsRequired();
            b.Property(c => c.Nit).HasMaxLength(20).IsRequired();
            b.Property(c => c.Address).HasMaxLength(300).IsRequired();
            b.Property(c => c.City).HasMaxLength(100).IsRequired();
            b.Property(c => c.FeeMethod).HasConversion<string>().HasMaxLength(20);
            b.Property(c => c.AnnualBudget).HasPrecision(18, 2);
            b.Property(c => c.FixedMonthlyFee).HasPrecision(18, 2);
            b.Ignore(c => c.IsFeeValueMissing);
            b.ToTable(t => t.HasCheckConstraint("ck_complexes_payment_deadline_day", "payment_deadline_day BETWEEN 1 AND 28"));
        });

        builder.Entity<ComplexManager>(b =>
        {
            b.ToTable("complex_managers", ResidentialSchema);
            b.HasKey(m => new { m.ComplexId, m.UserId });
            b.HasIndex(m => m.UserId);
            b.HasQueryFilter(m => m.DeactivatedAt == null);
            b.HasOne<Complex>().WithMany().HasForeignKey(m => m.ComplexId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<StaffProfile>(b =>
        {
            b.ToTable("staff_profiles", ResidentialSchema);
            b.HasKey(s => s.UserId);
            b.HasIndex(s => s.ComplexId);
            b.HasIndex(s => s.Username).IsUnique();
            b.Property(s => s.Document).HasMaxLength(30);
            b.Property(s => s.Phone).HasMaxLength(30);
            b.Property(s => s.SecurityCompany).HasMaxLength(120);
            b.Property(s => s.Username).HasMaxLength(140);
            b.HasOne<Complex>().WithMany().HasForeignKey(s => s.ComplexId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Resident>(b =>
        {
            b.ToTable("residents", ResidentialSchema);
            b.HasKey(r => r.Id);
            b.HasIndex(r => new { r.ComplexId, r.UnitId });
            b.HasIndex(r => new { r.ComplexId, r.Email });
            b.HasIndex(r => r.InviteTokenHash);
            b.HasIndex(r => new { r.ComplexId, r.RequestId });
            b.Property(r => r.Relation).HasConversion<string>().HasMaxLength(10);
            b.Property(r => r.Account).HasConversion<string>().HasMaxLength(12);
            b.Property(r => r.NoAccountReason).HasConversion<string>().HasMaxLength(20);
            b.Property(r => r.FullName).HasMaxLength(120).IsRequired();
            b.Property(r => r.Document).HasMaxLength(30).IsRequired();
            b.Property(r => r.Phone).HasMaxLength(30).IsRequired();
            b.Property(r => r.Email).HasMaxLength(254);
            b.Property(r => r.InviteTokenHash).HasMaxLength(64);
            b.HasOne<Unit>().WithMany().HasForeignKey(r => r.UnitId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<HouseholdMember>(b =>
        {
            b.ToTable("household_members", ResidentialSchema);
            b.HasKey(m => m.Id);
            b.HasIndex(m => new { m.UnitId, m.RemovedAt });
            b.HasIndex(m => new { m.ComplexId, m.Document });
            b.Property(m => m.FullName).HasMaxLength(120).IsRequired();
            b.Property(m => m.Document).HasMaxLength(30).IsRequired();
            b.HasOne<Unit>().WithMany().HasForeignKey(m => m.UnitId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<UnitResident>(b =>
        {
            b.ToTable("unit_residents", ResidentialSchema);
            b.HasKey(r => new { r.UnitId, r.UserId });
            b.HasIndex(r => r.UserId);
            b.Property(r => r.Relation).HasConversion<string>().HasMaxLength(10);
            b.HasOne<Unit>().WithMany().HasForeignKey(r => r.UnitId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Tower>(b =>
        {
            b.ToTable("towers", ResidentialSchema);
            b.HasKey(t => t.Id);
            b.Property(t => t.Name).HasMaxLength(100).IsRequired();
            b.HasIndex(t => new { t.ComplexId, t.Name }).IsUnique();
            b.HasOne<Complex>().WithMany().HasForeignKey(t => t.ComplexId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Unit>(b =>
        {
            b.ToTable("units", ResidentialSchema);
            b.HasKey(u => u.Id);
            b.Property(u => u.Number).HasMaxLength(20).IsRequired();
            b.Property(u => u.AreaSqm).HasPrecision(8, 2);
            // Porcentaje con 6 decimales: 2,812500 %. La suma del conjunto se compara con 99,99–100,01.
            b.Property(u => u.Coefficient).HasPrecision(9, 6);
            b.Property(u => u.ParkingCoefficient).HasPrecision(9, 6);
            b.Property(u => u.StorageCoefficient).HasPrecision(9, 6);
            b.Property(u => u.ParkingSlots).HasColumnType("text[]");
            b.Property(u => u.Storage).HasMaxLength(20);
            b.Ignore(u => u.TotalCoefficient);
            // Torre + número es la llave de la re-importación: nunca se duplica.
            b.HasIndex(u => new { u.TowerId, u.Number }).IsUnique();
            b.HasIndex(u => u.ComplexId);
            b.HasIndex(u => u.ParkingSlots).HasMethod("gin");
            b.HasOne<Tower>().WithMany().HasForeignKey(u => u.TowerId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Complex>().WithMany().HasForeignKey(u => u.ComplexId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Rexi.Domain.Finance.Payment>(b =>
        {
            b.ToTable("payments", FinanceSchema);
            b.HasKey(p => p.Id);
            b.Property(p => p.Amount).HasPrecision(14, 0);
            b.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(p => p.Origin).HasConversion<string>().HasMaxLength(20);
            b.Property(p => p.ReportedByName).HasMaxLength(150);
            b.Property(p => p.ReceiptKey).HasMaxLength(300);
            b.Property(p => p.ReceiptFileName).HasMaxLength(200);
            b.Property(p => p.ReceiptContentType).HasMaxLength(100);
            b.Property(p => p.RejectionReason).HasMaxLength(200);
            b.Property(p => p.Method).HasConversion<string>().HasMaxLength(20);
            b.Property(p => p.Reference).HasMaxLength(60);
            b.Property(p => p.VoidReason).HasMaxLength(200);
            b.Ignore(p => p.ReceiptCode);
            // Un consecutivo por conjunto: dos pagos aplicados a la vez no comparten número (el segundo falla y se reintenta).
            b.HasIndex(p => new { p.ComplexId, p.ReceiptNumber }).IsUnique().HasFilter("receipt_number IS NOT NULL");
            b.HasOne<Unit>().WithMany().HasForeignKey(p => p.UnitId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(p => new { p.ComplexId, p.Status });
            b.HasIndex(p => p.UnitId);
        });

        builder.Entity<Rexi.Domain.Finance.PaymentIntent>(b =>
        {
            b.ToTable("payment_intents", FinanceSchema);
            b.HasKey(i => i.Id);
            b.Property(i => i.Amount).HasPrecision(14, 0);
            b.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(i => i.PayerName).HasMaxLength(150);
            b.Property(i => i.Provider).HasMaxLength(20);
            b.Property(i => i.Reference).HasMaxLength(60);
            b.Property(i => i.CheckoutUrl).HasMaxLength(2000);
            b.Property(i => i.TransactionId).HasMaxLength(100);
            b.HasIndex(i => i.Reference).IsUnique();
            b.HasIndex(i => new { i.UnitId, i.UserId });
            b.HasIndex(i => i.NextCheckAt).HasFilter("next_check_at IS NOT NULL");
            b.HasOne<Unit>().WithMany().HasForeignKey(i => i.UnitId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Rexi.Domain.Finance.Payment>().WithMany().HasForeignKey(i => i.PaymentId).OnDelete(DeleteBehavior.Restrict);
            // xmin de PostgreSQL: dos confirmaciones del mismo pago al mismo tiempo no lo aplican dos veces.
            b.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
        });

        builder.Entity<Rexi.Domain.Vehicles.Vehicle>(b =>
        {
            b.ToTable("vehicles", VehiclesSchema);
            b.HasKey(v => v.Id);
            b.Property(v => v.Type).HasConversion<string>().HasMaxLength(20);
            b.Property(v => v.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(v => v.Origin).HasConversion<string>().HasMaxLength(20);
            b.Property(v => v.DeactivatedBy).HasConversion<string>().HasMaxLength(20);
            b.Property(v => v.Plate).HasMaxLength(10).IsRequired();
            b.Property(v => v.Brand).HasMaxLength(40).IsRequired();
            b.Property(v => v.Color).HasMaxLength(30).IsRequired();
            b.Property(v => v.RejectionReason).HasMaxLength(200);
            b.Property(v => v.CardKey).HasMaxLength(300);
            b.Property(v => v.CardFileName).HasMaxLength(200);
            b.Property(v => v.CardContentType).HasMaxLength(100);
            // Colección primitiva con cada alerta en texto: así «Con alertas» (cardinality) se traduce a SQL.
            b.PrimitiveCollection(v => v.Alerts).ElementType(e => e.HasConversion<string>());
            b.Ignore(v => v.IsActive);
            b.HasOne<Unit>().WithMany().HasForeignKey(v => v.UnitId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Complex>().WithMany().HasForeignKey(v => v.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(v => new { v.ComplexId, v.Status });
            b.HasIndex(v => new { v.ComplexId, v.Plate });
            b.HasIndex(v => v.UnitId);
        });

        builder.Entity<Rexi.Domain.Gate.GateEvent>(b =>
        {
            b.ToTable("events", GateSchema);
            b.HasKey(e => e.Id);
            b.Property(e => e.Kind).HasConversion<string>().HasMaxLength(20);
            b.Property(e => e.Who).HasMaxLength(120).IsRequired();
            b.Property(e => e.UnitLabel).HasMaxLength(40).IsRequired();
            b.Property(e => e.Note).HasMaxLength(400);
            b.Property(e => e.ReviewReason).HasMaxLength(200);
            b.HasOne<Complex>().WithMany().HasForeignKey(e => e.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(e => new { e.ComplexId, e.At });
            b.HasIndex(e => new { e.ComplexId, e.LocalId }).IsUnique().HasFilter("local_id IS NOT NULL");
            b.HasIndex(e => e.VisitId);
            b.HasIndex(e => e.VehicleId);
        });
        builder.Entity<Rexi.Domain.Gate.GateShift>(b =>
        {
            b.ToTable("shifts", GateSchema);
            b.HasKey(s => s.Id);
            b.Ignore(s => s.Limit);
            b.Property(s => s.DeviceId).HasMaxLength(64).IsRequired();
            b.Property(s => s.Closure).HasConversion<string>().HasMaxLength(20);
            b.HasOne<Complex>().WithMany().HasForeignKey(s => s.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(s => new { s.ComplexId, s.OpenedAt });
            b.HasIndex(s => s.GuardUserId).IsUnique().HasFilter("closed_at IS NULL");
            b.HasIndex(s => new { s.ComplexId, s.DeviceId }).IsUnique().HasFilter("closed_at IS NULL");
        });

        builder.Entity<Rexi.Domain.Visitors.Visit>(b =>
        {
            b.ToTable("visits", VisitorsSchema);
            b.HasKey(v => v.Id);
            b.Property(v => v.Kind).HasConversion<string>().HasMaxLength(20);
            b.Property(v => v.VisitorName).HasMaxLength(80).IsRequired();
            b.Property(v => v.VisitorDocument).HasMaxLength(20);
            b.Property(v => v.Plate).HasMaxLength(10);
            b.Property(v => v.ShortCode).HasMaxLength(6).IsRequired();
            b.Property(v => v.QrToken).HasMaxLength(40).IsRequired();
            b.PrimitiveCollection(v => v.Days);
            b.Ignore(v => v.IsInside);
            b.HasOne<Unit>().WithMany().HasForeignKey(v => v.UnitId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Complex>().WithMany().HasForeignKey(v => v.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(v => v.ShortCode).IsUnique();
            b.HasIndex(v => v.QrToken).IsUnique();
            b.HasIndex(v => v.UnitId);
            b.HasIndex(v => new { v.ComplexId, v.EnteredAt });
        });

        // E07 Encomiendas.
        builder.Entity<Rexi.Domain.Parcels.Parcel>(b =>
        {
            b.ToTable("parcels", ParcelsSchema);
            b.HasKey(p => p.Id);
            b.Property(p => p.Kind).HasConversion<string>().HasMaxLength(20);
            b.Property(p => p.Recipient).HasMaxLength(120);
            b.Property(p => p.Sender).HasMaxLength(120);
            b.Property(p => p.PhotoKey).HasMaxLength(300);
            b.HasOne<Complex>().WithMany().HasForeignKey(p => p.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Unit>().WithMany().HasForeignKey(p => p.UnitId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(p => p.Delivery).WithMany().HasForeignKey(p => p.DeliveryId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(p => new { p.ComplexId, p.DeliveryId });
            b.HasIndex(p => new { p.UnitId, p.DeliveryId });
        });
        builder.Entity<Rexi.Domain.Parcels.ParcelDelivery>(b =>
        {
            b.ToTable("deliveries", ParcelsSchema);
            b.HasKey(d => d.Id);
            b.Property(d => d.Method).HasConversion<string>().HasMaxLength(20);
            b.Property(d => d.ReceivedBy).HasMaxLength(120);
            b.HasOne<Unit>().WithMany().HasForeignKey(d => d.UnitId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(d => new { d.ComplexId, d.At });
        });
        builder.Entity<Rexi.Domain.Parcels.ParcelPickupCode>(b =>
        {
            b.ToTable("pickup_codes", ParcelsSchema);
            b.HasKey(c => c.UnitId);
            b.Property(c => c.Code).HasMaxLength(4);
            b.HasOne<Unit>().WithMany().HasForeignKey(c => c.UnitId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Rexi.Domain.Bookings.BookingZone>(b =>
        {
            b.ToTable("zones", BookingsSchema);
            b.HasKey(z => z.Id);
            b.Property(z => z.Name).HasMaxLength(60);
            b.OwnsMany(z => z.Schedule, s => s.ToJson("schedule"));
            b.Property(z => z.CanonAmount).HasPrecision(14, 0);
            b.HasIndex(z => z.ComplexId);
        });
        builder.Entity<Rexi.Domain.Bookings.ZoneClosure>(b =>
        {
            b.ToTable("closures", BookingsSchema);
            b.HasKey(c => c.Id);
            b.Property(c => c.Reason).HasMaxLength(120);
            b.HasOne<Rexi.Domain.Bookings.BookingZone>().WithMany().HasForeignKey(c => c.ZoneId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(c => new { c.ComplexId, c.To });
        });
        builder.Entity<Rexi.Domain.Bookings.Booking>(b =>
        {
            b.ToTable("bookings", BookingsSchema);
            b.HasKey(x => x.Id);
            b.Ignore(x => x.Active);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.BookedByName).HasMaxLength(120);
            b.Property(x => x.Note).HasMaxLength(300);
            // El motivo de la administración (hasta 300) va con «Cancelada por la administración: » delante.
            b.Property(x => x.Reason).HasMaxLength(400);
            b.Property(x => x.PreviousStatus).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.FeeAmount).HasPrecision(14, 0);
            b.HasIndex(x => x.FeeId);
            b.HasIndex(x => new { x.Status, x.Date });
            b.HasOne<Rexi.Domain.Bookings.BookingZone>().WithMany().HasForeignKey(x => x.ZoneId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Unit>().WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.UnitId, x.Date });
            // Gana el primero: un solo bloque activo por zona, día y hora.
            b.HasIndex(x => new { x.ZoneId, x.Date, x.Hour }).IsUnique().HasFilter("status IN ('Confirmed', 'Pending')").HasDatabaseName("ux_bookings_active_block");
        });

        builder.Entity<Rexi.Domain.Announcements.Announcement>(b =>
        {
            b.ToTable("announcements", AnnouncementsSchema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Title).HasMaxLength(80);
            b.Property(x => x.Body).HasMaxLength(1200);
            b.Property(x => x.AttachmentKey).HasMaxLength(200);
            b.Property(x => x.AttachmentName).HasMaxLength(200);
            b.Property(x => x.AuthorName).HasMaxLength(120);
            b.Property(x => x.Audience).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            b.HasIndex(x => new { x.ComplexId, x.PublishAt });
            b.HasIndex(x => new { x.Status, x.PublishAt });
        });
        builder.Entity<Rexi.Domain.Announcements.AnnouncementRead>(b =>
        {
            b.ToTable("reads", AnnouncementsSchema);
            b.HasKey(x => new { x.AnnouncementId, x.UserId });
            b.HasOne<Rexi.Domain.Announcements.Announcement>().WithMany().HasForeignKey(x => x.AnnouncementId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Rexi.Domain.Pqrs.PqrsCase>(b =>
        {
            b.ToTable("cases", PqrsSchema);
            b.HasKey(x => x.Id);
            b.Ignore(x => x.Number);
            b.Ignore(x => x.Pending);
            b.Property(x => x.AuthorName).HasMaxLength(120);
            b.Property(x => x.Text).HasMaxLength(1000);
            b.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Category).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Closure).HasConversion<string>().HasMaxLength(20);
            b.HasIndex(x => new { x.ComplexId, x.Year, x.Sequence }).IsUnique();
            b.HasIndex(x => x.UnitId);
            b.HasIndex(x => x.Status);
            b.HasMany(x => x.Events).WithOne().HasForeignKey(e => e.CaseId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<Rexi.Domain.Pqrs.PqrsEvent>(b =>
        {
            b.ToTable("events", PqrsSchema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.By).HasMaxLength(120);
            b.Property(x => x.Text).HasMaxLength(1200);
        });

        builder.Entity<Rexi.Domain.Rules.ComplexRuleSetting>(b =>
        {
            b.ToTable("settings", RulesSchema);
            b.HasKey(x => new { x.ComplexId, x.RuleId });
            b.Property(x => x.RuleId).HasMaxLength(40);
        });

        builder.Entity<Rexi.Domain.Rules.RuleChange>(b =>
        {
            b.ToTable("changes", RulesSchema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.RuleId).HasMaxLength(40);
            b.Property(x => x.RuleName).HasMaxLength(120);
            b.Property(x => x.Change).HasMaxLength(120);
            b.Property(x => x.ByName).HasMaxLength(120);
            b.HasIndex(x => new { x.ComplexId, x.At });
        });

        builder.Entity<Rexi.Domain.Rules.ArrearsNotice>(b =>
        {
            b.ToTable("arrears_notices", RulesSchema);
            b.HasKey(x => new { x.ComplexId, x.UnitId, x.RuleId });
            b.Property(x => x.RuleId).HasMaxLength(40);
        });

        builder.Entity<Rexi.Domain.Finance.LateInterestSetting>(b =>
        {
            b.ToTable("late_interest_settings", FinanceSchema);
            b.HasKey(s => s.Id);
            b.Property(s => s.Id).ValueGeneratedNever();
            b.Property(s => s.Kind).HasConversion<string>().HasMaxLength(20);
            b.Property(s => s.Value).HasPrecision(14, 3);
            b.Property(s => s.MaxMonthlyPercent).HasPrecision(7, 3);
            b.Property(s => s.ByName).HasMaxLength(120);
            b.HasOne<Complex>().WithMany().HasForeignKey(s => s.ComplexId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(s => new { s.ComplexId, s.StartsOn });
        });
        builder.Entity<Rexi.Domain.Finance.LateInterestLine>(b =>
        {
            b.ToTable("late_interest_lines", FinanceSchema);
            b.HasKey(l => l.Id);
            b.Property(l => l.Id).ValueGeneratedNever();
            b.Property(l => l.Kind).HasConversion<string>().HasMaxLength(20);
            b.Property(l => l.Value).HasPrecision(14, 3);
            b.Property(l => l.From).HasColumnName("from_date");
            b.Property(l => l.To).HasColumnName("to_date");
            b.Property(l => l.Base).HasColumnName("base_amount").HasPrecision(14, 0);
            b.Property(l => l.Amount).HasPrecision(14, 0);
            b.HasOne<Rexi.Domain.Finance.Fee>().WithMany().HasForeignKey(l => l.FeeId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<Rexi.Domain.Finance.Fee>().WithMany().HasForeignKey(l => l.SourceFeeId).OnDelete(DeleteBehavior.Cascade);
            // Dos «Generar» a la vez no cobran los mismos días.
            b.HasIndex(l => new { l.SourceFeeId, l.From }).IsUnique();
            b.HasIndex(l => l.FeeId);
            b.HasIndex(l => new { l.ComplexId, l.UnitId });
        });
        builder.Entity<Rexi.Domain.Finance.PaymentReminder>(b =>
        {
            b.ToTable("payment_reminders", FinanceSchema);
            b.HasKey(r => new { r.FeeId, r.Kind });
            b.Property(r => r.Kind).HasConversion<string>().HasMaxLength(20);
            b.HasOne<Rexi.Domain.Finance.Fee>().WithMany().HasForeignKey(r => r.FeeId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Rexi.Domain.Finance.Fee>(b =>
        {
            b.ToTable("fees", FinanceSchema);
            b.HasKey(f => f.Id);
            b.Property(f => f.Period).HasMaxLength(7).IsRequired();
            b.Property(f => f.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(f => f.AdjustmentReason).HasMaxLength(200);
            foreach (var money in new[] { "BaseAmount", "ParkingAmount", "StorageAmount", "ExtraordinaryAmount", "FineAmount", "ZoneFeeAmount", "LateInterest", "CreditApplied", "CalculatedTotal", "Total" })
                b.Property<decimal>(money).HasPrecision(14, 0);
            b.HasOne<Unit>().WithMany().HasForeignKey(f => f.UnitId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Complex>().WithMany().HasForeignKey(f => f.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(f => new { f.ComplexId, f.Period, f.Status });
            // Una cuota vigente por unidad y mes: dos «Generar» a la vez no duplican. Las anuladas quedan en el historial.
            b.HasIndex(f => new { f.UnitId, f.Period }).IsUnique().HasFilter("status <> 'Voided'");
            b.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
        });

        builder.Entity<Rexi.Domain.Finance.ExtraordinaryCharge>(b =>
        {
            b.ToTable("extraordinary_charges", FinanceSchema);
            b.HasKey(c => c.Id);
            b.Ignore(c => c.Period);
            b.Property(c => c.Name).HasMaxLength(120).IsRequired();
            b.Property(c => c.Reason).HasMaxLength(500);
            b.Property(c => c.ActReference).HasMaxLength(120);
            b.Property(c => c.CancelReason).HasMaxLength(200);
            b.Property(c => c.Split).HasConversion<string>().HasMaxLength(20);
            b.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(c => c.Amount).HasPrecision(14, 0);
            b.HasOne<Complex>().WithMany().HasForeignKey(c => c.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(c => new { c.ComplexId, c.ChargeDate });
            // xmin de PostgreSQL: dos ediciones o cancelaciones al mismo tiempo no se pisan (409).
            b.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
        });

        builder.Entity<Rexi.Domain.Finance.ExtraordinaryChargeShare>(b =>
        {
            b.ToTable("extraordinary_charge_shares", FinanceSchema);
            b.HasKey(s => s.Id);
            b.Property(s => s.Amount).HasPrecision(14, 0);
            b.HasOne<Rexi.Domain.Finance.ExtraordinaryCharge>().WithMany().HasForeignKey(s => s.ChargeId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<Unit>().WithMany().HasForeignKey(s => s.UnitId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Rexi.Domain.Finance.Fee>().WithMany().HasForeignKey(s => s.FeeId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(s => new { s.ChargeId, s.UnitId }).IsUnique();
            b.HasIndex(s => new { s.UnitId, s.FeeId });
            b.HasIndex(s => s.FeeId);
            // xmin de PostgreSQL: generar las cuotas mientras se edita o cancela la extraordinaria no las descuadra (409).
            b.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
        });

        // Multas (openspec/specs/fines).
        builder.Entity<Rexi.Domain.Fines.Fine>(b =>
        {
            b.ToTable("fines", FinesSchema);
            b.HasKey(f => f.Id);
            b.Property(f => f.Offense).HasMaxLength(160);
            b.Property(f => f.Description).HasMaxLength(1000);
            b.Property(f => f.EvidenceKey).HasMaxLength(300);
            b.Property(f => f.ProposedByName).HasMaxLength(120);
            b.Property(f => f.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(f => f.Amount).HasPrecision(14, 0);
            b.Property(f => f.DecisionReason).HasMaxLength(500);
            b.Property(f => f.AppealReason).HasMaxLength(500);
            b.Property(f => f.AppealFileKey).HasMaxLength(300);
            b.Property(f => f.AppealResolution).HasMaxLength(500);
            b.HasOne<Complex>().WithMany().HasForeignKey(f => f.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Unit>().WithMany().HasForeignKey(f => f.UnitId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Rexi.Domain.Finance.Fee>().WithMany().HasForeignKey(f => f.FeeId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(f => f.Events).WithOne().HasForeignKey(e => e.FineId).OnDelete(DeleteBehavior.Cascade);
            // Concurrencia optimista: dos decisiones a la vez sobre la misma multa dejan una sola.
            b.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
            b.HasIndex(f => new { f.ComplexId, f.Status, f.CreatedAt, f.Id });
            b.HasIndex(f => new { f.UnitId, f.Status });
            b.HasIndex(f => f.FeeId);
        });
        builder.Entity<Rexi.Domain.Fines.FineEvent>(b =>
        {
            b.ToTable("fine_events", FinesSchema);
            b.HasKey(e => e.Id);
            b.Property(e => e.Kind).HasConversion<string>().HasMaxLength(20);
            b.Property(e => e.By).HasMaxLength(120);
            b.Property(e => e.Reason).HasMaxLength(500);
            b.HasIndex(e => new { e.FineId, e.At });
        });

        builder.Entity<Rexi.Domain.Surveys.Survey>(b =>
        {
            b.ToTable("surveys", SurveysSchema);
            b.HasKey(s => s.Id);
            b.Property(s => s.Question).HasMaxLength(200);
            b.Property(s => s.Audience).HasConversion<string>().HasMaxLength(10);
            b.Property(s => s.Status).HasConversion<string>().HasMaxLength(10);
            b.Property(s => s.CancelReason).HasMaxLength(300);
            b.HasOne<Complex>().WithMany().HasForeignKey(s => s.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(s => s.Options).WithOne().HasForeignKey(o => o.SurveyId).OnDelete(DeleteBehavior.Cascade);
            // Concurrencia optimista: un voto y el cierre a la vez no se pisan.
            b.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
            b.HasIndex(s => new { s.ComplexId, s.Status, s.ClosesAt });
        });
        builder.Entity<Rexi.Domain.Surveys.SurveyOption>(b =>
        {
            b.ToTable("survey_options", SurveysSchema);
            b.HasKey(o => o.Id);
            b.Property(o => o.Text).HasMaxLength(100);
        });
        builder.Entity<Rexi.Domain.Surveys.SurveyVote>(b =>
        {
            b.ToTable("survey_votes", SurveysSchema);
            b.HasKey(v => v.Id);
            b.HasOne<Rexi.Domain.Surveys.Survey>().WithMany().HasForeignKey(v => v.SurveyId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<Rexi.Domain.Surveys.SurveyOption>().WithMany().HasForeignKey(v => v.OptionId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Unit>().WithMany().HasForeignKey(v => v.UnitId).OnDelete(DeleteBehavior.Restrict);
            // Un voto por unidad: cambiarlo actualiza esta fila.
            b.HasIndex(v => new { v.SurveyId, v.UnitId }).IsUnique();
        });
        builder.Entity<Rexi.Domain.Knowledge.KnowledgeDocument>(b =>
        {
            b.ToTable("documents", KnowledgeSchema);
            b.HasKey(x => x.Id);
            b.Ignore(x => x.CurrentVersion);
            b.Property(x => x.Title).HasMaxLength(150);
            b.Property(x => x.Kind).HasConversion<string>().HasMaxLength(12);
            b.HasOne<Complex>().WithMany().HasForeignKey(x => x.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.Versions).WithOne().HasForeignKey(v => v.DocumentId).OnDelete(DeleteBehavior.Cascade);
            b.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
            b.HasIndex(x => new { x.ComplexId, x.Retired });
        });
        builder.Entity<Rexi.Domain.Knowledge.DocumentVersion>(b =>
        {
            b.ToTable("document_versions", KnowledgeSchema);
            b.HasKey(v => v.Id);
            b.Property(v => v.Label).HasMaxLength(20);
            b.Property(v => v.FileKey).HasMaxLength(300);
            b.Property(v => v.FileName).HasMaxLength(150);
            b.Property(v => v.UploadedBy).HasMaxLength(120);
            b.HasIndex(v => v.DocumentId);
            b.Property(v => v.Index).HasConversion<string>().HasMaxLength(10).HasDefaultValue(Rexi.Domain.Knowledge.IndexStatus.Pending).HasSentinel(Rexi.Domain.Knowledge.IndexStatus.Pending).HasColumnName("index_status");
            b.Property(v => v.IndexedWith).HasMaxLength(60);
        });
        builder.Entity<Rexi.Domain.Knowledge.DocumentChunk>(b =>
        {
            b.ToTable("document_chunks", KnowledgeSchema);
            b.HasKey(c => c.Id);
            b.Property(c => c.Section).HasMaxLength(20);
            // El vector es un detalle de la base: el dominio no lo conoce.
            b.Property<Pgvector.Vector>(EmbeddingColumn).HasColumnType($"vector({EmbeddingSize})").IsRequired();
            // Sin índice vectorial a propósito: hnsw e ivfflat son aproximados y filtran por conjunto después, así que pueden perder
            // fragmentos. Se compara con todos los del conjunto (unos 7 ms con 2.400).
            b.HasIndex(c => c.ComplexId);
            b.HasOne<Rexi.Domain.Knowledge.KnowledgeDocument>().WithMany().HasForeignKey(c => c.DocumentId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<Rexi.Domain.Knowledge.DocumentVersion>().WithMany().HasForeignKey(c => c.VersionId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<Rexi.Domain.Knowledge.UnansweredQuestion>(b =>
        {
            b.ToTable("unanswered_questions", KnowledgeSchema);
            b.HasKey(q => q.Id);
            b.Property(q => q.Text).HasMaxLength(800);
            b.HasOne<Complex>().WithMany().HasForeignKey(q => q.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(q => new { q.ComplexId, q.AskedOn });
        });
        builder.Entity<Rexi.Domain.Knowledge.AssistantUsage>(b =>
        {
            b.ToTable("assistant_usage", KnowledgeSchema);
            b.HasKey(u => new { u.UserId, u.Day });
        });
        builder.Entity<Rexi.Domain.Incidents.Incident>(b =>
        {
            b.ToTable("incidents", IncidentsSchema);
            b.HasKey(x => x.Id);
            b.Ignore(x => x.Code);
            b.Ignore(x => x.Final);
            b.Property(x => x.Location).HasMaxLength(100);
            b.Property(x => x.Description).HasMaxLength(1000);
            b.Property(x => x.PhotoKey).HasMaxLength(300);
            b.Property(x => x.ReportedByName).HasMaxLength(120);
            b.Property(x => x.Explanation).HasMaxLength(300);
            b.Property(x => x.PriorityChangedBy).HasMaxLength(120);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            b.Property(x => x.Category).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.SuggestedCategory).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.Priority).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.SuggestedPriority).HasConversion<string>().HasMaxLength(15);
            b.Property(x => x.PrioritySource).HasConversion<string>().HasMaxLength(10);
            b.Property(x => x.ReportedFrom).HasConversion<string>().HasMaxLength(10);
            b.HasOne<Complex>().WithMany().HasForeignKey(x => x.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.Events).WithOne().HasForeignKey(e => e.IncidentId).OnDelete(DeleteBehavior.Cascade);
            b.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
            b.HasIndex(x => new { x.ComplexId, x.Number }).IsUnique();
            b.HasIndex(x => new { x.ComplexId, x.Status, x.PriorityRank });
            b.HasIndex(x => x.ReportedByUserId);
            // Solo las que esperan a la IA: casi siempre está vacío.
            b.HasIndex(x => x.TriageRetryAt).HasFilter("triage_retry_at IS NOT NULL");
        });
        builder.Entity<Rexi.Domain.Incidents.IncidentEvent>(b =>
        {
            b.ToTable("incident_events", IncidentsSchema);
            b.HasKey(e => e.Id);
            b.Property(e => e.Kind).HasConversion<string>().HasMaxLength(15);
            b.Property(e => e.By).HasMaxLength(120);
            b.Property(e => e.Detail).HasMaxLength(400);
            b.HasIndex(e => e.IncidentId);
        });
        builder.Entity<Rexi.Domain.Notifications.Notification>(b =>
        {
            b.ToTable("notifications", NotificationsSchema);
            b.HasKey(x => x.Id);
            b.Ignore(x => x.Read);
            b.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
            b.Property(x => x.Title).HasMaxLength(120);
            b.Property(x => x.Body).HasMaxLength(300);
            b.Property(x => x.Link).HasMaxLength(200);
            b.Property(x => x.EventKey).HasMaxLength(120);
            b.HasIndex(x => new { x.EventKey, x.UserId }).IsUnique();
            b.HasIndex(x => new { x.UserId, x.CreatedAt });
        });
        builder.Entity<Rexi.Domain.Notifications.NotificationPreference>(b =>
        {
            b.ToTable("notification_preferences", NotificationsSchema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
            b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(10);
            b.HasIndex(x => new { x.UserId, x.Type, x.Channel }).IsUnique();
        });
        builder.Entity<Rexi.Domain.Notifications.NotificationDelivery>(b =>
        {
            b.ToTable("notification_deliveries", NotificationsSchema);
            b.HasKey(x => x.Id);
            b.Property(x => x.EventKey).HasMaxLength(120);
            b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(10);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            b.Property(x => x.Error).HasMaxLength(300);
            b.Property(x => x.Title).HasMaxLength(120);
            b.Property(x => x.Body).HasMaxLength(300);
            b.Property(x => x.Link).HasMaxLength(200);
            b.HasIndex(x => new { x.EventKey, x.UserId, x.Channel }).IsUnique();
            b.HasIndex(x => x.NextAttemptAt).HasFilter("status = 'Pending'");
        });
        builder.Entity<Rexi.Domain.Notifications.PushDevice>(b =>
        {
            b.ToTable("push_devices", NotificationsSchema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Token).HasMaxLength(Rexi.Domain.Notifications.PushDevice.MaxToken);
            b.HasIndex(x => x.Token).IsUnique();
            b.HasIndex(x => x.UserId);
        });
        builder.Entity<Rexi.Domain.Maintenance.MaintenanceProvider>(b =>
        {
            b.ToTable("providers", MaintenanceSchema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(120);
            b.Property(x => x.Specialty).HasMaxLength(80);
            b.Property(x => x.Contact).HasMaxLength(120);
            b.HasOne<Complex>().WithMany().HasForeignKey(x => x.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.ComplexId, x.Active });
        });
        builder.Entity<Rexi.Domain.Maintenance.PreventiveTask>(b =>
        {
            b.ToTable("preventive_tasks", MaintenanceSchema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Area).HasMaxLength(100);
            b.Property(x => x.Description).HasMaxLength(500);
            b.Property(x => x.Unit).HasConversion<string>().HasMaxLength(10);
            b.HasOne<Complex>().WithMany().HasForeignKey(x => x.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
            b.HasIndex(x => new { x.ComplexId, x.NextDate });
        });
        builder.Entity<Rexi.Domain.Maintenance.Ticket>(b =>
        {
            b.ToTable("tickets", MaintenanceSchema);
            b.HasKey(x => x.Id);
            b.Ignore(x => x.Code);
            b.Property(x => x.Area).HasMaxLength(100);
            b.Property(x => x.Description).HasMaxLength(1000);
            b.Property(x => x.PhotoKey).HasMaxLength(300);
            b.Property(x => x.RequestedByName).HasMaxLength(120);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(12);
            b.HasOne<Complex>().WithMany().HasForeignKey(x => x.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Rexi.Domain.Maintenance.MaintenanceProvider>().WithMany().HasForeignKey(x => x.ProviderId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Rexi.Domain.Maintenance.PreventiveTask>().WithMany().HasForeignKey(x => x.PreventiveTaskId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.Events).WithOne().HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.Cascade);
            b.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
            // MT-0001 por conjunto, y un solo ticket por tarea preventiva y fecha (el proceso puede correr dos veces).
            b.HasIndex(x => new { x.ComplexId, x.Number }).IsUnique();
            b.HasIndex(x => new { x.PreventiveTaskId, x.DueDate }).IsUnique();
            b.HasIndex(x => new { x.ComplexId, x.Status });
            b.HasIndex(x => x.RequestedByUserId);
        });
        builder.Entity<Rexi.Domain.Maintenance.TicketEvent>(b =>
        {
            b.ToTable("ticket_events", MaintenanceSchema);
            b.HasKey(e => e.Id);
            b.Property(e => e.Kind).HasConversion<string>().HasMaxLength(10);
            b.Property(e => e.By).HasMaxLength(120);
            b.Property(e => e.Detail).HasMaxLength(500);
            b.HasIndex(e => new { e.TicketId, e.At });
        });
        builder.Entity<Rexi.Domain.Expenses.ExpenseCategory>(b =>
        {
            b.ToTable("expense_categories", ExpensesSchema);
            b.HasKey(c => c.Id);
            b.Property(c => c.Name).HasMaxLength(60);
            b.HasOne<Complex>().WithMany().HasForeignKey(c => c.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(c => new { c.ComplexId, c.Name }).IsUnique();
        });
        builder.Entity<Rexi.Domain.Expenses.Expense>(b =>
        {
            b.ToTable("expenses", ExpensesSchema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Description).HasMaxLength(200);
            b.Property(x => x.Supplier).HasMaxLength(120);
            b.Property(x => x.SupportKey).HasMaxLength(300);
            b.Property(x => x.VoidReason).HasMaxLength(300);
            b.Property(x => x.Amount).HasPrecision(14, 0);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            b.HasOne<Complex>().WithMany().HasForeignKey(x => x.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Rexi.Domain.Expenses.ExpenseCategory>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.Events).WithOne().HasForeignKey(e => e.ExpenseId).OnDelete(DeleteBehavior.Cascade);
            b.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
            b.HasIndex(x => new { x.ComplexId, x.ExpenseDate });
        });
        builder.Entity<Rexi.Domain.Expenses.ExpenseEvent>(b =>
        {
            b.ToTable("expense_events", ExpensesSchema);
            b.HasKey(e => e.Id);
            b.Property(e => e.Kind).HasConversion<string>().HasMaxLength(10);
            b.Property(e => e.By).HasMaxLength(120);
            b.Property(e => e.Detail).HasMaxLength(300);
            b.HasIndex(e => new { e.ExpenseId, e.At });
        });
        builder.Entity<Rexi.Domain.Expenses.BudgetLine>(b =>
        {
            b.ToTable("budget_lines", ExpensesSchema);
            b.HasKey(l => l.Id);
            b.Property(l => l.Amount).HasPrecision(14, 0);
            b.HasOne<Complex>().WithMany().HasForeignKey(l => l.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Rexi.Domain.Expenses.ExpenseCategory>().WithMany().HasForeignKey(l => l.CategoryId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(l => new { l.ComplexId, l.Year, l.CategoryId }).IsUnique();
        });
        builder.Entity<Rexi.Domain.Expenses.ReserveFundSetting>(b =>
        {
            b.ToTable("reserve_fund_settings", ExpensesSchema);
            b.HasKey(s => s.Id);
            b.Property(s => s.Kind).HasConversion<string>().HasMaxLength(10);
            b.Property(s => s.Value).HasPrecision(14, 2);
            b.HasOne<Complex>().WithMany().HasForeignKey(s => s.ComplexId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(s => s.ComplexId).IsUnique();
        });

        builder.Entity<StructureImport>(b =>
        {
            b.ToTable("structure_imports", ResidentialSchema);
            b.HasKey(i => i.Id);
            b.Property(i => i.FileName).HasMaxLength(255).IsRequired();
            b.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
            b.Property(i => i.AnnualBudget).HasMaxLength(50);
            // Las filas del archivo y el resumen van en jsonb: se leen enteros, nunca se consultan por dentro.
            b.Property(i => i.Rows).HasColumnType("jsonb").HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => System.Text.Json.JsonSerializer.Deserialize<List<ImportRow>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new List<ImportRow>(),
                new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<List<ImportRow>>(
                    (a, c) => ReferenceEquals(a, c), v => v.Count, v => v));
            b.Property(i => i.Summary).HasColumnType("jsonb").HasConversion(
                v => v == null ? null : System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => v == null ? null : System.Text.Json.JsonSerializer.Deserialize<ImportSummary>(v, (System.Text.Json.JsonSerializerOptions?)null));
            // xmin de PostgreSQL: dos confirmaciones al mismo tiempo no importan dos veces.
            b.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
            b.HasIndex(i => new { i.ComplexId, i.Status });
            b.HasOne<Complex>().WithMany().HasForeignKey(i => i.ComplexId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
