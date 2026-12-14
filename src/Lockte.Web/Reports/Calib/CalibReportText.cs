using System.Text.RegularExpressions;
using Lockte.Calib;

namespace Lockte.Web.Reports.Calib;

/// <summary>How the calibration sheets lay out a note and the แผนก of an instrument as the legacy reports printed them (แก้ไขเว็ป 5).</summary>
public static partial class CalibReportText
{
    /// <summary>
    /// The note under the plan and the external register, one item a line as the legacy printed it: the lead-in, then "1.…", "2.…", "3. …" each on its own line.
    /// An item starts at a number of one or two digits and a dot after a space, followed by a letter (so 0.05 or "350 3." keep their numbers).
    /// </summary>
    public static IReadOnlyList<string> NoteLines(string? note)
        => string.IsNullOrWhiteSpace(note) ? [] : NoteItem().Split(note.Trim()).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();

    /// <summary>
    /// แผนก and หมายเหตุ of a register row. The migration could not match the legacy department (QA, DC (D02), BL(32,33)) to the register of org (DQ-Q05) and kept the text
    /// in the note as <c>[แผนกเดิม: QA]</c> (or <c>[เครื่องจักรเดิม: …]</c> when the machines were lost); the sheet prints that text in the แผนก column, as the legacy did, and not in the note.
    /// </summary>
    public static (string Department, string? Note) DepartmentAndNote(InstrumentDto instrument)
    {
        var note = instrument.Note ?? "";
        var legacy = MigrationNote().Matches(note);
        if (legacy.Count == 0) return (instrument.DepartmentText, instrument.Note);
        var rest = MigrationNote().Replace(note, "").Trim();
        return (legacy[^1].Groups[1].Value.Trim(), rest.Length == 0 ? null : rest);
    }

    [GeneratedRegex(@"\s+(?=\d{1,2}\.\s*[^\d\s])")]
    private static partial Regex NoteItem();

    [GeneratedRegex(@"\s*\[(?:แผนกเดิม|เครื่องจักรเดิม):([^\]]*)\]")]
    private static partial Regex MigrationNote();
}
