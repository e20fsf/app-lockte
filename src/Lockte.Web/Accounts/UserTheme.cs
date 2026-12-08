using Microsoft.EntityFrameworkCore;

namespace Lockte.Web.Accounts;

/// <summary>
/// ธีมสีที่ผู้ใช้เลือกในแถบหัว: follows the account to any PC. A preference, not business data: not
/// <see cref="Lockte.SharedKernel.Persistence.IAudited"/>, so choosing writes no history and leaves the user's row alone.
/// </summary>
public sealed class UserTheme
{
    public const int ThemeLength = 20;

    public string UserId { get; set; } = "";
    /// <summary>The theme's key (<see cref="Components.Layout.ThemeChoice.Key"/>).</summary>
    public string Theme { get; set; } = "";
}

public sealed class UserThemeService(AccountsDbContext db)
{
    /// <summary>Null when the user has never chosen one.</summary>
    public async Task<string?> GetAsync(string userId)
        => await db.Themes.AsNoTracking().Where(t => t.UserId == userId).Select(t => t.Theme).FirstOrDefaultAsync();

    public async Task SetAsync(string userId, string theme)
    {
        var row = await db.Themes.FirstOrDefaultAsync(t => t.UserId == userId);
        if (row is null) db.Themes.Add(new UserTheme { UserId = userId, Theme = theme });
        else if (row.Theme == theme) return;
        else row.Theme = theme;
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException) when (row is null)
        {
            // The same user in another tab saved first; either choice is a fine one.
        }
    }
}
