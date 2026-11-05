using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data
{
    public class ApplicationDbContext: DbContext
    {

        public ApplicationDbContext()
        {

        }
        public  ApplicationDbContext(DbContextOptions<ApplicationDbContext>options) : base(options)
        {

        }

        public DbSet<Usuario> Usuario { get; set; }

     

       
     }
}
