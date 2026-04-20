using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace GlobalCommonSearch.Models
{
    public class DbContent : DbContext
    {
        public DbSet<GlobalSearchIndex> GlobalSearchIndex { get; set; }

        //public DbContent(DbContextOptions<DbContext> options) : base(options) { }

        public DbContent()
        {

        }

        public DbContent(DbContextOptions<DbContent> options) : base(options)
        {

        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            //modelBuilder.Entity<GlobalSearchIndex>(entity =>
            //{
            //    entity.ToTable("GlobalSearchIndex");
            //    entity.HasKey(x => x.Id);

            //    entity.Property(x => x.ModuleName).HasMaxLength(200).IsRequired();
            //    entity.Property(x => x.DisplayText).HasMaxLength(500).IsRequired();
            //    entity.Property(x => x.RouteUrl).HasMaxLength(500);
            //    entity.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
            //    entity.Property(x => x.EntityId).HasMaxLength(100);

            //    // Performance indexes
            //    entity.HasIndex(x => x.ModuleName);
            //    entity.HasIndex(x => x.DisplayText);
            //    entity.HasIndex(x => x.EntityId);
            //    entity.HasIndex(x => x.IsActive);
            //    entity.HasIndex(x => new { x.IsActive, x.Priority });
            //});
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer(@"Data Source=DESKTOP-FC9RPA0\SQLEXPRESS; Initial Catalog=GlobalSearch; User Id=REDDY; Password=12345;Encrypt=True;TrustServerCertificate=True;");
        }
    }
}
