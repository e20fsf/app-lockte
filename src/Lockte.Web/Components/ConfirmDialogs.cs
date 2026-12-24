using MudBlazor;

namespace Lockte.Web.Components;

/// <summary>The question asked before something saved is removed.</summary>
internal static class ConfirmDialogs
{
    public static async Task<bool> ConfirmAsync(this IDialogService dialogs, string title, string message, string yes = "ลบ", string no = "ยกเลิก")
        => await dialogs.ShowMessageBoxAsync(title, message, yesText: yes, cancelText: no) == true;

    /// <summary>Before what was typed and not saved is replaced by another record on the same screen: true to go on.</summary>
    public static async Task<bool> DiscardAsync(this IDialogService dialogs, bool dirty)
        => !dirty || await dialogs.ConfirmAsync("ยังไม่ได้บันทึก", "มีข้อมูลที่กรอกไว้และยังไม่บันทึก — ทิ้งแล้วทำต่อหรือไม่?", "ทิ้ง", "อยู่ต่อ");
}
