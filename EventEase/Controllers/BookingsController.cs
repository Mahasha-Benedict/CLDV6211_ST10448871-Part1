using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using EventEase.Data;
using EventEase.Models;

namespace EventEase.Controllers
{
    public class BookingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BookingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var bookings = _context.Bookings
                .Include(b => b.Venue)
                .Include(b => b.Event);

            return View(await bookings.ToListAsync());
        }

        public IActionResult Create()
        {
            ViewBag.VenueId = new SelectList(_context.Venues.ToList(), "VenueId", "Name");
            ViewBag.EventId = new SelectList(_context.Events.ToList(), "EventId", "Name");

            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Booking booking)
        {
            Console.WriteLine("VenueId: " + booking.VenueId);
            Console.WriteLine("EventId: " + booking.EventId);

            // Load the event being booked
            var eventDetails = await _context.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.EventId == booking.EventId);

            if (eventDetails == null)
            {
                ModelState.AddModelError("", "Selected event does not exist.");
            }

            // Check for booking conflicts
            var existingBookings = await _context.Bookings
                .Include(b => b.Event)
                .Where(b => b.VenueId == booking.VenueId)
                .ToListAsync();

            bool isConflict = existingBookings.Any(b =>
                eventDetails.StartDate < b.Event.EndDate &&
                eventDetails.EndDate > b.Event.StartDate
            );

            if (isConflict)
            {
                ModelState.AddModelError("", "This venue is already booked for the selected time.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Only set IDs — don’t attach Event or Venue objects manually
                    _context.Add(booking);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex)
                {
                    Console.WriteLine("ERROR: " + ex.Message);
                    if (ex.InnerException != null)
                    {
                        Console.WriteLine("INNER: " + ex.InnerException.Message);
                    }

                    ModelState.AddModelError("", "Db error occurred. Check foreign keys.");
                }
            }

            // Reload dropdowns if validation fails
            ViewBag.VenueId = new SelectList(_context.Venues, "VenueId", "Name", booking.VenueId);
            ViewBag.EventId = new SelectList(_context.Events, "EventId", "Name", booking.EventId);

            return View(booking);
        }

    }
}
