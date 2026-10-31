using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data
{
    public class AplicationDbContext: DbContext
    {

        public AplicationDbContext()
        {

        }

        public  AplicationDbContext(DbContextOptions<AplicationDbContext>options) : base(options)
        {

        }

        public DbSet<Models.Entidades.Producto> Producto { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            
        }
     }
}
