using System;
using System.Collections.Generic;

namespace ZigZig.Cinema.Models;

public partial class Booking
{
    public int BookingId { get; set; }

    public int? UserId { get; set; }

    public DateTime? BookingDate { get; set; }

    public decimal TotalPrice { get; set; }

    public string Status { get; set; } = null!;

    public string? Qrcode { get; set; }

    public string? Seats { get; set; }

    public string? PaymentMethod { get; set; }

    public decimal TotalAmount { get; set; }

    public DateTime BookingTime { get; set; }

    public int ShowtimeId { get; set; }

    public virtual ICollection<BookingDetail> BookingDetails { get; set; } = new List<BookingDetail>();

    public virtual Showtime Showtime { get; set; } = null!;

    public virtual User? User { get; set; }
}
