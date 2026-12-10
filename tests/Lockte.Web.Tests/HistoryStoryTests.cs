using Lockte.SharedKernel.Persistence;
using Lockte.Web.Audit;

namespace Lockte.Web.Tests;

/// <summary>หน้าประวัติการแก้ไข: the one-row-per-column history told as one sentence per thing somebody did.</summary>
public sealed class HistoryStoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 19, 54, 0, TimeSpan.FromHours(7));
    private static long nextId;

    private static HistoryRow Change(Guid set, string action, string column, string? old, string? @new, string table = "ผู้ใช้", string key = "user02", string by = "admin")
        => new(Interlocked.Increment(ref nextId), Now, by, HistoryKind.Change, table, key, action, column, old, @new, null, null, set);

    [Fact]
    public void Deleting_a_user_is_one_entry_without_the_technical_columns()
    {
        var set = Guid.NewGuid();
        var item = Assert.Single(HistoryStory.Tell(
        [
            Change(set, HistoryActions.Deleted, "ชื่อที่แสดง", "TESTER", null, key: "tester1"),
            Change(set, HistoryActions.Deleted, "Email", null, null, key: "tester1"),
            Change(set, HistoryActions.Deleted, "PhoneNumber", null, null, key: "tester1"),
            Change(set, HistoryActions.Deleted, "รหัสผ่าน", "***", null, key: "tester1"),
            Change(set, HistoryActions.Deleted, "เข้าโปรแกรมได้", "hr,order", null, key: "tester1"),
        ]));

        Assert.Equal((HistoryTag.Deleted, "ลบผู้ใช้ tester1", "admin"), (item.Tag, item.Text, item.UserName));
        Assert.Equal([new("ชื่อที่แสดง", "TESTER"), new("เข้าโปรแกรมได้", "พนักงาน, ผลผลิต")], item.Details);
    }

    [Theory]
    [InlineData("ชื่อที่แสดง", "AOE", "AOE TEST", "แก้ชื่อที่แสดงของ user02: AOE → AOE TEST")]
    [InlineData("เข้าโปรแกรมได้", "hr", "hr,calib", "ให้ user02 เข้าโปรแกรมสอบเทียบได้")]
    [InlineData("เข้าโปรแกรมได้", "hr,calib", "hr", "ไม่ให้ user02 เข้าโปรแกรมสอบเทียบ")]
    [InlineData("ใช้งาน", "ใช่", "ไม่ใช่", "ปิดใช้งาน user02")]
    [InlineData("ดูข้อมูลค่าจ้างได้", "ไม่ใช่", "ใช่", "ให้ user02 ดูข้อมูลค่าจ้างได้")]
    public void A_user_edit_is_said_in_words(string column, string old, string @new, string expected)
    {
        var item = Assert.Single(HistoryStory.Tell([Change(Guid.NewGuid(), HistoryActions.Modified, column, old, @new)]));

        Assert.Equal((HistoryTag.Modified, expected), (item.Tag, item.Text));
    }

    [Theory]
    [InlineData("admin", "ตั้งรหัสผ่านใหม่ให้ user02")]
    [InlineData("user02", "เปลี่ยนรหัสผ่านของตัวเอง")]
    public void A_password_change_says_whose(string by, string expected)
    {
        var set = Guid.NewGuid();
        var item = Assert.Single(HistoryStory.Tell(
        [
            Change(set, HistoryActions.Modified, "รหัสผ่าน", "***", "***", by: by),
            Change(set, HistoryActions.Modified, "ต้องเปลี่ยนรหัส", "ไม่ใช่", "ใช่", by: by),
        ]));

        Assert.Equal(expected, item.Text);
        Assert.Contains(new HistoryLine("รหัสผ่าน", "เปลี่ยนแล้ว"), item.Details);
    }

    [Fact]
    public void Other_records_name_the_table_key_and_columns()
    {
        var one = Guid.NewGuid();
        var many = Guid.NewGuid();
        var items = HistoryStory.Tell(
        [
            Change(one, HistoryActions.Modified, "จำนวน", "5", "8", table: "ใบสั่งซื้อ", key: "690804"),
            Change(many, HistoryActions.Modified, "ก", "1", "2", table: "พนักงาน", key: "A001"),
            Change(many, HistoryActions.Modified, "ข", "1", "2", table: "พนักงาน", key: "A001"),
            Change(many, HistoryActions.Modified, "ค", "1", "2", table: "พนักงาน", key: "A001"),
            Change(many, HistoryActions.Modified, "ง", "1", "2", table: "พนักงาน", key: "A001"),
            Change(many, HistoryActions.Added, "จำนวน", null, "3", table: "ใบสั่งซื้อ", key: "690805"),
        ]);

        Assert.Equal(["แก้ใบสั่งซื้อ 690804: จำนวน 5 → 8", "แก้พนักงาน A001: ก, ข, ค และอีก 1 ช่อง", "เพิ่มใบสั่งซื้อ 690805"], items.Select(i => i.Text));
    }

    [Fact]
    public void Logins_stay_one_entry_each()
    {
        HistoryRow Login(string action) => new(Interlocked.Increment(ref nextId), Now, "user1", HistoryKind.Login, HistoryService.LoginTable, "user1", action, null, null, null, null, null);

        var items = HistoryStory.Tell([Login(HistoryService.LoginSucceeded), Login(HistoryService.LoginSucceeded), Login(HistoryService.LoginFailed)]);

        Assert.Equal([HistoryTag.Login, HistoryTag.Login, HistoryTag.LoginFailed], items.Select(i => i.Tag));
    }
}
