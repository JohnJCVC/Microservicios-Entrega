using Microsoft.EntityFrameworkCore;
using Api.Facturacion.Models;

namespace Api.Facturacion.Data;

public class BillingDbContext : DbContext
{
    public BillingDbContext(DbContextOptions<BillingDbContext> options) : base(options)
    {
    }

    public DbSet<ProcessedProduct> ProcessedProducts => Set<ProcessedProduct>();
}
