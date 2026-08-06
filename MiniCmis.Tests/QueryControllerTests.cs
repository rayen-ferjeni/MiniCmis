using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniCmis.Api.Controllers;
using MiniCmis.Api.Data;
using MiniCmis.Domain.Models.Dto;
using MiniCmis.Domain.Models.Entities;
using System.Text.Json;

namespace MiniCmis.Tests;

public class QueryControllerTests
{
    private static MiniCmisDbContext CreateSeededDb()
    {
        var options = new DbContextOptionsBuilder<MiniCmisDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new MiniCmisDbContext(options);

        db.ObjectTypes.AddRange(
            new ObjectType { Id = "cmis:document", BaseType = "cmis:document", ParentTypeId = null, DisplayName = "Document" },
            new ObjectType { Id = "cmis:folder", BaseType = "cmis:folder", ParentTypeId = null, DisplayName = "Folder" },
            new ObjectType { Id = "spf:convention", BaseType = "cmis:document", ParentTypeId = "cmis:document", DisplayName = "Convention" });

        db.PropertyDefinitions.AddRange(
            new PropertyDefinition { Id = "spf:program", TypeId = "spf:convention", LocalName = "program", DataType = "string", Cardinality = "single", Updatability = "readwrite", Required = false, Queryable = true },
            new PropertyDefinition { Id = "spf:idEmprunt", TypeId = "spf:convention", LocalName = "idEmprunt", DataType = "integer", Cardinality = "single", Updatability = "readwrite", Required = false, Queryable = true },
            new PropertyDefinition { Id = "spf:dateSignature", TypeId = "spf:convention", LocalName = "dateSignature", DataType = "datetime", Cardinality = "single", Updatability = "readwrite", Required = false, Queryable = true });

        db.CmisObjects.AddRange(
            new CmisObject
            {
                Id = "da7fb37a-85b6-4953-8651-ceede05f2bd1.pdf",
                TypeId = "spf:convention",
                Name = "XA006-3327K-Contrat.pdf",
                ParentFolderId = "folder-root",
                BaseType = "document",
                ContentStreamRef = "uploads/XA006.pdf",
                MimeType = "application/pdf",
                Length = 625,
                CreatedDate = new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc),
                ModifiedDate = new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc)
            },
            new CmisObject
            {
                Id = "cc3613d1-1a24-47ac-b3aa-48b6418fa6d2.pdf",
                TypeId = "spf:convention",
                Name = "NOTIF SC TJO2.pdf",
                ParentFolderId = "folder-root",
                BaseType = "document",
                ContentStreamRef = "uploads/NOTIF.pdf",
                MimeType = "application/pdf",
                Length = 447139,
                CreatedDate = new DateTime(2026, 7, 2, 12, 0, 0, DateTimeKind.Utc),
                ModifiedDate = new DateTime(2026, 7, 2, 12, 0, 0, DateTimeKind.Utc)
            });

        db.ObjectProperties.Add(new ObjectProperty
        {
            ObjectId = "da7fb37a-85b6-4953-8651-ceede05f2bd1.pdf",
            PropertyDefId = "spf:idEmprunt",
            Value = "1"
        });

        db.SaveChanges();
        return db;
    }

    private static QueryResult Run(MiniCmisDbContext db, string statement, int? maxItems = null, int? skipCount = null)
    {
        var result = new QueryController(db).Query(statement, null, maxItems, skipCount);
        var ok = Assert.IsType<OkObjectResult>(result);
        return Assert.IsType<QueryResult>(ok.Value);
    }

    [Fact]
    public void SelectAll_ReturnsBrowserBindingPayload()
    {
        using var db = CreateSeededDb();

        var result = Run(db, "SELECT * FROM spf:convention");

        Assert.Equal(2, result.NumItems);
        Assert.Equal(2, result.Results.Count);
        Assert.False(result.HasMoreItems);
        Assert.All(result.Results, row => Assert.True(row.ExactACL));

        var properties = result.Results[0].Properties;

        // Propriétés système du type de base cmis:document.
        Assert.Equal("da7fb37a-85b6-4953-8651-ceede05f2bd1.pdf", properties["cmis:objectId"].Value);
        Assert.Equal("cmis:document", properties["cmis:baseTypeId"].Value);
        Assert.Equal("spf:convention", properties["cmis:objectTypeId"].Value);
        Assert.Equal("admin", properties["cmis:createdBy"].Value);
        Assert.Equal(625L, properties["cmis:contentStreamLength"].Value);
        Assert.Equal("application/pdf", properties["cmis:contentStreamMimeType"].Value);
        Assert.Equal(false, properties["cmis:isImmutable"].Value);
        Assert.Equal(true, properties["cmis:isLatestVersion"].Value);
        Assert.Null(properties["cmis:checkinComment"].Value);

        // Les dates sont exprimées en millisecondes depuis l'epoch.
        var creationDate = properties["cmis:creationDate"];
        Assert.Equal("datetime", creationDate.Type);
        Assert.Equal(1782907200000L, creationDate.Value);   // 2026-07-01T12:00:00Z
        Assert.Equal("1782907200000", properties["cmis:changeToken"].Value);

        // Métadonnées d'une propriété système.
        var name = properties["cmis:name"];
        Assert.Equal("cmis:name", name.Id);
        Assert.Equal("cmis:name", name.LocalName);
        Assert.Equal("Name", name.DisplayName);
        Assert.Equal("cmis:name", name.QueryName);
        Assert.Equal("string", name.Type);
        Assert.Equal("single", name.Cardinality);

        // Propriété métier renseignée.
        var idEmprunt = properties["spf:idEmprunt"];
        Assert.Equal("spf:idEmprunt", idEmprunt.Id);
        Assert.Equal("idEmprunt", idEmprunt.LocalName);
        Assert.Equal("spf:idEmprunt", idEmprunt.QueryName);
        Assert.Equal("integer", idEmprunt.Type);
        Assert.Equal(1L, idEmprunt.Value);

        // Propriété métier déclarée mais sans valeur : présente avec value null.
        Assert.True(properties.ContainsKey("spf:program"));
        Assert.Null(properties["spf:program"].Value);

        // Les propriétés multi-valuées gardent leur cardinalité.
        Assert.Equal("multi", properties["cmis:secondaryObjectTypeIds"].Cardinality);
    }

    [Fact]
    public void SerializedPayload_MatchesExpectedShape()
    {
        using var db = CreateSeededDb();

        var json = JsonSerializer.Serialize(
            Run(db, "SELECT * FROM spf:convention"),
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal(2, root.GetProperty("numItems").GetInt32());
        Assert.False(root.GetProperty("hasMoreItems").GetBoolean());

        var firstRow = root.GetProperty("results")[0];
        Assert.True(firstRow.GetProperty("exactACL").GetBoolean());

        var property = firstRow.GetProperty("properties").GetProperty("cmis:objectTypeId");
        Assert.Equal("cmis:objectTypeId", property.GetProperty("id").GetString());
        Assert.Equal("Object Type Id", property.GetProperty("displayName").GetString());
        Assert.Equal("id", property.GetProperty("type").GetString());
        Assert.Equal("spf:convention", property.GetProperty("value").GetString());
    }

    [Fact]
    public void Where_FiltersOnSystemAndCustomProperties()
    {
        using var db = CreateSeededDb();

        Assert.Equal(1, Run(db, "SELECT * FROM spf:convention WHERE spf:idEmprunt = 1").NumItems);
        Assert.Equal(1, Run(db, "SELECT * FROM spf:convention WHERE idEmprunt > 0").NumItems);
        Assert.Equal(0, Run(db, "SELECT * FROM spf:convention WHERE spf:idEmprunt > 10").NumItems);
        Assert.Equal(1, Run(db, "SELECT * FROM spf:convention WHERE spf:idEmprunt IS NULL").NumItems);
        Assert.Equal(2, Run(db, "SELECT * FROM spf:convention WHERE cmis:name LIKE '%.pdf'").NumItems);
        Assert.Equal(1, Run(db, "SELECT * FROM spf:convention WHERE cmis:name LIKE 'NOTIF%'").NumItems);
        Assert.Equal(1, Run(db, "SELECT * FROM spf:convention WHERE cmis:contentStreamLength > 1000 AND cmis:name LIKE '%.pdf'").NumItems);
    }

    [Fact]
    public void Select_LimitsReturnedProperties()
    {
        using var db = CreateSeededDb();

        var properties = Run(db, "SELECT cmis:objectId, cmis:name, spf:idEmprunt FROM spf:convention").Results[0].Properties;

        Assert.Equal(new[] { "cmis:objectId", "cmis:name", "spf:idEmprunt" }.Order(), properties.Keys.Order());
    }

    [Fact]
    public void OrderByAndPaging_AreApplied()
    {
        using var db = CreateSeededDb();

        var descending = Run(db, "SELECT * FROM spf:convention ORDER BY cmis:contentStreamLength DESC");
        Assert.Equal(447139L, descending.Results[0].Properties["cmis:contentStreamLength"].Value);

        var firstPage = Run(db, "SELECT * FROM spf:convention ORDER BY cmis:name", maxItems: 1);
        Assert.Equal(2, firstPage.NumItems);
        Assert.Single(firstPage.Results);
        Assert.True(firstPage.HasMoreItems);

        var secondPage = Run(db, "SELECT * FROM spf:convention ORDER BY cmis:name", maxItems: 1, skipCount: 1);
        Assert.Single(secondPage.Results);
        Assert.False(secondPage.HasMoreItems);
    }

    [Fact]
    public void UnknownTypeOrProperty_ReturnsBadRequest()
    {
        using var db = CreateSeededDb();
        var controller = new QueryController(db);

        Assert.IsType<BadRequestObjectResult>(controller.Query("SELECT * FROM spf:inconnu", null, null, null));
        Assert.IsType<BadRequestObjectResult>(controller.Query("SELECT * FROM spf:convention WHERE spf:inconnu = 1", null, null, null));
        Assert.IsType<BadRequestObjectResult>(controller.Query("DELETE FROM spf:convention", null, null, null));
    }

    [Fact]
    public void FolderType_ExposesFolderSystemProperties()
    {
        using var db = CreateSeededDb();

        db.CmisObjects.AddRange(
            new CmisObject { Id = "folder-root", TypeId = "cmis:folder", Name = "root", ParentFolderId = null, BaseType = "folder", CreatedDate = DateTime.UtcNow, ModifiedDate = DateTime.UtcNow },
            new CmisObject { Id = "folder-1", TypeId = "cmis:folder", Name = "Contrats", ParentFolderId = "folder-root", BaseType = "folder", CreatedDate = DateTime.UtcNow, ModifiedDate = DateTime.UtcNow });
        db.SaveChanges();

        var properties = Run(db, "SELECT * FROM cmis:folder WHERE cmis:name = 'Contrats'").Results[0].Properties;

        Assert.Equal("cmis:folder", properties["cmis:baseTypeId"].Value);
        Assert.Equal("folder-root", properties["cmis:parentId"].Value);
        Assert.Equal("/Contrats", properties["cmis:path"].Value);
        Assert.False(properties.ContainsKey("cmis:contentStreamLength"));
    }
}
