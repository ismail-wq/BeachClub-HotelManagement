using Hotel.Domain.Enums;
using Hotel.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Web.Controllers;

public class RoomsController(HotelDbContext db) : Controller
{
    public async Task<IActionResult> Index(
        DateTime? checkIn,
        DateTime? checkOut,
        int? capacity,
        decimal? maxPrice,
        string? sort = "recommended",
        int page = 1)
    {
        const int pageSize = 9;
        page = Math.Max(1, page);

        var query = db.Rooms
            .AsNoTracking()
            .Include(r => r.RoomType)
            .Where(r => r.IsActive);

        // Une recherche de disponibilité n'est appliquée que si les deux dates sont cohérentes.
        if (checkIn.HasValue && checkOut.HasValue)
        {
            var cin = checkIn.Value.Date;
            var cout = checkOut.Value.Date;
            if (cout > cin && cin > DateTime.Today)
            {
                query = query.Where(room => !db.Reservations.Any(res =>
                    res.RoomId == room.Id &&
                    res.Status != ReservationStatus.Cancelled &&
                    res.CheckIn < cout &&
                    res.CheckOut > cin));
            }
            else
            {
                ViewBag.DateWarning = "La période sélectionnée n'est pas valide. Choisissez une arrivée à partir de demain et un départ après l'arrivée.";
                checkIn = null;
                checkOut = null;
            }
        }
        else if (checkIn.HasValue || checkOut.HasValue)
        {
            ViewBag.DateWarning = "Veuillez renseigner les deux dates pour vérifier les disponibilités.";
            checkIn = null;
            checkOut = null;
        }

        if (capacity is > 0)
            query = query.Where(room => room.RoomType != null && room.RoomType.Capacity >= capacity.Value);

        if (maxPrice is > 0)
            query = query.Where(room => room.RoomType != null && room.RoomType.BasePricePerNight <= maxPrice.Value);

        sort = sort switch
        {
            "price-asc" => "price-asc",
            "price-desc" => "price-desc",
            "capacity-desc" => "capacity-desc",
            _ => "recommended"
        };

        query = sort switch
        {
            "price-asc" => query.OrderBy(r => r.RoomType!.BasePricePerNight).ThenBy(r => r.Number),
            "price-desc" => query.OrderByDescending(r => r.RoomType!.BasePricePerNight).ThenBy(r => r.Number),
            "capacity-desc" => query.OrderByDescending(r => r.RoomType!.Capacity).ThenBy(r => r.Number),
            _ => query.OrderBy(r => r.Number)
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.CheckIn = checkIn?.ToString("yyyy-MM-dd");
        ViewBag.CheckOut = checkOut?.ToString("yyyy-MM-dd");
        ViewBag.Capacity = capacity;
        ViewBag.MaxPrice = maxPrice;
        ViewBag.Sort = sort;
        ViewBag.Total = total;

        return View(items);
    }
}
