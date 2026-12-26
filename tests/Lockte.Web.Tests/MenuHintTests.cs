using Lockte.Web.Menus;

namespace Lockte.Web.Tests;

/// <summary>คำอธิบายปุ่มของเมนูทุกโปรแกรม และกล่องข้อสังเกตของผลผลิตและ ORDER (26/12/2569).</summary>
public sealed class MenuHintTests
{
    [Fact] // every button of every program says what it does
    public void Every_menu_button_has_a_hint()
        => Assert.All(ProgramMenus.All.SelectMany(m => m.Pages).SelectMany(p => p.Items), i => Assert.False(string.IsNullOrWhiteSpace(i.Hint), i.Text));

    [Fact] // the pages with something to watch out for: แก้ไขและลบ ORDER, รายการส่งของ, สต็อก, ตัดสต็อก
    public void The_pages_that_change_data_in_surprising_ways_have_remarks()
        => Assert.Equal([4, 9, 10, 16], OrderMenu.Menu.Pages.Where(p => p.Remarks is { Count: > 0 }).Select(p => p.Number).Order());
}
