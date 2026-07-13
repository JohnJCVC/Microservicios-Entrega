using Microsoft.EntityFrameworkCore;
using Api.Ordenes.Models;

namespace Api.Ordenes.Data;

public class OrdersDbContext : DbContext
{
    public OrdersDbContext(DbContextOptions<OrdersDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
}
