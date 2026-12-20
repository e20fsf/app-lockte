using Lockte.Prod.Data;
using Lockte.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Prod;

public sealed record QaSpecImportRow(string Name, string? Models, int? DocumentSequence, IReadOnlyList<QaMeasurePointInput> Points, IReadOnlyList<string> Defects);

/// <summary>A document type as the migration tool brings it (#129) with the specs found for it.</summary>
public sealed record QaDocumentTypeImport(
    string Code, string? Revision, string Name, string? DepartmentStep, string? SampleUnit, QaResultColumns ResultColumns, string? AttributeRanges, QaPageLayout PageLayout, string? Paper,
    IReadOnlyList<QaSpecImportRow> Specs);

/// <summary>The picture of the part for the spec named <paramref name="Name"/> (the report it came from).</summary>
public sealed record QaSpecImageRow(string Name, byte[] Data, string ContentType);

/// <summary>What <see cref="QaSpecImport.AttachImagesAsync"/> did: specs that got a picture, names with no spec, specs that kept the picture they had.</summary>
public sealed record QaSpecImageImportResult(IReadOnlyList<string> Attached, IReadOnlyList<string> NoSpec, IReadOnlyList<string> KeptExisting);

/// <summary>What is in the QA tables, counted back.</summary>
public sealed record QaSpecCounts(int Types, int Specs, int Points, int Defects);

/// <summary>
/// ย้ายข้อมูลสเปคตรวจ QA (#129) into the tables of #128. For the data-migration tool only, never registered in the web app: the specs are taken as the tool extracted them (the checks are the tool's),
/// with no row-by-row history (#39). Deleting loads again only the document types and specs — the table of sample sizes is reference data and is left alone.
/// </summary>
public sealed class QaSpecImport(ProdDbContext db, AuditScope audit)
{
    public async Task DeleteAllAsync()
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.QaMeasurePoints.ExecuteDeleteAsync();
        await db.QaDefects.ExecuteDeleteAsync();
        await db.QaModelSpecs.ExecuteDeleteAsync();
        await db.QaDocumentTypes.ExecuteDeleteAsync();
        await transaction.CommitAsync();
    }

    public async Task AddAsync(IEnumerable<QaDocumentTypeImport> types)
    {
        using (audit.SuppressRowChanges())
            foreach (var batch in types.Chunk(20))
            {
                foreach (var t in batch)
                {
                    var type = new QaDocumentType
                    {
                        Code = t.Code, Revision = t.Revision, Name = t.Name, DepartmentStep = t.DepartmentStep, SampleUnit = t.SampleUnit, ResultColumns = t.ResultColumns,
                        AttributeRanges = t.AttributeRanges, PageLayout = t.PageLayout, Paper = t.Paper,
                    };
                    db.QaDocumentTypes.Add(type);
                    foreach (var s in t.Specs)
                        db.QaModelSpecs.Add(new QaModelSpec
                        {
                            DocumentType = type, Name = s.Name, Models = s.Models, DocumentSequence = s.DocumentSequence,
                            Points = s.Points.Select((p, i) => new QaMeasurePoint { Sequence = i + 1, PointNo = p.PointNo, Description = p.Description, Standard = p.Standard }).ToList(),
                            Defects = s.Defects.Select((d, i) => new QaDefect { Sequence = i + 1, Name = d }).ToList(),
                        });
                }
                await db.SaveChangesAsync();
                db.ChangeTracker.Clear();
            }
    }

    public async Task<QaSpecCounts> GetCountsAsync()
        => new(await db.QaDocumentTypes.CountAsync(), await db.QaModelSpecs.CountAsync(), await db.QaMeasurePoints.CountAsync(), await db.QaDefects.CountAsync());

    /// <summary>
    /// รูปชิ้นงานจากรายงานเดิม: puts each picture on every spec of that name that has none. A spec that already has a picture keeps it (the QA may have changed it), unless
    /// <paramref name="replace"/>. Returns the names it gave a picture, the names with no spec, and the names that kept theirs.
    /// </summary>
    public async Task<QaSpecImageImportResult> AttachImagesAsync(IReadOnlyList<QaSpecImageRow> images, bool replace = false)
    {
        var byName = images.GroupBy(i => i.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Last(), StringComparer.Ordinal);
        var specs = await db.QaModelSpecs.Where(s => byName.Keys.Contains(s.Name)).ToListAsync();
        var attached = new List<string>();
        var kept = new List<string>();
        foreach (var spec in specs.OrderBy(s => s.Name, StringComparer.Ordinal))
        {
            if (spec.ImageData is not null && !replace) { kept.Add(spec.Name); continue; }
            var image = byName[spec.Name];
            spec.ImageData = image.Data;
            spec.ImageContentType = image.ContentType;
            attached.Add(spec.Name);
        }
        await db.SaveChangesAsync();
        var found = specs.Select(s => s.Name).ToHashSet(StringComparer.Ordinal);
        return new QaSpecImageImportResult(attached, byName.Keys.Where(n => !found.Contains(n)).Order(StringComparer.Ordinal).ToList(), kept);
    }

    /// <summary>How many specs of these names have a picture now — to count back.</summary>
    public async Task<int> CountWithImageAsync(IReadOnlyCollection<string> names)
        => await db.QaModelSpecs.CountAsync(s => names.Contains(s.Name) && s.ImageData != null);

    /// <summary>The names of the specs in the database — to count back per group.</summary>
    public async Task<IReadOnlyList<string>> GetSpecNamesAsync() => await db.QaModelSpecs.AsNoTracking().Select(s => s.Name).ToListAsync();
}
