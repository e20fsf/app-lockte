using Lockte.Web.Accounts;
using Lockte.Web.Components.Layout;

namespace Lockte.Web.Tests;

/// <summary>ธีมสีที่เลือกได้: the colours stay readable in every one of them.</summary>
public sealed class ThemeRuleTests
{
    public static TheoryData<string> Keys => new(LockteTheme.Choices.Select(c => c.Key));

    [Fact]
    public void Classic_is_the_default_also_for_a_theme_no_longer_offered()
    {
        Assert.Equal("classic", LockteTheme.Of(null).Key);
        Assert.Equal("classic", LockteTheme.Of("gone").Key);
        Assert.Equal("navy", LockteTheme.Of("navy").Key);
        Assert.All(LockteTheme.Choices, c => Assert.InRange(c.Key.Length, 1, UserTheme.ThemeLength));
    }

    [Theory] // WCAG AA: 4.5:1 for text on its background
    [MemberData(nameof(Keys))]
    public void Text_is_readable_on_its_background(string key)
    {
        var c = LockteTheme.Of(key).Colors;
        foreach (var (text, background) in new[]
                 {
                     ("#FFFFFF", c.Primary), (c.BarText, c.Bar), (c.BarHoverText, c.BarHover), (c.HeadText, c.Head),
                     (c.Ink, c.Background), (c.PrimaryDark, c.PrimaryTint), (c.Ink, c.PrimaryTint),
                 })
            Assert.True(Contrast(text, background) >= 4.5, $"{key}: {text} on {background} = {Contrast(text, background):0.00}");
    }

    private static double Contrast(string a, string b)
    {
        var (x, y) = (Luminance(a), Luminance(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    private static double Luminance(string hex)
    {
        double Channel(int at)
        {
            var v = Convert.ToInt32(hex.Substring(at, 2), 16) / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(1) + 0.7152 * Channel(3) + 0.0722 * Channel(5);
    }
}

/// <summary>ธีมที่เลือกจำตามผู้ใช้.</summary>
[Collection(LocalDbCollection.Name)]
public sealed class UserThemeTests(LocalDbFixture db)
{
    private async Task<(string Name, string Id)> NewUserAsync()
    {
        var userName = Users.NewName();
        await using var admin = db.Scope(AppUser.AdminUserName);
        var service = admin.Get<UserAdminService>();
        await service.CreateAsync(userName, "ผู้ใช้สมมุติ", "temp1234");
        return (userName, (await Users.FindAsync(service, userName)).Id);
    }

    private async Task<string?> ThemeAsync(string userId)
    {
        await using var scope = db.Scope();
        return await scope.Get<UserThemeService>().GetAsync(userId);
    }

    private async Task SetAsync(string userName, string userId, string theme)
    {
        await using var scope = db.Scope(userName);
        await scope.Get<UserThemeService>().SetAsync(userId, theme);
    }

    [Fact]
    public async Task The_theme_chosen_is_kept_per_user_and_is_not_an_edit_in_the_history()
    {
        var (name, id) = await NewUserAsync();
        var (otherName, otherId) = await NewUserAsync();
        Assert.Null(await ThemeAsync(id));

        await SetAsync(name, id, "navy");
        await SetAsync(otherName, otherId, "teal");
        await SetAsync(name, id, "red");

        Assert.Equal("red", await ThemeAsync(id));
        Assert.Equal("teal", await ThemeAsync(otherId));
        await using var scope = db.Scope();
        Assert.Empty(await scope.Get<Lockte.Web.Audit.HistoryService>().SearchAsync(new(UserName: name)));
    }
}
