using Microsoft.EntityFrameworkCore;
using Shared.Models;

namespace ApiGateway
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<PdfDocument> PdfDocuments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PdfDocument>().ToTable("PdfDocuments");
    }
    }
}