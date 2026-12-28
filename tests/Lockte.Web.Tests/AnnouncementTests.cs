using Lockte.Web.Announcements;

namespace Lockte.Web.Tests;

/// <summary>ประกาศ: the admin writes them; everybody who signed in sees the ones whose dates include today.</summary>
[Collection(LocalDbCollection.Name)]
public class AnnouncementTests(LocalDbFixture db)
{
    private static readonly DateOnly Today = new(2027, 1, 4);

    [Fact]
    public async Task Only_announcements_of_the_day_show_important_ones_first()
    {
        await using var scope = db.Scope("admin");
        var service = scope.Get<AnnouncementService>();
        var mark = Guid.NewGuid().ToString("N");
        await service.SaveAsync(new(null, $"{mark} ทั่วไป", false, Today, Today));
        await service.SaveAsync(new(null, $"{mark} สำคัญ", true, Today.AddDays(-1), Today.AddDays(1)));
        await service.SaveAsync(new(null, $"{mark} หมดแล้ว", true, Today.AddDays(-5), Today.AddDays(-1)));
        await service.SaveAsync(new(null, $"{mark} ยังไม่ถึง", true, Today.AddDays(1), Today.AddDays(2)));

        var shown = (await service.ActiveAsync(Today)).Where(a => a.Message.StartsWith(mark, StringComparison.Ordinal)).ToList();

        Assert.Equal([$"{mark} สำคัญ", $"{mark} ทั่วไป"], shown.Select(a => a.Message));
    }

    [Fact]
    public async Task An_announcement_can_be_changed_and_deleted()
    {
        await using var scope = db.Scope("admin");
        var service = scope.Get<AnnouncementService>();
        var mark = Guid.NewGuid().ToString("N");
        Assert.Null(await service.SaveAsync(new(null, $"  {mark}  ", false, Today, Today)));
        var saved = (await service.AllAsync()).Single(a => a.Message == mark);

        Assert.Null(await service.SaveAsync(new(saved.Id, $"{mark} แก้แล้ว", true, Today, Today.AddDays(3))));
        var changed = (await service.AllAsync()).Single(a => a.Id == saved.Id);
        Assert.Equal(($"{mark} แก้แล้ว", true, Today.AddDays(3)), (changed.Message, changed.Important, changed.ToDate));
        Assert.NotEqual(saved.Version, changed.Version); // a closed general announcement shows again after an edit

        await service.DeleteAsync(saved.Id);
        Assert.DoesNotContain(await service.AllAsync(), a => a.Id == saved.Id);
    }

    [Theory]
    [InlineData("   ", 0)]
    [InlineData("ข้อความ", -1)]
    public async Task A_blank_message_or_an_end_before_the_start_is_refused(string message, int days)
    {
        await using var scope = db.Scope("admin");
        Assert.NotNull(await scope.Get<AnnouncementService>().SaveAsync(new(null, message, false, Today, Today.AddDays(days))));
    }
}
