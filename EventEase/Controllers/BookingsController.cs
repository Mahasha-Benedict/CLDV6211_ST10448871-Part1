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

        // GET: Bookings
        public async Task<IActionResult> Index()
        {
            var bookings = _context.Bookings
                .Include(b => b.Venue)
                .Include(b => b.Event)
                .OrderByDescending(b => b.BookingDate);

            return View(await bookings.ToListAsync());
        }

        // GET: Bookings/Create
        public IActionResult Create()
        {
            // Load venues and events for dropdowns
            ViewBag.VenueId = new SelectList(_context.Venues.ToList(), "VenueId", "Name");
            ViewBag.EventId = new SelectList(_context.Events.ToList(), "EventId", "Name");

            // Create a new booking with default booking date
            var booking = new Booking
            {
                BookingDate = DateTime.Now
            };

            return View(booking);
        }

        // POST: Bookings/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Booking booking)
        {
            // Log the values for debugging
            Console.WriteLine($"VenueId: {booking.VenueId}, EventId: {booking.EventId}, BookingDate: {booking.BookingDate}");

            // Check if venue exists
            var venueExists = await _context.Venues.AnyAsync(v => v.VenueId == booking.VenueId);
            if (!venueExists)
            {
                ModelState.AddModelError("VenueId", "Selected venue does not exist.");
            }

            // Check if event exists
            var eventExists = await _context.Events.AnyAsync(e => e.EventId == booking.EventId);
            if (!eventExists)
            {
                ModelState.AddModelError("EventId", "Selected event does not exist.");
            }

            // Load the event details for conflict checking
            var eventDetails = await _context.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.EventId == booking.EventId);

            if (eventDetails != null && venueExists)
            {
                // Check for booking conflicts at the same venue with overlapping event times
                var conflictingBookings = await _context.Bookings
                    .Include(b => b.Event)
                    .Where(b => b.VenueId == booking.VenueId)
                    .ToListAsync();

                bool hasConflict = conflictingBookings.Any(b =>
                    b.Event != null &&
                    eventDetails.StartDate < b.Event.EndDate &&
                    eventDetails.EndDate > b.Event.StartDate
                );

                if (hasConflict)
                {
                    ModelState.AddModelError("", "This venue is already booked for an event during this time period.");
                }
            }

            // Check if booking date is provided
            if (booking.BookingDate == default)
            {
                ModelState.AddModelError("BookingDate", "Booking date is required.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Ensure we're not trying to attach existing entities
                    booking.Venue = null;
                    booking.Event = null;

                    _context.Add(booking);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Booking created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex)
                {
                    Console.WriteLine($"ERROR: {ex.Message}");
                    if (ex.InnerException != null)
                    {
                        Console.WriteLine($"INNER ERROR: {ex.InnerException.Message}");

                        // Check for specific foreign key error
                        if (ex.InnerException.Message.Contains("FOREIGN KEY"))
                        {
                            ModelState.AddModelError("", "Foreign key constraint failed. Please ensure the selected venue and event exist.");
                        }
                        else
                        {
                            ModelState.AddModelError("", $"Database error: {ex.InnerException.Message}");
                        }
                    }
                    else
                    {
                        ModelState.AddModelError("", "An error occurred while saving to the database.");
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Unexpected error: {ex.Message}");
                }
            }

            // Reload dropdowns if validation fails
            ViewBag.VenueId = new SelectList(_context.Venues, "VenueId", "Name", booking.VenueId);
            ViewBag.EventId = new SelectList(_context.Events, "EventId", "Name", booking.EventId);

            return View(booking);
        }

        // GET: Bookings/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var booking = await _context.Bookings
                .Include(b => b.Venue)
                .Include(b => b.Event)
                .FirstOrDefaultAsync(m => m.BookingId == id);

            if (booking == null)
            {
                return NotFound();
            }

            return View(booking);
        }

        // GET: Bookings/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var booking = await _context.Bookings
                .Include(b => b.Venue)
                .Include(b => b.Event)
                .FirstOrDefaultAsync(m => m.BookingId == id);

            if (booking == null)
            {
                return NotFound();
            }

            return View(booking);
        }

        // POST: Bookings/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking != null)
            {
                _context.Bookings.Remove(booking);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Booking deleted successfully!";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}