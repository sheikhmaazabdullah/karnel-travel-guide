using System;
using System.Collections.Generic;

namespace KarnelTravelGuide.Models
{
  public class AdminDashboardViewModel
  {
    public class BookingViewModel
    {
      public Guid Id { get; set; }
      public required string Title { get; set; }
      public required string UserName { get; set; }
      public decimal TotalCost { get; set; }
      public BookingStatus Status { get; set; }
    }

    public List<BookingViewModel> RecentBookings { get; set; } = new List<BookingViewModel>();
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int PendingUsers { get; set; }
    public int TotalBookings { get; set; }
    public int CompletedBookings { get; set; }
    public int TotalPackages { get; set; }
    public int TotalTouristPoints { get; set; }
    public decimal TotalRevenue { get; set; }
    public List<Country> Countries { get; set; } = new List<Country>();
    public List<City> Cities { get; set; } = new List<City>();
  }
}
