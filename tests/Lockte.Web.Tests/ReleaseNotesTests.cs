using Lockte.Web.Components.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MudBlazor.Services;

namespace Lockte.Web.Tests;

/// <summary>หน้าประวัติโปรแกรม: the versions of CHANGELOG.md, newest first.</summary>
public sealed class ReleaseNotesTests
{
    private const string Sample = """
        # บันทึกการเปลี่ยนแปลง

        ข้อความสำหรับคนแก้ไฟล์ — ไม่แสดง

        ## v1.1.0 — 12/12/2569

        - ข้อแรก
        - ข้อสอง

        ## v1.0.0 — 1/1/2569

        รุ่นแรก

        - ข้อเดียว
        """;

    [Fact]
    public void Parse_reads_versions_in_file_order_with_their_changes()
    {
        var releases = ReleaseNotes.Parse(Sample);

        Assert.Equal(["v1.1.0", "v1.0.0"], releases.Select(r => r.Version));
        Assert.Equal(["ข้อแรก", "ข้อสอง"], releases[0].Changes);
        Assert.Empty(releases[0].Notes);
        Assert.Equal(["รุ่นแรก"], releases[1].Notes);
        Assert.Equal(["ข้อเดียว"], releases[1].Changes);
    }

    [Theory]
    [InlineData("12/12/2569", "12 ธันวาคม 2569")]
    [InlineData("1/1/2569", "1 มกราคม 2569")]
    [InlineData("ไม่ใช่วันที่", "ไม่ใช่วันที่")]
    public void Dates_are_written_out_in_Thai(string text, string expected) =>
        Assert.Equal(expected, ReleaseNotes.ThaiDate(text));

    [Theory]
    [InlineData("v1.4.0-20261212-1657-01234", "v1.4.0")]
    [InlineData("1.0.0", null)]
    public void Running_is_the_release_number_of_the_package(string informational, string? expected) =>
        Assert.Equal(expected, ReleaseNotes.Running(new AppVersion(informational)));

    [Fact]
    public void The_app_carries_the_repo_changelog()
    {
        var all = ReleaseNotes.All;
        var file = ReleaseNotes.Parse(File.ReadAllText(Path.Combine(Repo().FullName, "CHANGELOG.md")));

        Assert.Equal(file.Select(r => r.Version), all.Select(r => r.Version));
        Assert.Contains(all, r => r.Version == "v1.0.0");
        Assert.All(all, r => Assert.NotEmpty(r.Date));
    }

    [Fact] // แก้ไข 13/12/2569: ประวัติโปรแกรม ย้ายจากปุ่มบนแถบเข้าเมนูเลือกโปรแกรม; คนที่ไม่มีเมนูนั้น (แอดมิน, รหัสผ่านชั่วคราว) เปิดจากเมนูชื่อผู้ใช้
    public void Program_menu_links_to_the_page_and_the_user_menu_covers_who_has_no_program_menu()
    {
        var layoutDir = Path.Combine(Repo().FullName, "src", "Lockte.Web", "Components", "Layout");
        var switcher = File.ReadAllText(Path.Combine(layoutDir, "ProgramSwitcher.razor"));
        var layout = File.ReadAllText(Path.Combine(layoutDir, "MainLayout.razor"));

        var chooser = switcher.IndexOf("หน้าเลือกโปรแกรม</MudMenuItem>", StringComparison.Ordinal);
        Assert.True(chooser > 0 && switcher.IndexOf("Href=\"program-history\"", chooser, StringComparison.Ordinal) > chooser, "ประวัติโปรแกรม อยู่ท้ายเมนูเลือกโปรแกรม");
        Assert.DoesNotContain("<MudButton Href=\"program-history\"", layout);

        var link = layout.IndexOf("Href=\"program-history\"", StringComparison.Ordinal);
        Assert.True(link > layout.IndexOf("<MudMenu", StringComparison.Ordinal), "อยู่ในเมนูชื่อผู้ใช้");
        var guard = layout[layout.LastIndexOf("<AuthorizeView", link, StringComparison.Ordinal)..link];
        Assert.Contains("AuthPolicies.Staff", guard);
        Assert.Contains("<NotAuthorized>", guard);
    }

    [Fact]
    public async Task Page_lists_every_version_newest_first_and_marks_the_running_one()
    {
        var top = ReleaseNotes.All[0];
        var html = await Render(new AppVersion($"{top.Version}-20261212-1657-01234"));

        Assert.Contains($"รุ่นที่ใช้อยู่ตอนนี้: {top.Version}", html);
        Assert.Contains("รุ่นที่ใช้อยู่</", html);
        var positions = ReleaseNotes.All.Select(r => html.IndexOf($">{r.Version}</h2>", StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.Order(), positions);
    }

    [Fact]
    public async Task A_dev_build_marks_no_version() =>
        Assert.DoesNotContain("รุ่นที่ใช้อยู่", await Render(new AppVersion("1.0.0")));

    private static async Task<string> Render(AppVersion version)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMudServices();
        services.AddSingleton(version);
        await using var sp = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(sp, NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<ProgramHistory>(ParameterView.Empty)).ToHtmlString());
    }

    private static DirectoryInfo Repo()
    {
        var repo = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(repo.FullName, "Lockte.slnx"))) repo = repo.Parent!;
        return repo;
    }
}
