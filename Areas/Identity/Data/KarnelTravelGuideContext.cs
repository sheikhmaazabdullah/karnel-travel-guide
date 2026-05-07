using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using KarnelTravelGuide.Models;

namespace KarnelTravelGuide.Areas.Identity.Data
{
  public class KarnelTravelGuideUser : IdentityUser
  {
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Gender { get; set; }
    public string? UserType { get; set; }
    public string? ProfilePicture { get; set; }
    public bool IsApproved { get; set; }
    public string? PendingUserType { get; set; }
    public string? BusinessName { get; set; }
    public string? BusinessType { get; set; }
    public string? Website { get; set; }
    public string? Address { get; set; }
    public string? Bio { get; set; }
    public string? LicenseNumber { get; set; }
    public string? BankDetails { get; set; }
    public string? NIC { get; set; }
    public string? Passport { get; set; }
    public string? Photo { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string Name => $"{FirstName} {LastName}";
    public decimal TotalEarnings { get; set; }
  }

  public class KarnelTravelGuideContext : IdentityDbContext<KarnelTravelGuideUser>
  {
    public KarnelTravelGuideContext(DbContextOptions<KarnelTravelGuideContext> options)
        : base(options)
    {
    }

    public DbSet<Booking> Bookings { get; set; }
    public DbSet<Country> Countries { get; set; }
    public DbSet<City> Cities { get; set; }
    public DbSet<TouristPoint> TouristPoints { get; set; }
    public DbSet<Package> Packages { get; set; }
    public DbSet<PackageTouristPoint> PackageTouristPoints { get; set; }
    public DbSet<TransportationService> TransportationServices { get; set; }
    public DbSet<TransportationBooking> TransportationBookings { get; set; }
    public DbSet<TouristPointLike> TouristPointLikes { get; set; }
    public DbSet<Hotel> Hotels { get; set; }
    public DbSet<HotelBooking> HotelBookings { get; set; }
    public DbSet<Restaurant> Restaurants { get; set; }
    public DbSet<RestaurantBooking> RestaurantBookings { get; set; }
    public DbSet<Resort> Resorts { get; set; }
    public DbSet<ResortBooking> ResortBookings { get; set; }
    public DbSet<Feedback> Feedbacks { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
      base.OnModelCreating(builder);
      builder.Entity<KarnelTravelGuideUser>().ToTable("Users");
      builder.Entity<IdentityRole>().ToTable("Roles");
      builder.Entity<IdentityUserRole<string>>().ToTable("UserRoles");

      // Configure decimal properties
      builder.Entity<KarnelTravelGuideUser>()
          .Property(u => u.TotalEarnings)
          .HasColumnType("decimal(18,2)");

      builder.Entity<Booking>()
          .Property(b => b.TotalCost)
          .HasColumnType("decimal(18,2)");

      builder.Entity<Package>()
          .Property(p => p.Price)
          .HasColumnType("decimal(18,2)");

      builder.Entity<TransportationBooking>()
          .Property(tb => tb.TotalCost)
          .HasColumnType("decimal(18,2)");

      builder.Entity<Hotel>()
          .Property(h => h.PricePerNight)
          .HasColumnType("decimal(18,2)");

      builder.Entity<HotelBooking>()
          .Property(hb => hb.TotalCost)
          .HasColumnType("decimal(18,2)");

      builder.Entity<Restaurant>()
          .Property(r => r.PriceRange)
          .HasColumnType("decimal(18,2)");

      builder.Entity<RestaurantBooking>()
          .Property(rb => rb.TotalCost)
          .HasColumnType("decimal(18,2)");

      builder.Entity<Resort>()
          .Property(r => r.PricePerNight)
          .HasColumnType("decimal(18,2)");

      builder.Entity<ResortBooking>()
          .Property(rb => rb.TotalCost)
          .HasColumnType("decimal(18,2)");

      builder.Entity<TransportationService>()
          .Property(ts => ts.RatePerKm)
          .HasColumnType("decimal(18,2)");

      // Configure Feedback
      builder.Entity<Feedback>()
          .Property(f => f.Id)
          .HasDefaultValueSql("NEWID()");

      builder.Entity<Feedback>()
          .Property(f => f.Name)
          .IsRequired()
          .HasMaxLength(100);

      builder.Entity<Feedback>()
          .Property(f => f.Email)
          .IsRequired()
          .HasMaxLength(100);

      builder.Entity<Feedback>()
          .Property(f => f.Subject)
          .IsRequired()
          .HasMaxLength(200);

      builder.Entity<Feedback>()
          .Property(f => f.Message)
          .IsRequired()
          .HasMaxLength(1000);

      builder.Entity<Feedback>()
          .Property(f => f.CreatedAt)
          .HasDefaultValueSql("GETUTCDATE()");

      // Relationships
      builder.Entity<City>()
          .HasOne(c => c.Country)
          .WithMany(c => c.Cities)
          .HasForeignKey(c => c.CountryId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<TouristPoint>()
          .HasOne(t => t.City)
          .WithMany(c => c.TouristPoints)
          .HasForeignKey(t => t.CityId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<Package>()
          .HasOne(p => p.Guider)
          .WithMany()
          .HasForeignKey(p => p.GuiderId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<PackageTouristPoint>()
          .HasKey(pt => new { pt.PackageId, pt.TouristPointId });

      builder.Entity<PackageTouristPoint>()
          .HasOne(pt => pt.Package)
          .WithMany(p => p.PackageTouristPoints)
          .HasForeignKey(pt => pt.PackageId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<PackageTouristPoint>()
          .HasOne(pt => pt.TouristPoint)
          .WithMany()
          .HasForeignKey(pt => pt.TouristPointId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<TransportationService>()
          .HasOne(ts => ts.Guider)
          .WithMany()
          .HasForeignKey(ts => ts.GuiderId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<TransportationBooking>()
          .HasOne(tb => tb.User)
          .WithMany()
          .HasForeignKey(tb => tb.UserId)
          .OnDelete(DeleteBehavior.NoAction);

      builder.Entity<TransportationBooking>()
          .HasOne(tb => tb.Guider)
          .WithMany()
          .HasForeignKey(tb => tb.GuiderId)
          .OnDelete(DeleteBehavior.NoAction);

      builder.Entity<TransportationBooking>()
          .HasOne(tb => tb.TransportationService)
          .WithMany(ts => ts.TransportationBookings)
          .HasForeignKey(tb => tb.TransportationServiceId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<TouristPointLike>()
          .HasOne(tl => tl.TouristPoint)
          .WithMany(t => t.Likes)
          .HasForeignKey(tl => tl.TouristPointId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<TouristPointLike>()
          .HasOne(tl => tl.User)
          .WithMany()
          .HasForeignKey(tl => tl.UserId)
          .OnDelete(DeleteBehavior.NoAction);

      builder.Entity<Booking>()
          .HasOne(b => b.Package)
          .WithMany(p => p.Bookings)
          .HasForeignKey(b => b.PackageId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<Booking>()
          .HasOne(b => b.User)
          .WithMany()
          .HasForeignKey(b => b.UserId)
          .OnDelete(DeleteBehavior.NoAction);

      builder.Entity<Hotel>()
          .HasOne(h => h.Vendor)
          .WithMany()
          .HasForeignKey(h => h.VendorId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<Hotel>()
          .HasOne(h => h.City)
          .WithMany()
          .HasForeignKey(h => h.CityId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<HotelBooking>()
          .HasOne(hb => hb.User)
          .WithMany()
          .HasForeignKey(hb => hb.UserId)
          .OnDelete(DeleteBehavior.NoAction);

      builder.Entity<HotelBooking>()
          .HasOne(hb => hb.Hotel)
          .WithMany()
          .HasForeignKey(hb => hb.HotelId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<Restaurant>()
          .HasOne(r => r.Vendor)
          .WithMany()
          .HasForeignKey(r => r.VendorId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<Restaurant>()
          .HasOne(r => r.City)
          .WithMany()
          .HasForeignKey(r => r.CityId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<RestaurantBooking>()
          .HasOne(rb => rb.User)
          .WithMany()
          .HasForeignKey(rb => rb.UserId)
          .OnDelete(DeleteBehavior.NoAction);

      builder.Entity<RestaurantBooking>()
          .HasOne(rb => rb.Restaurant)
          .WithMany()
          .HasForeignKey(rb => rb.RestaurantId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<Resort>()
          .HasOne(r => r.Vendor)
          .WithMany()
          .HasForeignKey(r => r.VendorId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<Resort>()
          .HasOne(r => r.City)
          .WithMany()
          .HasForeignKey(r => r.CityId)
          .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<ResortBooking>()
          .HasOne(rb => rb.User)
          .WithMany()
          .HasForeignKey(rb => rb.UserId)
          .OnDelete(DeleteBehavior.NoAction);

      builder.Entity<ResortBooking>()
          .HasOne(rb => rb.Resort)
          .WithMany()
          .HasForeignKey(rb => rb.ResortId)
          .OnDelete(DeleteBehavior.Cascade);
    }
  }
}
