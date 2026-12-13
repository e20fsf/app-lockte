using Lockte.Calib;
using Lockte.Web.Components.Pages.Calib;

namespace Lockte.Web.Tests;

/// <summary>The order of the buttons on เลือก JIG ที่ต้องการพิมพ์ (SCR-05): numbers first by their value, then names A to Z.</summary>
public sealed class JigPrintTests
{
    private static JigSheetDto Sheet(string model) => new(0, JigSheetType.Grinding, model, model, "", 0, false, [], []);

    [Fact]
    public void Models_with_a_number_come_first_by_value_then_names_A_to_Z()
    {
        var sorted = JigPrint.SortForPicker(new[] { "RX100", "V100", "052,063", "CLICK", "233", "068", "TAPER GAUGE", "168", "061", "A100", "143", "GTO F" }.Select(Sheet));

        Assert.Equal(new[] { "052,063", "061", "068", "143", "168", "233", "A100", "CLICK", "GTO F", "RX100", "TAPER GAUGE", "V100" }, sorted.Select(s => s.ModelKey));
    }

    [Fact]
    public void Sorting_keeps_every_seeded_sheet_and_adds_none()
    {
        var seeded = JigInspectionSeed.Sheets.Select(s => new JigSheetDto(0, s.Type, s.ModelKey, s.Title, "", s.DocumentNo, false, [], [])).ToList();

        Assert.Equal(seeded.Select(s => (s.Type, s.ModelKey)).Order(), JigPrint.SortForPicker(seeded).Select(s => (s.Type, s.ModelKey)).Order());
    }
}
