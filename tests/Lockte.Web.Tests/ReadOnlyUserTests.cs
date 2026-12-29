using Lockte.Hr.Data;
using Lockte.Purch.Data;
using Lockte.Sales.Data;
using Lockte.SharedKernel.Persistence;
using Lockte.Web.Accounts;
using Lockte.Web.Announcements;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Web.Tests;

/// <summary>อ่านอย่างเดียว: the database itself refuses whatever a read-only user tries to change in the programs.</summary>
[Collection(LocalDbCollection.Name)]
public class ReadOnlyUserTests(LocalDbFixture db)
{
    private static readonly DateOnly Day = new(2027, 2, 1);

    [Fact]
    public async Task A_read_only_user_reads_but_neither_saves_nor_deletes_and_the_next_user_still_can()
    {
        var mark = Guid.NewGuid().ToString("N");
        await using (var writer = db.Scope())
            Assert.Null(await writer.Get<AnnouncementService>().SaveAsync(new(null, mark, false, Day, Day)));

        await using (var scope = db.Scope(readOnly: true))
        {
            var context = scope.Get<AnnouncementDbContext>();
            var row = await context.Announcements.SingleAsync(a => a.Message == mark);
            await Assert.ThrowsAsync<ReadOnlyAccessException>(
                () => scope.Get<AnnouncementService>().SaveAsync(new(null, mark + " อีกอัน", false, Day, Day)));
            // statements that skip SaveChanges are refused too
            await Assert.ThrowsAnyAsync<Exception>(() => context.Announcements.Where(a => a.Id == row.Id).ExecuteDeleteAsync());
        }

        await using var next = db.Scope();
        var service = next.Get<AnnouncementService>();
        var rows = (await service.AllAsync()).Where(a => a.Message.StartsWith(mark, StringComparison.Ordinal)).ToList();
        await service.DeleteAsync(Assert.Single(rows).Id); // the pooled session is writable again
    }

    [Fact]
    public async Task Rights_are_per_program_and_decide_which_data_may_be_changed()
    {
        await using var scope = db.Scope("admin");
        var admin = scope.Get<UserAdminService>();
        var name = "ro" + Guid.NewGuid().ToString("N")[..8];
        var (hr, order) = (ProgramAccess.AllKeys[0], ProgramAccess.AllKeys[1]);
        Assert.True((await admin.CreateAsync(name, "ดูบางส่วน", "temp-pass-1", programs: [hr, order], readOnlyPrograms: [hr])).Succeeded);
        var user = await scope.Get<UserManager<AppUser>>().FindByNameAsync(name);
        var principal = await scope.Get<IUserClaimsPrincipalFactory<AppUser>>().CreateAsync(user!);
        var access = new UserWriteAccess(new CurrentUser(new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = principal } }));

        Assert.True(access.IsReadOnly(typeof(HrDbContext)));
        Assert.False(access.IsReadOnly(typeof(SalesDbContext)));
        Assert.False(access.IsReadOnly(typeof(PurchDbContext))); // no right there: the pages keep them out, as before
    }

    [Fact]
    public async Task A_user_can_be_made_an_admin_and_back_but_the_account_admin_and_oneself_cannot()
    {
        await using var scope = db.Scope("admin");
        var service = scope.Get<UserAdminService>();
        await service.ResetAdminAsync("temp-pass-1");
        var name = "ad" + Guid.NewGuid().ToString("N")[..8];
        Assert.True((await service.CreateAsync(name, "คนใหม่", "temp-pass-1", programs: ProgramAccess.AllKeys)).Succeeded);

        async Task<UserSummary> Get(string userName) => (await service.ListAsync()).Single(u => u.UserName == userName);
        var user = await Get(name);
        Assert.True((await service.SaveAccessAsync(user.Id, new("คนใหม่", true, ProgramAccess.AllKeys.ToList(), [], true), user.RowVersion)).Succeeded);
        var promoted = await Get(name);
        Assert.True(promoted.IsAdmin);
        Assert.Empty(promoted.Programs);
        Assert.False(promoted.CanViewPay);

        var main = await Get(AppUser.AdminUserName);
        Assert.False((await service.SaveAccessAsync(main.Id, new("ผู้ดูแลระบบ", false, [], [], false), main.RowVersion)).Succeeded);

        await using var own = db.Scope(name);
        Assert.False((await own.Get<UserAdminService>().DeleteAsync(promoted.Id, promoted.RowVersion)).Succeeded);
        Assert.True((await service.DeleteAsync(promoted.Id, promoted.RowVersion)).Succeeded);
    }
}
