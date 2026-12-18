using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StageFlow.Domain.Festival;
using StageFlow.Domain.Orders;
using StageFlow.Infrastructure.Identity;
using StageFlow.Infrastructure.Persistence.Configurations;

namespace StageFlow.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) 
    : IdentityDbContext<ApplicationUser,IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Festival> Festivals {get; set;}

    public DbSet<Stage> Stages {get; set;}

    public DbSet<Artist> Artists {get; set;}

    public DbSet<Performance> Performances {get; set;}

    public DbSet<TicketType> TicketTypes {get; set;}

    public DbSet<Order> Orders {get; set;}
    public DbSet<OrderItem> OrderItems {get; set;}

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new FestivalConfiguration());
        modelBuilder.ApplyConfiguration(new StageConfiguration());
        modelBuilder.ApplyConfiguration(new ArtistConfiguration());
        modelBuilder.ApplyConfiguration(new PerformanceConfiguration());
        modelBuilder.ApplyConfiguration(new TicketTypeConfiguration());
        modelBuilder.ApplyConfiguration(new OrderConfiguration());
        modelBuilder.ApplyConfiguration(new OrderItemConfiguration());
    }
} 