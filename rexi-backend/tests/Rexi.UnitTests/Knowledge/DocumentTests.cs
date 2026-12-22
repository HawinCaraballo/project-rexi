using Rexi.Domain.Knowledge;

namespace Rexi.UnitTests.Knowledge;

public class DocumentTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 10, 0, 0, TimeSpan.FromHours(-5));

    private static DocumentVersion V(KnowledgeDocument d, string label) =>
        new() { DocumentId = d.Id, Label = label, EffectiveFrom = new DateOnly(2027, 3, 1), FileKey = $"k/{label}.pdf", FileName = $"{label}.pdf", SizeBytes = 10, UploadedAt = Now, UploadedBy = "Ana" };

    [Fact]
    public void Una_version_nueva_deja_la_anterior_en_el_historial()
    {
        var d = new KnowledgeDocument { ComplexId = Guid.NewGuid(), Title = "Reglamento", Kind = DocumentKind.Regulation, CreatedAt = Now, UpdatedAt = Now };
        d.Versions.Add(V(d, "v3"));
        Assert.Equal("v3", d.CurrentVersion!.Label);
        Assert.True(d.Supersede(Now));
        d.Versions.Add(V(d, "v4"));
        Assert.Equal("v4", d.CurrentVersion!.Label);
        Assert.Single(d.Versions, v => v.Current);
        Assert.Equal(2, d.Versions.Count);
    }

    [Fact]
    public void Un_documento_retirado_no_recibe_versiones_ni_se_retira_dos_veces()
    {
        var d = new KnowledgeDocument { ComplexId = Guid.NewGuid(), Title = "Manual", Kind = DocumentKind.Manual, CreatedAt = Now, UpdatedAt = Now };
        Assert.True(d.Retire(Now));
        Assert.False(d.Retire(Now));
        Assert.False(d.Supersede(Now));
        Assert.True(d.Retired);
        Assert.Equal(Now, d.RetiredAt);
    }
}
