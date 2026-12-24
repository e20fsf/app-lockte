using MudBlazor;

namespace Lockte.Web.Components;

/// <summary>The question asked before something saved is removed.</summary>
internal static class ConfirmDialogs
{
    public static async Task<bool> ConfirmAsync(this IDialogService dialogs, string title, string message, string yes = "ลบ", string no = "ยกเลิก")
        => await dialogs.ShowMessageBoxAsync(title, message, yesText: yes, cancelText: no) == true;
}
