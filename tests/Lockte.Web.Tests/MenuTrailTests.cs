using Lockte.Web.Menus;

namespace Lockte.Web.Tests;

public sealed class MenuTrailTests
{
    private static string[] Texts(string path) => ProgramMenus.Of(path)!.Trail(path).Select(c => c.Text).ToArray();

    [Fact]
    public void Main_menu_is_the_only_step_and_is_the_current_page()
    {
        var trail = EmployeeMenu.Menu.Trail("hr");
        Assert.Equal([new ProgramMenu.Crumb("เมนูหลัก", "programs"), new ProgramMenu.Crumb("พนักงานและค่าแรง", null, 1)], trail);
    }

    [Fact]
    public void A_screen_shows_the_menus_above_it_and_links_back_to_each()
    {
        var trail = EmployeeMenu.Menu.Trail("hr/time/entry");
        Assert.Equal(["เมนูหลัก", "พนักงานและค่าแรง", "วันอาทิตย์และวันหยุด", "เวลาทำงาน", "บันทึกเวลาทำงาน, OT, วันอาทิตย์และวันหยุด"], trail.Select(c => c.Text));
        Assert.Equal(["programs", "hr", "menu/7", "menu/3", null], trail.Select(c => c.Href));
    }

    [Fact]
    public void A_sub_menu_is_the_current_page_and_its_parents_link()
    {
        var trail = EmployeeMenu.Menu.Trail("menu/19");
        Assert.Equal(["เมนูหลัก", "พนักงานและค่าแรง", "ข้อมูลพนักงาน", "พิมพ์หนังสือรับรอง"], trail.Select(c => c.Text));
        Assert.Null(trail[^1].Href);
        Assert.Equal("menu/2", trail[2].Href);
    }

    [Fact]
    public void A_page_below_a_menu_item_belongs_to_that_item_and_the_exact_item_wins()
    {
        Assert.Equal("แก้ไขข้อมูลพนักงาน", Texts("hr/employees/12/kor2")[^1]);
        Assert.Equal("เพิ่มข้อมูลพนักงาน", Texts("hr/employees/new")[^1]);
    }

    [Fact]
    public void Query_string_is_ignored_and_a_page_on_no_menu_has_no_program()
    {
        Assert.Equal("เพิ่มข้อมูลพนักงาน", Texts("hr/employees/new?x=1")[^1]);
        Assert.Null(ProgramMenus.Of("history"));
        Assert.Null(ProgramMenus.Of(""));
        Assert.Null(ProgramMenus.Of(ProgramMenus.ChooserHref));
    }

    [Fact]
    public void The_order_program_has_its_own_trail_with_the_legacy_back_targets()
    {
        // เมนู 15 QA → ผลผลิต opens เมนู 14, whose "กลับเมนูเดิม" goes back to 15.
        var trail = OrderMenu.Menu.Trail("order/qa/production/D");
        Assert.Equal(["เมนูหลัก", "ผลผลิตและ ORDER", "QA พิมพ์รายงานการตรวจสอบ", "QA ผลผลิต", "ไดคาสท์"], trail.Select(c => c.Text));
        Assert.Equal(["programs", "order", "order/menu/15", "order/menu/14", null], trail.Select(c => c.Href));
        Assert.Equal(["เมนูหลัก", "ผลผลิตและ ORDER", "ORDER", "ยอดค้างส่ง"], Texts("order/menu/13"));
    }

    [Fact]
    public void Each_path_belongs_to_one_program()
    {
        Assert.Same(EmployeeMenu.Menu, ProgramMenus.Of("menu/3"));
        Assert.Same(EmployeeMenu.Menu, ProgramMenus.Of("hr/SCR-41"));
        Assert.Same(OrderMenu.Menu, ProgramMenus.Of("order"));
        Assert.Same(OrderMenu.Menu, ProgramMenus.Of("order/menu/3"));
        Assert.Same(OrderMenu.Menu, ProgramMenus.Of("order/RPT-02"));
        Assert.Empty(EmployeeMenu.Menu.Trail("order/menu/3"));
    }

    [Fact] // each step carries the number on its menu button: โปรแกรม 1 → ข้อ 2 → ข้อ 1 → ข้อ 1
    public void Steps_carry_the_numbers_of_their_menu_buttons()
    {
        var trail = EmployeeMenu.Menu.Trail("hr/time/absences");

        Assert.Equal(new int?[] { null, 1, 2, 1, 1 }, trail.Select(c => c.Number));
    }
}
