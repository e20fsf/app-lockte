using Lockte.Org;
using Lockte.Purch;
using Lockte.SharedKernel.Persistence;

namespace Lockte.Web.Tests;

/// <summary>อนุมัติใบขอซื้อรายรายการ (#509).</summary>
[Collection(LocalDbCollection.Name)]
public sealed class PurchaseRequestApprovalTests(LocalDbFixture db)
{
    private static readonly DateOnly Day = new(2026, 12, 1);

    private static string Unique(string prefix) => prefix + Guid.NewGuid().ToString("N")[..6];

    private async Task<T> AsAsync<T>(Func<TestScope, Task<T>> action, string user = "buyer1")
    {
        await using var scope = db.Scope(user);
        return await action(scope);
    }

    private async Task<int> MaterialAsync()
        => (await AsAsync(s => s.Get<MaterialRegistry>().SaveAsync(new MaterialInput(null, Unique("ap").ToUpperInvariant(), "วัตถุดิบอนุมัติ", null, "กก.", Cost: 1m)))).Id!.Value;

    /// <summary>A new request with one line of quantity 10 per material.</summary>
    private async Task<PurchaseRequestDto> RequestAsync(int lines = 2)
    {
        int department;
        await using (var scope = db.Scope("hr1"))
        {
            var org = scope.Get<OrgRegistry>();
            var section = (await org.SaveSectionAsync(new SectionInput(null, Unique("ฝ่าย"), 1, null))).Id!.Value;
            department = (await org.SaveDepartmentAsync(new DepartmentInput(null, Unique("D"), Unique("แผนก"), "d", 3, section, null, [], null))).Id!.Value;
        }
        var inputs = new List<PurchaseRequestLineInput>();
        for (var i = 0; i < lines; i++) inputs.Add(new PurchaseRequestLineInput(await MaterialAsync(), 10m));
        var saved = await AsAsync(s => s.Get<PurchaseRequestRegistry>().SaveAsync(
            new PurchaseRequestInput(Unique("A") + "69-0001", Day, department, null, "F", null, null, inputs)));
        Assert.True(saved.Succeeded, string.Join(", ", saved.Errors));
        return await GetAsync(saved.Id!.Value);
    }

    private async Task<PurchaseRequestDto> GetAsync(int id) => (await AsAsync(s => s.Get<PurchaseRequestDirectory>().GetAsync(id)))!;

    private Task<Lockte.SharedKernel.ServiceResult> ApproveAsync(string user, params PurchaseRequestLineDto[] lines)
        => AsAsync(s => s.Get<PurchaseRequestRegistry>().ApproveAsync(lines.ToDictionary(l => l.Id, l => l.RowVersion)), user);

    private async Task<PurchaseRequestSummary> SummaryAsync(PurchaseRequestDto r)
        => Assert.Single(await AsAsync(s => s.Get<PurchaseRequestDirectory>().SearchAsync(r.RequestNo)));

    private async Task OrderAsync(PurchaseRequestLineDto line, decimal quantity)
    {
        var supplier = (await AsAsync(s => s.Get<SupplierRegistry>().SaveAsync(new SupplierInput(null, Unique("ap").ToUpperInvariant(), "ผู้ขายอนุมัติ", null, Vat: true)))).Id!.Value;
        var order = await AsAsync(s => s.Get<PurchaseOrderRegistry>().IssueAsync(new PurchaseOrderInput(
            "69" + Guid.NewGuid().ToString("N")[..6], Day, supplier, "ผู้ขายอนุมัติ", null, null, null, null, 30, true, "F", null, null,
            [new PurchaseOrderLineInput(line.Id, quantity, 1m)])));
        Assert.True(order.Succeeded, string.Join(", ", order.Errors));
    }

    [Fact]
    public async Task Approving_records_who_and_when_and_the_first_approver_stays()
    {
        var request = await RequestAsync();
        Assert.Equal((2, 0), ((await SummaryAsync(request)).PendingApproval, (await SummaryAsync(request)).ApprovedCount));

        Assert.True((await ApproveAsync("boss1", request.Lines[0])).Succeeded);
        var after = await GetAsync(request.Id);
        Assert.Equal("boss1", after.Lines[0].ApprovedBy);
        Assert.NotNull(after.Lines[0].ApprovedAt);
        Assert.Null(after.Lines[1].ApprovedAt);
        var summary = await SummaryAsync(request);
        Assert.Equal((1, 1), (summary.PendingApproval, summary.ApprovedCount));

        // อนุมัติที่เหลือ: sending an approved line again does not change its approver
        Assert.True((await ApproveAsync("boss2", after.Lines[0], after.Lines[1])).Succeeded);
        Assert.Equal(["boss1", "boss2"], (await GetAsync(request.Id)).Lines.Select(l => l.ApprovedBy));

        // the screen's rowversion from before the approval is stale
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => ApproveAsync("boss3", request.Lines[0]));
    }

    [Fact]
    public async Task The_unapproved_view_and_count_follow_the_approvals()
    {
        var request = await RequestAsync();
        Task<IReadOnlyList<PurchaseRequestSummary>> Unapproved() => AsAsync(s => s.Get<PurchaseRequestDirectory>().SearchAsync(null, int.MaxValue, needsApprovalOnly: true));
        Assert.Contains(await Unapproved(), r => r.Id == request.Id);
        var before = await AsAsync(s => s.Get<PurchaseRequestDirectory>().CountPendingApprovalAsync());

        await ApproveAsync("boss1", request.Lines[0], request.Lines[1]);

        Assert.DoesNotContain(await Unapproved(), r => r.Id == request.Id);
        var after = await AsAsync(s => s.Get<PurchaseRequestDirectory>().CountPendingApprovalAsync());
        Assert.Equal((before.Requests - 1, before.Lines - 2), (after.Requests, after.Lines));
    }

    [Fact]
    public async Task An_unapproved_line_may_be_ordered_and_then_no_longer_waits_for_approval()
    {
        var request = await RequestAsync();
        await OrderAsync(request.Lines[0], 10m);

        var summary = await SummaryAsync(request);
        Assert.Equal((1, 0, 1), (summary.PendingApproval, summary.ApprovedCount, summary.OrderedCount));
        var line = (await GetAsync(request.Id)).Lines[0];
        Assert.False(line.NeedsApproval);
        Assert.Equal(10m, line.OrderedQuantity);
    }

    [Fact]
    public async Task Approval_is_cancelled_only_while_nothing_has_been_ordered()
    {
        var request = await RequestAsync();
        await ApproveAsync("boss1", request.Lines[0], request.Lines[1]);
        var approved = await GetAsync(request.Id);
        await OrderAsync(approved.Lines[0], 4m);
        approved = await GetAsync(request.Id);

        var ordered = await AsAsync(s => s.Get<PurchaseRequestRegistry>().CancelApprovalAsync(approved.Lines[0].Id, approved.Lines[0].RowVersion));
        Assert.False(ordered.Succeeded);
        Assert.True((await AsAsync(s => s.Get<PurchaseRequestRegistry>().CancelApprovalAsync(approved.Lines[1].Id, approved.Lines[1].RowVersion))).Succeeded);

        var after = await GetAsync(request.Id);
        Assert.Equal(["boss1", null], after.Lines.Select(l => l.ApprovedBy));
    }

    [Fact]
    public async Task Changing_the_quantity_or_material_of_an_approved_line_asks_for_approval_again()
    {
        var request = await RequestAsync(lines: 3);
        await ApproveAsync("boss1", [.. request.Lines]);
        var r = await GetAsync(request.Id);
        var other = await MaterialAsync();

        PurchaseRequestLineUpdate Edit(PurchaseRequestLineDto l, decimal quantity, int material)
            => new(l.Id, l.RowVersion, material, quantity, l.LineNo, null, null, l.UnitPrice, l.TankWeight);
        var saved = await AsAsync(s => s.Get<PurchaseRequestRegistry>().UpdateAsync(new PurchaseRequestUpdate(
            r.Id, r.RowVersion, r.RequestNo, r.RequestDate, r.DepartmentId, r.DesiredDate, "F", r.Reason, "แก้หมายเหตุ",
            [Edit(r.Lines[0], 10m, r.Lines[0].MaterialId), Edit(r.Lines[1], 11m, r.Lines[1].MaterialId), Edit(r.Lines[2], 10m, other)])));
        Assert.True(saved.Succeeded, string.Join(", ", saved.Errors));

        Assert.Equal(["boss1", null, null], (await GetAsync(r.Id)).Lines.Select(l => l.ApprovedBy));
    }
}
