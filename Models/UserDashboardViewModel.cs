using System;
using System.Collections.Generic;

namespace KarnelTravelGuide.Models
{
  public class UserDashboardViewModel
  {
    public string UserName { get; set; } = string.Empty;
    public int TotalBookings { get; set; }
    public List<BookingDetailsViewModel> Bookings { get; set; } = new List<BookingDetailsViewModel>();
    public List<HotelBookingDetailsViewModel> HotelBookings { get; set; } = new List<HotelBookingDetailsViewModel>();
    public List<TransportationBookingDetailsViewModel> TransportationBookings { get; set; } = new List<TransportationBookingDetailsViewModel>();
    public List<RestaurantBookingDetailsViewModel> RestaurantBookings { get; set; } = new List<RestaurantBookingDetailsViewModel>();
    public List<ResortBookingDetailsViewModel> ResortBookings { get; set; } = new List<ResortBookingDetailsViewModel>();
  }

  public class BookingDetailsViewModel
  {
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // e.g., "Package"
    public string Name { get; set; } = string.Empty; // PackageName
    public string PackageName { get; set; } = string.Empty;
    public string HotelName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty; // City, Country
    public DateTime? CheckInDate { get; set; }
    public DateTime? CheckOutDate { get; set; }
    public decimal TotalCost { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
  }

  public class HotelBookingDetailsViewModel
  {
    public string HotelName { get; set; } = string.Empty;
    public string CityName { get; set; } = string.Empty;
    public DateTime CheckInDate { get; set; }
    public DateTime CheckOutDate { get; set; }
    public decimal TotalCost { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
  }

  public class TransportationBookingDetailsViewModel
  {
    public string ServiceName { get; set; } = string.Empty;
    public string StartPoint { get; set; } = string.Empty;
    public string EndPoint { get; set; } = string.Empty;
    public decimal DistanceKm { get; set; }
    public decimal TotalCost { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
  }

  public class RestaurantBookingDetailsViewModel
  {
    public string RestaurantName { get; set; } = string.Empty;
    public string CityName { get; set; } = string.Empty;
    public DateTime ReservationDate { get; set; }
    public int NumberOfGuests { get; set; }
    public decimal TotalCost { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
  }

  public class ResortBookingDetailsViewModel
  {
    public string ResortName { get; set; } = string.Empty;
    public string CityName { get; set; } = string.Empty;
    public DateTime CheckInDate { get; set; }
    public DateTime CheckOutDate { get; set; }
    public decimal TotalCost { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
  }
}
