using Microsoft.EntityFrameworkCore;
using MiniCmis.Domain.Models.Entities;


namespace MiniCmis.Api.Data;

public class MiniCmisDbContext : DbContext
{
    public MiniCmisDbContext(DbContextOptions<MiniCmisDbContext> options) : base(options) { }

    public DbSet<ObjectType> ObjectTypes { get; set; }
    public DbSet<PropertyDefinition> PropertyDefinitions { get; set; }
    public DbSet<CmisObject> CmisObjects { get; set; }
    public DbSet<ObjectProperty> ObjectProperties { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // --- ObjectType : auto-référence pour l'héritage ---
        modelBuilder.Entity<ObjectType>()
            .HasOne(t => t.ParentType)
            .WithMany()
            .HasForeignKey(t => t.ParentTypeId) //chaque parent a plusieurs enfants, mais chaque enfant n'a qu'un seul parent
            .OnDelete(DeleteBehavior.Restrict);   // empêche de supprimer un type parent utilisé

        // --- CmisObject : auto-référence pour l'arborescence des dossiers ---
        modelBuilder.Entity<CmisObject>()
            .HasOne<CmisObject>()
            .WithMany()
            .HasForeignKey(o => o.ParentFolderId)
            .OnDelete(DeleteBehavior.Restrict);

        // --- ObjectProperty : unicité (ObjectId, PropertyDefId) ---
        modelBuilder.Entity<ObjectProperty>()
            .HasIndex(p => new { p.ObjectId, p.PropertyDefId })
            .IsUnique();
    }
}