using Lockte.SharedKernel.Persistence;
using Lockte.Web.Accounts;
using Lockte.Web.Announcements;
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
    public async Task The_admin_sets_it_per_user_and_the_login_carries_it()
    {
        await using var scope = db.Scope("admin");
        var admin = scope.Get<UserAdminService>();
        var name = "ro" + Guid.NewGuid().ToString("N")[..8];
        Assert.True((await admin.CreateAsync(name, "ดูอย่างเดียว", "temp-pass-1")).Succeeded);
        var created = (await admin.ListAsync()).Single(u => u.UserName == name);
        Assert.False(created.ReadOnly);

        Assert.True((await admin.SetReadOnlyAsync(created.Id, true, created.RowVersion)).Succeeded);

        var users = scope.Get<UserManager<AppUser>>();
        var user = (await users.FindByIdAsync(created.Id))!;
        var principal = await scope.Get<IUserClaimsPrincipalFactory<AppUser>>().CreateAsync(user);
        Assert.True(AccountClaims.IsReadOnly(principal));
    }

    [Fact]
    public async Task A_user_can_be_created_read_only()
    {
        await using var scope = db.Scope("admin");
        var admin = scope.Get<UserAdminService>();
        var name = "ro" + Guid.NewGuid().ToString("N")[..8];
        Assert.True((await admin.CreateAsync(name, "ดูอย่างเดียว", "temp-pass-1", readOnly: true)).Succeeded);
        Assert.True((await admin.ListAsync()).Single(u => u.UserName == name).ReadOnly);
    }
}
