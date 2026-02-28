using Microsoft.EntityFrameworkCore;

namespace PersistenceTests;

public interface ISampleDbContext1
{
    DbSet<Item> Items { get; set; }
}

public interface ISampleDbContext2
{
    DbSet<Item> Items { get; set; }
}

public class SampleDbContext : DbContext, ISampleDbContext1, ISampleDbContext2
{
    public SampleDbContext(DbContextOptions<SampleDbContext> options) : base(options)
    {
    }

    public DbSet<Item> Items { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Your normal EF Core mapping
        modelBuilder.Entity<Item>(map =>
        {
            map.ToTable("items");
            map.HasKey(x => x.Id);
            map.Property(x => x.Name);
        });
    }
}

public class Item
{
    public Guid Id { get; set; }
    public string Name { get; set; }
}
