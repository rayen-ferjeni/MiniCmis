using Microsoft.EntityFrameworkCore;
using MiniCmis.Api.Data;
using MiniCmis.Api.Models.Entities;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddDbContext<MiniCmisDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MiniCmisDbContext>();

    if (!db.ObjectTypes.Any())
    {
        var docType = new ObjectType { Id = "cmis:document", BaseType = "cmis:document", ParentTypeId = null, DisplayName = "Document" };
        var folderType = new ObjectType { Id = "cmis:folder", BaseType = "cmis:folder", ParentTypeId = null, DisplayName = "Folder" };
        var contractType = new ObjectType { Id = "Contract", BaseType = "cmis:document", ParentTypeId = "cmis:document", DisplayName = "Contract" };

        db.ObjectTypes.AddRange(docType, folderType, contractType);

        db.PropertyDefinitions.AddRange(
            new PropertyDefinition { Id = "Contract_ContractRef", TypeId = "Contract", LocalName = "ContractRef", DataType = "string", Cardinality = "single", Updatability = "readwrite", Required = true, Queryable = true },
            new PropertyDefinition { Id = "Contract_Amount", TypeId = "Contract", LocalName = "Amount", DataType = "decimal", Cardinality = "single", Updatability = "readwrite", Required = true, Queryable = true }
        );

        db.CmisObjects.Add(new CmisObject { Id = "folder-root", TypeId = "cmis:folder", Name = "root", ParentFolderId = null, BaseType = "folder", CreatedDate = DateTime.UtcNow, ModifiedDate = DateTime.UtcNow });

        db.SaveChanges();
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
