using Lockte.Hr.Data;
using Lockte.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lockte.Hr;

public static class HrModule
{
    /// <summary>
    /// Needs module องค์กร registered too (แผนก and กะ come from its <c>OrgDirectory</c>), and module ขายและส่งของ
    /// (ลูกค้างานรับจ้าง from its <c>CustomerDirectory</c>).
    /// </summary>
    public static IServiceCollection AddHrModule(this IServiceCollection services, string connectionString)
    {
        services.AddModuleDbContext<HrDbContext>(connectionString, HrDbContext.Schema);
        services.TryAddScoped<IPayAccess, OpenPayAccess>(); // the web host replaces it with the signed-in user's flag (#277)
        services.AddScoped<EmployeeDirectory>();
        services.AddScoped<LegacyPayRounding>();
        services.AddScoped<EmployeeRegistry>();
        services.AddScoped<Lockte.Org.IDepartmentOccupancy, EmployeeDepartmentOccupancy>();
        services.AddScoped<Lockte.Sales.IEmployeeLookup, SalesEmployeeLookup>();
        services.AddScoped<Lockte.Prod.IProductionEmployeeLookup, ProductionEmployeeLookup>();
        services.AddScoped<Lockte.Purch.IPurchEmployeeLookup, PurchEmployeeLookup>();
        services.AddScoped<Lockte.Calib.ICalibEmployeeLookup, CalibEmployeeLookup>();
        services.AddScoped<GovernmentFormDirectory>();
        services.AddScoped<CalendarDirectory>();
        services.AddScoped<CalendarRegistry>();
        services.AddScoped<AbsenceDirectory>();
        services.AddScoped<AbsenceRegistry>();
        services.AddScoped<MissedScanDirectory>();
        services.AddScoped<MissedScanRegistry>();
        services.AddScoped<WorkTimeDirectory>();
        services.AddScoped<WorkTimeRegistry>();
        services.AddScoped<OvertimeSheetRegistry>();
        services.AddScoped<LeaveDirectory>();
        services.AddScoped<LeaveRegistry>();
        services.AddScoped<PayPeriodDirectory>();
        services.AddScoped<PayPeriodRegistry>();
        services.AddScoped<PayHistoryReportDirectory>();
        services.AddScoped<ContractLaborDirectory>();
        services.AddScoped<SlipSignerRegistry>();
        services.AddScoped<FormSignerSettings>();
        services.AddScoped<WelfareRateRegistry>();
        services.AddScoped<LeaveEntitlementRegistry>();
        services.AddScoped<HrDocumentDirectory>();
        services.AddScoped<ResignationRegistry>();
        services.AddScoped<OnboardingDirectory>();
        services.AddScoped<WarningDirectory>();
        services.AddScoped<WarningRegistry>();
        services.AddScoped<LeaveReportDirectory>();
        services.AddScoped<AttendanceReportDirectory>();
        services.AddScoped<VacationPayDirectory>();
        services.AddScoped<PayAdjustmentDirectory>();
        services.AddScoped<BonusRegistry>();
        services.AddScoped<BonusDirectory>();
        services.AddScoped<EvaluationRegistry>();
        services.AddScoped<EvaluationDirectory>();
        return services;
    }

    /// <summary>Brings schema <c>hr</c> up to date (called by the host after <c>org</c>, which its foreign keys point to).</summary>
    public static async Task MigrateAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<HrDbContext>().Database.MigrateAsync();
    }

    /// <summary>For tools that fill the database but leave migrating to the host.</summary>
    public static async Task<bool> IsUpToDateAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        return !(await scope.ServiceProvider.GetRequiredService<HrDbContext>().Database.GetPendingMigrationsAsync()).Any();
    }
}

/// <summary>
/// ลบข้อมูลทั้งหมดของ module ก่อนการย้ายข้อมูลรอบใหม่ (#47: ลบแล้วโหลดใหม่ทั้งชุด). For the data-migration tool only:
/// a bulk delete, so it writes no history. Tables added later that point to an employee are deleted here first.
/// </summary>
public sealed class HrDataReset(HrDbContext db)
{
    public async Task DeleteAllAsync()
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.BonusResults.ExecuteDeleteAsync();
        await db.BonusRuns.ExecuteDeleteAsync();
        await db.WeeklyHolidays.ExecuteDeleteAsync();
        await db.PublicHolidays.ExecuteDeleteAsync();
        await db.Warnings.ExecuteDeleteAsync();
        await db.Leaves.ExecuteDeleteAsync();
        await db.WorkTimes.ExecuteDeleteAsync();
        await db.Absences.ExecuteDeleteAsync();
        await db.MissedScans.ExecuteDeleteAsync();
        await db.PayResults.ExecuteDeleteAsync();
        await db.PayPeriodTimeTotals.ExecuteDeleteAsync();
        await db.PayPeriods.ExecuteDeleteAsync();
        await db.Employees.ExecuteDeleteAsync();
        await transaction.CommitAsync();
    }
}

/// <summary>For <c>dotnet ef migrations add … -p src/Lockte.Hr</c> only (no database connection is made).</summary>
internal sealed class HrDbContextFactory : IDesignTimeDbContextFactory<HrDbContext>
{
    public HrDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<HrDbContext>();
        options.UseLockteSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=Lockte;Integrated Security=true",
            HrDbContext.Schema, new AuditInterceptor(new SystemUser(), TimeProvider.System, new AuditScope()));
        return new HrDbContext(options.Options);
    }
}
