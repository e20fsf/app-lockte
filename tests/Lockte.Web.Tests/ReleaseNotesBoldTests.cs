namespace Lockte.Web.Tests;

/// <summary>หน้าประวัติโปรแกรมแสดง ** เป็นตัวหนา (26/12/2569).</summary>
public sealed class ReleaseNotesBoldTests
{
    [Fact] // the pairs become bold; the rest is text, markup included
    public void Double_asterisks_are_bold_and_markup_is_text()
    {
        static string Shown(string line) => System.Net.WebUtility.HtmlDecode(ReleaseNotes.Bold(line).Value); // Thai is written as character references
        Assert.Equal("<strong>QA:</strong> ปุ่ม <strong>ใหม่</strong>", Shown("**QA:** ปุ่ม **ใหม่**"));
        Assert.Equal("&lt;b&gt; 2 ** 3", ReleaseNotes.Bold("<b> 2 ** 3").Value);
    }
}
