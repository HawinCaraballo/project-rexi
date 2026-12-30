using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Common.Interfaces;
using Rexi.Infrastructure.Identity;
using Rexi.Infrastructure.Knowledge;
using Rexi.Application.Residential;
using Rexi.Infrastructure.Persistence;
using Rexi.Infrastructure.Residential;
using Rexi.Infrastructure.Services;

namespace Rexi.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var connection = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Falta ConnectionStrings:DefaultConnection.");

        services.AddDbContext<RexiDbContext>((sp, o) => o
            .AddInterceptors(new AuditInterceptor(sp.GetRequiredService<TimeProvider>(), sp.GetService<ICurrentUser>()))
            .UseNpgsql(connection, npgsql => npgsql.UseVector().MigrationsHistoryTable("__ef_migrations_history", RexiDbContext.IdentitySchema))
            .UseSnakeCaseNamingConvention());

        services
            .AddIdentityCore<AppUser>(o =>
            {
                o.User.RequireUniqueEmail = true;
                // E06: al menos 8 caracteres, sin exigir mayúsculas, números ni símbolos.
                o.Password.RequiredLength = 8;
                o.Password.RequireDigit = false;
                o.Password.RequireUppercase = false;
                o.Password.RequireLowercase = false;
                o.Password.RequireNonAlphanumeric = false;
                o.Lockout.AllowedForNewUsers = true;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<AppRole>()
            .AddEntityFrameworkStores<RexiDbContext>()
            .AddDefaultTokenProviders();

        // El enlace de recuperación dura 1 hora (E06 › CU-1.06.05, Supuesto).
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(1));

        services.AddOptions<JwtOptions>().Bind(config.GetSection(JwtOptions.Section));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();
        services.AddScoped<IEmailService, LogEmailService>();
        // Archivos: Supabase Storage con `Storage:Provider=supabase`; si no, disco local (desarrollo y pruebas).
        if (string.Equals(config["Storage:Provider"], "supabase", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient(SupabaseStorageService.HttpClientName, c => SupabaseStorageService.Configure(c, config));
            services.AddSingleton<IStorageService, SupabaseStorageService>();
        }
        else
        {
            services.AddSingleton<IStorageService, LocalStorageService>();
        }
        services.AddSingleton<IPdfService, Rexi.Infrastructure.Documents.SimplePdfService>();
        services.AddScoped<IResidentialRepository, ResidentialRepository>();
        services.AddScoped<Rexi.Application.Staff.IStaffRepository, Rexi.Infrastructure.Staff.StaffRepository>();
        services.AddScoped<Rexi.Application.Finance.IFinanceRepository, Rexi.Infrastructure.Finance.FinanceRepository>();
        services.AddScoped<Rexi.Application.Vehicles.IVehicleRepository, Rexi.Infrastructure.Vehicles.VehicleRepository>();
        services.AddScoped<Rexi.Application.Visitors.IVisitRepository, Rexi.Infrastructure.Visitors.VisitRepository>();
        services.AddScoped<Rexi.Application.Residential.Residents.IResidentRepository, Rexi.Infrastructure.Residential.ResidentRepository>();
        services.AddScoped<Rexi.Application.Residential.Residents.IInvitationSender, Rexi.Infrastructure.Residential.LogInvitationSender>();
        services.AddScoped<Rexi.Application.Visitors.IVisitNotifier, Rexi.Infrastructure.Notifications.VisitNotificationAdapter>();
        services.AddHostedService<Rexi.Infrastructure.Visitors.OverdueVisitsWorker>();
        services.AddScoped<Rexi.Application.Parcels.IParcelRepository, Rexi.Infrastructure.Parcels.ParcelRepository>();
        services.AddScoped<Rexi.Application.Parcels.IParcelNotifier, Rexi.Infrastructure.Notifications.ParcelNotificationAdapter>();
        services.AddHostedService<Rexi.Infrastructure.Parcels.ParcelRemindersWorker>();
        services.AddScoped<Rexi.Application.Bookings.IBookingRepository, Rexi.Infrastructure.Bookings.BookingRepository>();
        services.AddScoped<Rexi.Application.Bookings.IBookingNotifier, Rexi.Infrastructure.Notifications.BookingNotificationAdapter>();
        services.AddHostedService<Rexi.Infrastructure.Bookings.UnansweredBookingsWorker>();
        services.AddScoped<Rexi.Application.Announcements.IAnnouncementRepository, Rexi.Infrastructure.Announcements.AnnouncementRepository>();
        services.AddScoped<Rexi.Application.Announcements.IAnnouncementNotifier, Rexi.Infrastructure.Notifications.AnnouncementNotificationAdapter>();
        services.AddHostedService<Rexi.Infrastructure.Announcements.ScheduledAnnouncementsWorker>();
        services.AddScoped<Rexi.Application.Fines.IFineRepository, Rexi.Infrastructure.Fines.FineRepository>();
        services.AddScoped<Rexi.Application.Expenses.IExpenseRepository, Rexi.Infrastructure.Expenses.ExpenseRepository>();
        services.AddScoped<Rexi.Application.Surveys.ISurveyRepository, Rexi.Infrastructure.Surveys.SurveyRepository>();
        services.AddScoped<Rexi.Application.Surveys.ISurveyNotifier, Rexi.Infrastructure.Notifications.SurveyNotificationAdapter>();
        services.AddHostedService<Rexi.Infrastructure.Surveys.SurveyClosingWorker>();
        services.AddScoped<Rexi.Application.Knowledge.IKnowledgeRepository, Rexi.Infrastructure.Knowledge.KnowledgeRepository>();
        services.AddAssistant(config);
        services.AddScoped<Rexi.Application.Incidents.IIncidentRepository, Rexi.Infrastructure.Incidents.IncidentRepository>();
        services.AddScoped<Rexi.Application.Incidents.IIncidentNotifier, Rexi.Infrastructure.Incidents.IncidentNotificationAdapter>();
        Rexi.Infrastructure.Incidents.TriageServices.AddTriage(services, config);
        services.AddScoped<Rexi.Application.Notifications.INotificationRepository, Rexi.Infrastructure.Notifications.NotificationRepository>();
        services.AddScoped<Rexi.Application.Notifications.INotificationService, Rexi.Application.Notifications.NotificationService>();
        Rexi.Infrastructure.Notifications.ExternalChannels.AddExternalNotificationChannels(services, config);
        services.AddScoped<Rexi.Application.Maintenance.IMaintenanceRepository, Rexi.Infrastructure.Maintenance.MaintenanceRepository>();
        services.AddScoped<Rexi.Application.Maintenance.IMaintenanceNotifier, Rexi.Infrastructure.Notifications.MaintenanceNotificationAdapter>();
        services.AddHostedService<Rexi.Infrastructure.Maintenance.PreventiveMaintenanceWorker>();
        services.AddScoped<Rexi.Application.Fines.IFineNotifier, Rexi.Infrastructure.Notifications.FineNotificationAdapter>();
        services.AddHostedService<Rexi.Infrastructure.Fines.FineDeadlinesWorker>();
        services.AddScoped<Rexi.Application.Pqrs.IPqrsRepository, Rexi.Infrastructure.Pqrs.PqrsRepository>();
        services.AddScoped<Rexi.Application.Reports.IAssemblyReportSource, Rexi.Infrastructure.Reports.AssemblyReportSource>();
        services.AddScoped<Rexi.Application.Rules.IRuleRepository, Rexi.Infrastructure.Rules.RuleRepository>();
        services.AddScoped<Rexi.Application.Rules.IArrearsNotifier, Rexi.Infrastructure.Notifications.ArrearsNotificationAdapter>();
        services.AddHostedService<Rexi.Infrastructure.Rules.ArrearsNoticesWorker>();
        services.AddScoped<Rexi.Application.Pqrs.IPqrsNotifier, Rexi.Infrastructure.Notifications.PqrsNotificationAdapter>();
        services.AddHostedService<Rexi.Infrastructure.Pqrs.PqrsDeadlinesWorker>();
        services.AddScoped<Rexi.Application.Residential.Residents.IResidentNotifier, Rexi.Infrastructure.Notifications.ResidentNotificationAdapter>();
        services.AddHostedService<Rexi.Infrastructure.Residential.TenantContractsWorker>();
        services.AddScoped<Rexi.Application.Vehicles.IVehicleNotifier, Rexi.Infrastructure.Notifications.VehicleNotificationAdapter>();
        services.AddScoped<Rexi.Application.Gate.IGateNotifier, Rexi.Infrastructure.Notifications.GateNotificationAdapter>();
        services.AddScoped<Rexi.Application.Finance.IPaymentNotifier, Rexi.Infrastructure.Notifications.PaymentNotificationAdapter>();
        services.AddScoped<Rexi.Application.Gate.IGateRepository, Rexi.Infrastructure.Gate.GateRepository>();
        services.AddScoped<Rexi.Application.Gate.IGateShiftRepository, Rexi.Infrastructure.Gate.GateShiftRepository>();
        // Envío de recibos (CU-1.02.05): cola en memoria y trabajador en segundo plano.
        services.AddSingleton<Rexi.Infrastructure.Finance.ReceiptDispatcher>();
        services.AddSingleton<Rexi.Application.Finance.IReceiptDispatcher>(sp => sp.GetRequiredService<Rexi.Infrastructure.Finance.ReceiptDispatcher>());
        services.AddHostedService<Rexi.Infrastructure.Finance.ReceiptDispatchWorker>();
        services.AddSingleton<Rexi.Application.Finance.ILateInterestLimits, Rexi.Infrastructure.Finance.ConfiguredLateInterestLimits>();
        services.AddScoped<Rexi.Application.Finance.IPaymentReminderNotifier, Rexi.Infrastructure.Notifications.PaymentReminderAdapter>();
        services.AddHostedService<Rexi.Infrastructure.Finance.PaymentRemindersWorker>();
        services.AddScoped<Rexi.Application.Finance.IReceiptSender, Rexi.Infrastructure.Notifications.ReceiptNotificationAdapter>();
        services.AddScoped<Rexi.Application.Residential.Imports.IStructureFileReader, StructureFileReader>();
        services.AddSingleton<Rexi.Application.Residential.Imports.IStructureTemplateWriter, StructureTemplateWriter>();
        return services;
    }
}
