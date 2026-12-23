using System.Security.Claims;
using Lockte.Web.Accounts;
using Lockte.Web.Components.Pages;
using Microsoft.AspNetCore.Components.Authorization;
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

    [Fact]
    public void The_part_before_the_first_version_is_its_own_release_and_does_not_leak_into_v1_0_0()
    {
        var releases = ReleaseNotes.Parse("## v1.0.0 — 11/12/2569\n\n- รุ่นแรก\n\n## ก่อนปล่อยรุ่นแรก — 4/10/2569 ถึง 10/12/2569\n\n- ก่อนหน้า\n");

        Assert.Equal(["รุ่นแรก"], releases[0].Changes);
        Assert.False(releases[0].AdminOnly);
        Assert.True(releases[1].AdminOnly);
        Assert.Equal(["ก่อนหน้า"], releases[1].Changes);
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
        // the admin has it as a button on the bar (23/12/2569), inside the admin-only block and before the user menu
        var bar = layout.IndexOf("<MudButton Href=\"program-history\"", StringComparison.Ordinal);
        Assert.True(bar > 0 && bar < layout.IndexOf("<MudMenu", StringComparison.Ordinal), "ปุ่มบนแถบ ก่อนเมนูชื่อผู้ใช้");
        Assert.Contains("AuthPolicies.Admin", layout[layout.LastIndexOf("<AuthorizeView", bar, StringComparison.Ordinal)..bar]);

        // who has neither (a temporary password) keeps it in the user menu
        var link = layout.IndexOf("<MudMenuItem Href=\"program-history\"", StringComparison.Ordinal);
        Assert.True(link > layout.IndexOf("<MudMenu", StringComparison.Ordinal), "อยู่ในเมนูชื่อผู้ใช้");
        var guard = layout[layout.LastIndexOf("<AuthorizeView Policy=\"@AuthPolicies.Staff\"", link, StringComparison.Ordinal)..link];
        Assert.Contains("AuthPolicies.Admin", guard);
        Assert.Contains("<NotAuthorized>", guard);
        Assert.DoesNotContain("admin/users\" Icon", layout[layout.IndexOf("<MudMenu", StringComparison.Ordinal)..]);
    }

    [Fact]
    public async Task Page_lists_every_version_newest_first_and_marks_the_running_one()
    {
        var top = ReleaseNotes.All[0];
        var html = await Render(new AppVersion($"{top.Version}-20261212-1657-01234"), admin: true);

        Assert.Contains($"รุ่นที่ใช้อยู่ตอนนี้: {top.Version}", html);
        Assert.Contains("รุ่นที่ใช้อยู่</", html);
        Assert.Contains(ReleaseNotes.All, r => r.Version == ReleaseNotes.OverviewTitle);
        Assert.Contains(ReleaseNotes.All, r => r.Version == ReleaseNotes.BeforeFirstTitle);
        var positions = ReleaseNotes.All.Select(r => html.IndexOf($">{Encoded(r.Version)}</h2>", StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.Order(), positions);
    }

    [Fact]
    public async Task The_part_before_the_first_version_is_for_the_admin_only()
    {
        var staff = await Render(new AppVersion("1.0.0"), admin: false);
        var admin = await Render(new AppVersion("1.0.0"), admin: true);

        Assert.DoesNotContain(Encoded(ReleaseNotes.BeforeFirstTitle), staff);
        Assert.DoesNotContain(Encoded(ReleaseNotes.OverviewTitle), staff);
        Assert.Contains($">{Encoded(ReleaseNotes.BeforeFirstTitle)}</h2>", admin);
        Assert.Contains($">{Encoded(ReleaseNotes.OverviewTitle)}</h2>", admin);
        Assert.Contains(">v1.0.0</h2>", staff);
    }

    [Fact]
    public async Task A_dev_build_marks_no_version() =>
        Assert.DoesNotContain("รุ่นที่ใช้อยู่", await Render(new AppVersion("1.0.0")));

    /// <summary>The page writes Thai as character references.</summary>
    private static string Encoded(string text) => System.Text.Encodings.Web.HtmlEncoder.Default.Encode(text);

    private sealed class FakeAuth(bool admin) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(
                admin ? [new Claim(AccountClaims.Admin, "1")] : [], "test"))));
    }

    private static async Task<string> Render(AppVersion version, bool admin = false)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMudServices();
        services.AddSingleton(version);
        services.AddSingleton<AuthenticationStateProvider>(new FakeAuth(admin));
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
