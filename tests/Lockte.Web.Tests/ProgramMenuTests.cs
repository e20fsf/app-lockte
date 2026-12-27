using Lockte.Hr;
using Lockte.Web.Menus;

namespace Lockte.Web.Tests;

/// <summary>The menu trees are data copied from the legacy Switchboards; these check they hang together.</summary>
public sealed class ProgramMenuTests
{
    public static TheoryData<string> Programs => new(ProgramMenus.All.Select(p => p.Key));

    private static ProgramMenu Program(string key) => ProgramMenus.Find(key)!;

    [Theory]
    [MemberData(nameof(Programs))]
    public void Every_sub_menu_and_back_target_exists_and_every_menu_page_is_reachable(string key)
    {
        var menu = Program(key);
        var opened = menu.Pages.SelectMany(p => p.Items).Where(i => i.SubMenu is not null).Select(i => i.SubMenu!.Value).ToHashSet();

        Assert.All(opened, n => Assert.NotNull(menu.Find(n)));
        Assert.All(menu.Pages.Where(p => p.Back is not null), p => Assert.NotNull(menu.Find(p.Back!.Value)));
        Assert.All(menu.Pages.Where(p => p.Number != ProgramMenu.Main), p => Assert.Contains(p.Number, opened));
        Assert.Null(menu.Find(ProgramMenu.Main)!.Back);
    }

    [Theory]
    [MemberData(nameof(Programs))]
    public void Placeholder_codes_are_unique_within_a_program(string key)
    {
        var codes = Program(key).Pages.SelectMany(p => p.Items).Where(i => i.Code is not null).Select(i => i.Code!.ToUpperInvariant()).ToList();
        Assert.Equal(codes.Count, codes.Distinct().Count());
    }

    [Fact]
    public void Order_main_menu_matches_the_legacy_switchboard_without_the_left_out_items()
    {
        var main = OrderMenu.Menu.Find(ProgramMenu.Main)!;
        Assert.Equal(
            [("ข้อมูลลูกค้า", 7), ("ข้อมูลสินค้า", 8), ("ORDER ลูกค้าและเขตการขาย", 2), ("ผลผลิต", 3),
             ("แม่พิมพ์และรหัสเครื่องจักร", 6), ("QA พิมพ์รายงานการตรวจสอบ", 15)],
            main.Items.Select(i => (i.Text, i.SubMenu!.Value)));

        var all = OrderMenu.Menu.Pages.SelectMany(p => p.Items).Select(i => i.Text).ToList();
        Assert.DoesNotContain(all, t => t.Contains("ลบข้อมูลปีที่แล้ว") || t.Contains("ย้ายข้อมูล") || t.Contains("NCR") || t.Contains("จบโปรแกรม"));
        Assert.Equal(17, OrderMenu.Menu.Pages.Count);
    }

    [Fact]
    public void Order_labels_use_the_context_terms_not_the_legacy_ones()
    {
        var labels = OrderMenu.Menu.Pages.SelectMany(p => p.Items.Select(i => i.Text).Append(p.Title)).ToList();
        Assert.DoesNotContain(labels, t => t.Contains("เซล") || t.Contains("ส่งออก") || t.Contains("STOCK") || t.Contains("SALE ORDER"));
    }

    [Fact]
    public void An_item_not_built_yet_opens_the_placeholder_of_its_own_program()
    {
        Assert.Equal("order/qa/production/D", OrderMenu.Menu.HrefOf(OrderMenu.Menu.FindItem("SCR-12-1")!.Value.Item)); // built (#130): every item of the program has its page now
        Assert.Equal("hr/pay-periods?step=3", EmployeeMenu.Menu.HrefOf(EmployeeMenu.Menu.FindItem("SCR-41")!.Value.Item)); // UAT-41 (#434): a step of ปิดงวดค่าแรงตามปกติ
        Assert.Equal((6, "hr/welfare-fund"), EmployeeMenu.Menu.FindItem("SCR-43-WELFARE") is { } w ? (w.Page.Number, EmployeeMenu.Menu.HrefOf(w.Item)) : default); // UAT 8: กองทุนสงเคราะห์ลูกจ้าง แยกเป็นโปรแกรมในเมนูปิดงวดค่าแรงตามปกติ
        Assert.Equal("order/menu/17", OrderMenu.HrefOf(17));
        Assert.Equal("order", OrderMenu.HrefOf(ProgramMenu.Main));
    }

    [Fact] // UAT-41 (#434): every item of โปรแกรมพนักงาน is built, so none may fall back to "หน้านี้ยังไม่เปิดใช้งาน"
    public void Every_employee_menu_item_opens_a_routed_page_not_the_placeholder()
    {
        var routes = typeof(EmployeeMenu).Assembly.GetTypes()
            .Where(t => !t.Name.EndsWith("Placeholder", StringComparison.Ordinal))
            .SelectMany(t => t.GetCustomAttributes(typeof(Microsoft.AspNetCore.Components.RouteAttribute), false))
            .Select(a => ((Microsoft.AspNetCore.Components.RouteAttribute)a).Template.Trim('/').Split('/'))
            .ToList();
        static bool Matches(string[] template, string[] path)
            => template.Length == path.Length && template.Zip(path).All(x => x.First.StartsWith('{') || x.First.Equals(x.Second, StringComparison.OrdinalIgnoreCase));

        var leaves = EmployeeMenu.Menu.Pages.SelectMany(p => p.Items).Where(i => i.SubMenu is null).ToList();
        Assert.All(leaves, i => Assert.NotNull(i.Page));
        // reports/… are PDF endpoints, not Razor pages
        Assert.All(leaves.Where(i => !i.Page!.StartsWith("reports/", StringComparison.Ordinal)),
            i => Assert.True(routes.Any(r => Matches(r, i.Page!.Split('?', '#')[0].Split('/'))), $"{i.Code} {i.Page}: no page has this route"));
    }

    [Theory] // UAT-41 (#434): the items of เมนู 6 / 9 that are steps of /hr/pay-periods open it at their own step (the number the page shows)
    [InlineData("SCR-41", PayPeriodStep.PayCalculated)]
    [InlineData("RPT-03", PayPeriodStep.SummaryPrinted)]
    [InlineData("SCR-42", PayPeriodStep.BankPrinted)]
    [InlineData("RPT-04", PayPeriodStep.SlipPrinted)]
    public void Pay_period_menu_items_open_their_own_step(string code, PayPeriodStep step)
        => Assert.Equal($"hr/pay-periods?step={(int)step + 1}", EmployeeMenu.Menu.HrefOf(EmployeeMenu.Menu.FindItem(code)!.Value.Item));

    [Fact]
    public void Purch_main_menu_matches_the_legacy_switchboard_without_the_left_out_items()
    {
        var main = PurchMenu.Menu.Find(ProgramMenu.Main)!;
        Assert.Equal(
            [("ข้อมูลผู้ขาย", 9), ("ข้อมูลวัตถุดิบ", 10), ("พิมพ์ใบขออนุมัติสั่งซื้อและใบสั่งซื้อ", 3), ("รับวัตถุดิบและรายงาน", 8), ("สต็อกวัตถุดิบ", 11)],
            main.Items.Where(i => i.SubMenu is not null).Select(i => (i.Text, i.SubMenu!.Value)));
        Assert.Equal(9, PurchMenu.Menu.Pages.Count);

        var all = PurchMenu.Menu.Pages.SelectMany(p => p.Items).Select(i => i.Text).ToList();
        Assert.DoesNotContain(all, t => t.Contains("ลบข้อมูลปีที่แล้ว") || t.Contains("จบโปรแกรม"));
        Assert.DoesNotContain(PurchMenu.Menu.Pages.SelectMany(p => p.Items.Select(i => i.Text).Append(p.Title)), t => t.Contains("ค้างส่ง") || t.Contains("STOCK"));
    }

    [Fact]
    public void Purch_menus_return_to_the_legacy_parents_and_open_their_own_placeholders()
    {
        Assert.Equal(8, PurchMenu.Menu.Find(5)!.Back); // รับวัตถุดิบ → รับวัตถุดิบและรายงาน
        Assert.Equal(2, PurchMenu.Menu.Find(7)!.Back); // บันทึก/ประเมิน → รายงาน
        Assert.Equal("purch/RPT-10", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem("RPT-10")!.Value.Item));
        Assert.Equal("purch/reports/receipts/supplier", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem("RPT-18")!.Value.Item)); // built (#258)
        Assert.Equal("purch/reports/incoming/inspection", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem("RPT-06")!.Value.Item)); // built (#257)
        Assert.Equal("reports/purch/backlog/orders", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem("RPT-04")!.Value.Item)); // built (#256)
        Assert.Equal("purch/reports/evaluation", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem("RPT-07")!.Value.Item)); // built (#254)
        Assert.Equal("purch/reports/evaluation-annual", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem("RPT-08")!.Value.Item)); // built (#255)
        Assert.Equal("purch/reports/evaluation-summary", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem("RPT-09")!.Value.Item));
        Assert.Equal("purch/stock/close", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem("SCR-18")!.Value.Item)); // built (#252)
        Assert.Equal("purch/receipts/qa", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem("SCR-13")!.Value.Item)); // built (#251)
        Assert.Equal("purch/receipts", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem("SCR-12")!.Value.Item)); // built (#250)
        Assert.Equal("purch/receipts/new", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem("SCR-11")!.Value.Item)); // built (#249)
        Assert.Equal("purch/stock/issue", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem("SCR-14")!.Value.Item)); // built (#226)
        Assert.Equal("purch/materials", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem("SCR-17-2")!.Value.Item)); // built (#215)
        Assert.Equal("purch/suppliers", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem("SCR-02-2")!.Value.Item)); // built (#214)
        Assert.Equal("purch/menu/9", PurchMenu.HrefOf(9));
        Assert.Same(PurchMenu.Menu, ProgramMenus.Of("purch/menu/5"));
        Assert.Same(PurchMenu.Menu, ProgramMenus.Of("purch/settings"));
    }

    [Theory] // the two shortcuts of menu 8 open report pages of menu 2 without taking over their breadcrumb
    [InlineData("SCR-20-1", "RPT-20", "purch/reports/receipts/summary")]
    [InlineData("SCR-20-2", "RPT-25", "purch/reports/receipts/resale")]
    public void Receipt_shortcuts_open_the_existing_report_pages(string shortcut, string report, string path)
    {
        Assert.Equal(path + "?from=8", PurchMenu.Menu.HrefOf(PurchMenu.Menu.FindItem(shortcut)!.Value.Item));
        Assert.Equal(PurchMenu.Menu.FindItem(report)!.Value.Item.Text, PurchMenu.Menu.Trail(path + "?from=8")[^1].Text);
    }

    [Fact]
    public void Calib_menus_are_the_eight_legacy_switchboard_pages_without_จบโปรแกรม()
    {
        Assert.Equal([1, 2, 3, 4, 5, 6, 7, 8], CalibMenu.Menu.Pages.Select(p => p.Number));
        Assert.Equal(
            [("แผนการสอบเทียบ", null), ("สอบเทียบภายนอก", 2), ("สอบเทียบภายใน", 3), ("ตั้งค่าสอบเทียบ", null)],
            CalibMenu.Menu.Find(ProgramMenu.Main)!.Items.Select(i => (i.Text, i.SubMenu)));
        Assert.Equal(
            ["เวอร์เนีย, ไฮเกจ, ไมโครมิเตอร์", "เพรสเซอร์เกจ", "เครื่องชั่ง", "JIG", "ตัวควบคุมอุณหภูมิ (TEMP CONTROL)"],
            CalibMenu.Menu.Find(CalibMenu.Internal)!.Items.Select(i => i.Text));

        var texts = CalibMenu.Menu.Pages.SelectMany(p => p.Items.Select(i => i.Text).Append(p.Title)).ToList();
        Assert.DoesNotContain(texts, t => t.Contains("จบโปรแกรม"));
        Assert.DoesNotContain(texts, t => t.Contains("ภาน")); // the legacy's misspelt สอบเทียบภานใน / ภานนอก
        Assert.DoesNotContain(texts, t => t.Contains("หน่วยงานสอบเทียบ")); // CONTEXT.md: บริษัทที่สอบเทียบ
        Assert.Contains("เพิ่มรายชื่อบริษัทที่สอบเทียบ", texts);
    }

    [Fact]
    public void Calib_menus_return_to_the_legacy_parents_and_open_their_own_placeholders()
    {
        Assert.Equal(1, CalibMenu.Menu.Find(CalibMenu.External)!.Back);
        Assert.Equal(1, CalibMenu.Menu.Find(CalibMenu.Internal)!.Back);
        Assert.All([CalibMenu.Caliper, CalibMenu.PressureGauge, CalibMenu.Scale, CalibMenu.Jig, CalibMenu.TempControl],
            n => Assert.Equal(CalibMenu.Internal, CalibMenu.Menu.Find(n)!.Back));

        Assert.Equal("calib/ABC", CalibMenu.Menu.HrefOf(new MenuItem("an item whose screen is not built", Code: "ABC"))); // a placeholder is found by its code
        Assert.Equal("calib/menu/7", CalibMenu.HrefOf(CalibMenu.Jig));
        Assert.Equal("calib", CalibMenu.HrefOf(ProgramMenu.Main));
        Assert.Same(CalibMenu.Menu, ProgramMenus.Of("calib/menu/4"));
        Assert.Same(CalibMenu.Menu, ProgramMenus.Of("calib/SCR-06"));
        Assert.Contains(CalibMenu.Menu, ProgramMenus.All);
    }

    [Fact]
    public void Each_instrument_menu_has_the_same_five_kinds_of_item()
    {
        // add, edit, list (RPT-02), the record form (RPT-03; JIG opens SCR-05 instead) and the sticker (SCR-04, internal types only)
        foreach (var (page, suffix) in new[] { (CalibMenu.Caliper, "caliper"), (CalibMenu.PressureGauge, "pg"), (CalibMenu.Scale, "scale"), (CalibMenu.TempControl, "tc") })
            Assert.Equal([$"SCR-02-{suffix}", $"SCR-03-{suffix}", $"RPT-02-{suffix}", $"RPT-03-{suffix}", $"SCR-04-{suffix}"],
                CalibMenu.Menu.Find(page)!.Items.Select(i => i.Code));
        Assert.Equal(["SCR-02-jig", "SCR-03-jig", "RPT-02-jig", "SCR-05", "SCR-04-jig", "JIG-SHEETS"], CalibMenu.Menu.Find(CalibMenu.Jig)!.Items.Select(i => i.Code));
        Assert.Equal(["SCR-02-ext", "SCR-03-ext", "RPT-02-ext", "RPT-03-ext", "SCR-06"], CalibMenu.Menu.Find(CalibMenu.External)!.Items.Select(i => i.Code));
    }

    [Fact]
    public void Built_instrument_screens_are_opened_by_their_menu_items()
    {
        Assert.Equal("calib/instruments/caliper/new", CalibMenu.Menu.HrefOf(CalibMenu.Menu.FindItem("SCR-02-caliper")!.Value.Item)); // built (#194)
        Assert.Equal("calib/instruments/caliper", CalibMenu.Menu.HrefOf(CalibMenu.Menu.FindItem("SCR-03-caliper")!.Value.Item));
        Assert.Same(CalibMenu.Menu, ProgramMenus.Of("calib/instruments/caliper/new"));
    }

    [Fact]
    public void Every_instrument_kind_has_its_screen_info_and_returns_to_its_own_menu()
    {
        Assert.Equal(Enum.GetValues<Lockte.Calib.InstrumentKind>().Order(), Lockte.Web.Components.Pages.Calib.InstrumentKindInfo.All.Select(k => k.Kind).Order());
        Assert.All(Lockte.Web.Components.Pages.Calib.InstrumentKindInfo.All, k => Assert.NotNull(CalibMenu.Menu.Find(k.MenuNumber)));
        Assert.Equal(Lockte.Web.Components.Pages.Calib.InstrumentKindInfo.All.Count, Lockte.Web.Components.Pages.Calib.InstrumentKindInfo.All.Select(k => k.Key).Distinct().Count());
    }

    [Theory]
    [InlineData("pg")]
    [InlineData("scale")]
    [InlineData("tc")]
    public void Pressure_gauge_scale_and_temp_control_screens_are_opened_by_their_menu_items(string key) // built (#195)
    {
        Assert.Equal($"calib/instruments/{key}/new", CalibMenu.Menu.HrefOf(CalibMenu.Menu.FindItem($"SCR-02-{key}")!.Value.Item));
        Assert.Equal($"calib/instruments/{key}", CalibMenu.Menu.HrefOf(CalibMenu.Menu.FindItem($"SCR-03-{key}")!.Value.Item));
    }

    [Fact]
    public void Jig_screens_are_opened_by_their_menu_items() // built (#196)
    {
        Assert.Equal("calib/instruments/jig/new", CalibMenu.Menu.HrefOf(CalibMenu.Menu.FindItem("SCR-02-jig")!.Value.Item));
        Assert.Equal("calib/instruments/jig", CalibMenu.Menu.HrefOf(CalibMenu.Menu.FindItem("SCR-03-jig")!.Value.Item));
    }

    [Fact]
    public void The_calibration_company_screen_is_opened_from_the_external_menu() // built (#197)
        => Assert.Equal("calib/providers", CalibMenu.Menu.HrefOf(CalibMenu.Menu.FindItem("SCR-06")!.Value.Item));

    [Fact]
    public void External_instrument_screens_are_opened_by_their_menu_items() // built (#198)
    {
        Assert.Equal("calib/instruments/ext/new", CalibMenu.Menu.HrefOf(CalibMenu.Menu.FindItem("SCR-02-ext")!.Value.Item));
        Assert.Equal("calib/instruments/ext", CalibMenu.Menu.HrefOf(CalibMenu.Menu.FindItem("SCR-03-ext")!.Value.Item));
    }

    [Theory]
    [InlineData("caliper")]
    [InlineData("pg")]
    [InlineData("scale")]
    [InlineData("jig")]
    [InlineData("tc")]
    public void Sticker_screens_are_opened_by_their_menu_items(string key) // built (#201)
        => Assert.Equal($"calib/stickers/{key}", CalibMenu.Menu.HrefOf(CalibMenu.Menu.FindItem($"SCR-04-{key}")!.Value.Item));

    [Fact]
    public void The_plan_prints_from_the_main_menu_in_a_new_tab_and_the_settings_have_a_screen() // built (#202)
    {
        var plan = CalibMenu.Menu.FindItem("RPT-01")!.Value.Item;
        Assert.Equal(("reports/calib/plan", true), (CalibMenu.Menu.HrefOf(plan), plan.NewTab));
        Assert.Equal("calib/settings", CalibMenu.Menu.HrefOf(CalibMenu.Menu.FindItem("SETTINGS")!.Value.Item));
    }

    [Theory]
    [InlineData("caliper")]
    [InlineData("pg")]
    [InlineData("scale")]
    [InlineData("jig")]
    [InlineData("tc")]
    public void The_internal_registers_print_from_their_menus_in_a_new_tab(string key) // built (#203)
    {
        var item = CalibMenu.Menu.FindItem($"RPT-02-{key}")!.Value.Item;
        Assert.Equal(($"reports/calib/register/{key}", true), (CalibMenu.Menu.HrefOf(item), item.NewTab));
    }

    [Fact]
    public void The_external_register_prints_from_the_external_menu() // built (#204)
    {
        var item = CalibMenu.Menu.FindItem("RPT-02-ext")!.Value.Item;
        Assert.Equal(("reports/calib/register/ext", true), (CalibMenu.Menu.HrefOf(item), item.NewTab));
    }

    [Theory]
    [InlineData("ext")]
    [InlineData("caliper")]
    [InlineData("scale")]
    public void The_record_sheets_of_ext_caliper_and_scale_print_from_their_menus(string key) // built (#205)
    {
        var item = CalibMenu.Menu.FindItem($"RPT-03-{key}")!.Value.Item;
        Assert.Equal(($"reports/calib/record/{key}", true), (CalibMenu.Menu.HrefOf(item), item.NewTab));
    }

    [Theory]
    [InlineData("pg")]
    [InlineData("tc")]
    public void The_fixed_record_sheets_print_from_their_menus(string key) // built (#206)
    {
        var item = CalibMenu.Menu.FindItem($"RPT-03-{key}")!.Value.Item;
        Assert.Equal(($"reports/calib/record/{key}", true), (CalibMenu.Menu.HrefOf(item), item.NewTab));
    }

    [Fact]
    public void The_jig_print_screen_is_opened_from_the_jig_menu() // built (#207)
        => Assert.Equal("calib/jig-print", CalibMenu.Menu.HrefOf(CalibMenu.Menu.FindItem("SCR-05")!.Value.Item));

    [Fact]
    public void Cash_menus_are_the_three_legacy_switchboard_pages_without_the_left_out_items()
    {
        Assert.Equal([1, 2, 3], CashMenu.Menu.Pages.Select(p => p.Number));
        Assert.Equal(
            [("เพิ่ม,แก้ไข,ลบและพิมพ์รายการค่าใช้จ่าย", null), ("บันทึกค่าใช้จ่ายเงินสดย่อย", null), ("แก้ไข,ลบบันทึกค่าใช้จ่ายเงินสดย่อยและพิมพ์ใบสำคัญจ่ายเงิน", null),
             ("พิมพ์สรุปค่าใช้จ่ายเงินสดย่อย", null), ("พิมพ์รายการซื้อของ", 3), ("พิมพ์ใบเสร็จรับเงินขายของเก่า", 2)],
            CashMenu.Menu.Find(ProgramMenu.Main)!.Items.Select(i => (i.Text, i.SubMenu)));
        Assert.Equal(7, CashMenu.Menu.Find(CashMenu.Receipts)!.Items.Count);
        Assert.Equal(2, CashMenu.Menu.Find(CashMenu.Reports)!.Items.Count);

        var texts = CashMenu.Menu.Pages.SelectMany(p => p.Items.Select(i => i.Text).Append(p.Title)).ToList();
        Assert.DoesNotContain(texts, t => t.Contains("ลบข้อมูลปีที่แล้ว") || t.Contains("ย้ายข้อมูลกลับ") || t.Contains("จบโปรแกรม"));
        Assert.DoesNotContain(texts, t => t.Contains("ออฟฟิ") || t.Contains("คงค้าง") || t.Contains("ค้างส่ง") || t.Contains("เบิก")); // CONTEXT.md: นำส่งสำนักงาน, ยอดรอนำส่ง
        Assert.Contains("พิมพ์ตัดยอดนำส่งสำนักงานและยอดรอนำส่ง", texts);
    }

    [Fact]
    public void Cash_menus_return_to_the_main_menu_and_open_their_own_placeholders()
    {
        Assert.Equal(1, CashMenu.Menu.Find(CashMenu.Receipts)!.Back);
        Assert.Equal(1, CashMenu.Menu.Find(CashMenu.Reports)!.Back);
        Assert.Equal(
            ["SCR-07-add", "SCR-07-edit", "SCR-08-add", "SCR-08-edit", "SCR-09", "SCR-12", "SCR-05-scrap"],
            CashMenu.Menu.Find(CashMenu.Receipts)!.Items.Select(i => i.Code));
        Assert.Equal(["SCR-05-purchases", "SCR-06"], CashMenu.Menu.Find(CashMenu.Reports)!.Items.Select(i => i.Code));

        Assert.Equal("cash/menu/2", CashMenu.HrefOf(CashMenu.Receipts));
        Assert.Equal("cash", CashMenu.HrefOf(ProgramMenu.Main));
        Assert.Same(CashMenu.Menu, ProgramMenus.Of("cash/menu/3"));
        Assert.Same(CashMenu.Menu, ProgramMenus.Of("cash/SCR-12"));
        Assert.Contains(CashMenu.Menu, ProgramMenus.All);
    }

    [Fact]
    public void Built_cash_screens_are_opened_by_their_menu_items()
    {
        Assert.Equal("cash/expense-types", CashMenu.Menu.HrefOf(CashMenu.Menu.FindItem("SCR-02")!.Value.Item)); // built (#229)
        Assert.Equal("cash/scrap-buyers/new", CashMenu.Menu.HrefOf(CashMenu.Menu.FindItem("SCR-07-add")!.Value.Item)); // built (#230)
        Assert.Equal("cash/scrap-buyers", CashMenu.Menu.HrefOf(CashMenu.Menu.FindItem("SCR-07-edit")!.Value.Item));
        Assert.Equal("cash/scrap-items/new", CashMenu.Menu.HrefOf(CashMenu.Menu.FindItem("SCR-08-add")!.Value.Item));
        Assert.Equal("cash/scrap-items", CashMenu.Menu.HrefOf(CashMenu.Menu.FindItem("SCR-08-edit")!.Value.Item));
        Assert.Equal("cash/expenses", CashMenu.Menu.HrefOf(CashMenu.Menu.FindItem("SCR-03")!.Value.Item)); // built (#232)
        Assert.Equal("cash/expenses/edit", CashMenu.Menu.HrefOf(CashMenu.Menu.FindItem("SCR-04")!.Value.Item)); // built (#233)
        Assert.Equal("cash/receipts", CashMenu.Menu.HrefOf(CashMenu.Menu.FindItem("SCR-09")!.Value.Item)); // built (#237)
        Assert.Equal("cash/remit", CashMenu.Menu.HrefOf(CashMenu.Menu.FindItem("SCR-12")!.Value.Item)); // built (#240)
        Assert.Equal("cash/ranges/expense", CashMenu.Menu.HrefOf(CashMenu.Menu.FindItem("SCR-05-expense")!.Value.Item)); // built (#242)
        Assert.Equal("cash/ranges/purchases", CashMenu.Menu.HrefOf(CashMenu.Menu.FindItem("SCR-05-purchases")!.Value.Item)); // built (#243)
        Assert.Equal("cash/ranges/scrap", CashMenu.Menu.HrefOf(CashMenu.Menu.FindItem("SCR-05-scrap")!.Value.Item)); // built (#244)
        Assert.Equal("cash/SCR-06", CashMenu.Menu.HrefOf(CashMenu.Menu.FindItem("SCR-06")!.Value.Item)); // not built yet (Q-09): the placeholder
    }

    [Fact] // แก้ไข 25/12/2569: the buttons tagged "ใหม่" are the menus the Access programs did not have
    public void Only_the_menus_new_in_the_web_app_are_tagged()
    {
        static IEnumerable<string> Tagged(Lockte.Web.Menus.ProgramMenu menu)
            => Enumerable.Range(1, 40).Select(menu.Find).Where(p => p is not null).SelectMany(p => p!.Items).Where(i => i.IsNew).Select(i => i.Code!).Order(StringComparer.Ordinal);

        Assert.Equal(["ORDER-BOARD", "ORDER-HISTORY", "QA-1", "QA-2", "SCR-09-4"], Tagged(Lockte.Web.Menus.OrderMenu.Menu));
        Assert.Equal(["SCR-10-SCAN", "SCR-43-WELFARE", "SETTINGS-LEAVE"], Tagged(Lockte.Web.Menus.EmployeeMenu.Menu));
        Assert.Equal(["REQ-MONTHLY", "SETTINGS"], Tagged(Lockte.Web.Menus.PurchMenu.Menu));
        Assert.Equal(["JIG-SHEETS", "SETTINGS"], Tagged(Lockte.Web.Menus.CalibMenu.Menu));
        Assert.Empty(Tagged(Lockte.Web.Menus.CashMenu.Menu));
    }
}
