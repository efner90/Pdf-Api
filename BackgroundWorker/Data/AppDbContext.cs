using Microsoft.EntityFrameworkCore;
using Shared.Models;

namespace BackgroundWorker.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<PdfDocument> PdfDocuments { get; set; }
    }
}