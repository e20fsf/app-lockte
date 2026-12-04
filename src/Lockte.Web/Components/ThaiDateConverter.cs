using Lockte.SharedKernel;
using MudBlazor;
using MudBlazor.Utilities.Exceptions;

namespace Lockte.Web.Components;

/// <summary>
/// The text of a date box: shows <c>d/M/yyyy</c> พ.ศ. and reads what <see cref="ThaiDate.Parse"/> reads, so <c>1/10/69</c> is 1 ต.ค. 2569 as in the Access forms
/// (แก้ไขวัตถุดิบครั้งที่ 3). Give it to a MudDatePicker as <c>Converter</c>.
/// </summary>
public sealed class ThaiDateConverter : IReversibleConverter<DateTime?, string?>
{
    public static ThaiDateConverter Instance { get; } = new();

    public string? Convert(DateTime? input) => input is { } d ? ThaiDate.Format(DateOnly.FromDateTime(d)) : null;

    public DateTime? ConvertBack(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        return ThaiDate.Parse(input) is { } date
            ? date.ToDateTime(TimeOnly.MinValue)
            : throw new ConversionException("วันที่ไม่ถูกต้อง (พิมพ์ วัน/เดือน/ปี พ.ศ. เช่น 1/10/2569 หรือ 1/10/69)", [], null);
    }
}
