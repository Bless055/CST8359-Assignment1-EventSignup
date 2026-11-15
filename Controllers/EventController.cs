
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventSignup.Models;
using EventSignup.Data;
using EventSignup.Services;

namespace EventSignup.Controllers
{
    [Route("events")]
    public class EventController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly BlobStorageService _blobStorageService;

        public EventController(
            ApplicationDbContext context,
            BlobStorageService blobStorageService)
        {
            _context = context;
            _blobStorageService = blobStorageService;
        }

        // GET: /events
        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Event Manager";

            var events = await _context.Events.ToListAsync();

            return View(events);
        }

        // GET: /events/create
        [HttpGet("create")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: /events/create
        [HttpPost("create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Event eventItem, IFormFile? bannerImage)
        {
            if (bannerImage != null && bannerImage.Length > 0)
            {
                try
                {
                    eventItem.BannerUrl =
                        await _blobStorageService.UploadImageAsync(bannerImage);
                }
                catch (ArgumentException ex)
                {
                    ModelState.AddModelError("bannerImage", ex.Message);
                }
            }

            if (ModelState.IsValid)
            {
                _context.Events.Add(eventItem);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(eventItem);
        }

        // GET: /events/1
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var selectedEvent = await _context.Events
                .Include(e => e.Attendees)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (selectedEvent == null)
                return NotFound();

            return View(selectedEvent);
        }

        // GET: /events/1/edit
        [HttpGet("{id:int}/edit")]
        public async Task<IActionResult> Edit(int id)
        {
            var selectedEvent = await _context.Events
                .FirstOrDefaultAsync(e => e.Id == id);

            if (selectedEvent == null)
                return NotFound();

            return View(selectedEvent);
        }

        // POST: /events/1/edit
        [HttpPost("{id:int}/edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, Event eventItem, IFormFile? bannerImage)
        {
            if (id != eventItem.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                var existingEvent = await _context.Events
                    .FirstOrDefaultAsync(e => e.Id == id);

                if (existingEvent == null)
                    return NotFound();

                existingEvent.Title = eventItem.Title;
                existingEvent.Description = eventItem.Description;
                existingEvent.Date = eventItem.Date;
                existingEvent.Location = eventItem.Location;

                if (bannerImage != null && bannerImage.Length > 0)
                {
                    try
                    {
                        existingEvent.BannerUrl =
                            await _blobStorageService.UploadImageAsync(bannerImage);
                    }
                    catch (ArgumentException ex)
                    {
                        ModelState.AddModelError("bannerImage", ex.Message);
                        return View(eventItem);
                    }
                }

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(eventItem);
        }

        // GET: /events/1/delete
        [HttpGet("{id:int}/delete")]
        public async Task<IActionResult> Delete(int id)
        {
            var selectedEvent = await _context.Events
                .FirstOrDefaultAsync(e => e.Id == id);

            if (selectedEvent == null)
                return NotFound();

            return View(selectedEvent);
        }

        // POST: /events/1/delete
        [HttpPost("{id:int}/delete")]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var selectedEvent = await _context.Events
                .FirstOrDefaultAsync(e => e.Id == id);

            if (selectedEvent == null)
                return NotFound();

            _context.Events.Remove(selectedEvent);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: /events/1/attendees
        [HttpGet("{eventId:int}/attendees")]
        public async Task<IActionResult> ManageAttendees(int eventId)
        {
            var selectedEvent = await _context.Events
                .Include(e => e.Attendees)
                .FirstOrDefaultAsync(e => e.Id == eventId);

            if (selectedEvent == null)
                return NotFound();

            ViewData["Title"] = "Manage Attendees";
            ViewData["EventName"] = selectedEvent.Title;

            return View(selectedEvent);
        }

        // POST: /events/1/attendees
        [HttpPost("{eventId:int}/attendees")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManageAttendees(
            int eventId, Attendee attendee)
        {
            var selectedEvent = await _context.Events
                .FirstOrDefaultAsync(e => e.Id == eventId);

            if (selectedEvent == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                attendee.EventId = selectedEvent.Id;

                _context.Attendees.Add(attendee);
                await _context.SaveChangesAsync();

                return RedirectToAction(
                    nameof(ManageAttendees),
                    new { eventId = eventId });
            }

            selectedEvent = await _context.Events
                .Include(e => e.Attendees)
                .FirstAsync(e => e.Id == eventId);

            return View(selectedEvent);
        }

        // GET: /events/1/attendees/{attendeeId}/edit
        [HttpGet("{eventId:int}/attendees/{attendeeId}/edit")]
        public async Task<IActionResult> EditAttendee(
            int eventId, string attendeeId)
        {
            var attendee = await _context.Attendees
                .FirstOrDefaultAsync(a =>
                    a.Id == attendeeId && a.EventId == eventId);

            if (attendee == null)
                return NotFound();

            ViewData["EventId"] = eventId;

            return View(attendee);
        }

        // POST: /events/1/attendees/{attendeeId}/edit
        [HttpPost("{eventId:int}/attendees/{attendeeId}/edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAttendee(
            int eventId, string attendeeId, Attendee attendee)
        {
            var existingAttendee = await _context.Attendees
                .FirstOrDefaultAsync(a =>
                    a.Id == attendeeId && a.EventId == eventId);

            if (existingAttendee == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                existingAttendee.Name = attendee.Name;
                existingAttendee.Email = attendee.Email;

                await _context.SaveChangesAsync();

                return RedirectToAction(
                    nameof(ManageAttendees),
                    new { eventId = eventId });
            }

            attendee.Id = attendeeId;
            ViewData["EventId"] = eventId;

            return View(attendee);
        }

        // GET: /events/1/attendees/{attendeeId}/delete
        [HttpGet("{eventId:int}/attendees/{attendeeId}/delete")]
        public async Task<IActionResult> DeleteAttendee(
            int eventId, string attendeeId)
        {
            var attendee = await _context.Attendees
                .FirstOrDefaultAsync(a =>
                    a.Id == attendeeId && a.EventId == eventId);

            if (attendee == null)
                return NotFound();

            ViewData["EventId"] = eventId;

            return View(attendee);
        }

        // POST: /events/1/attendees/{attendeeId}/delete
        [HttpPost("{eventId:int}/attendees/{attendeeId}/delete")]
        [ActionName("DeleteAttendee")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAttendeeConfirmed(
            int eventId, string attendeeId)
        {
            var attendee = await _context.Attendees
                .FirstOrDefaultAsync(a =>
                    a.Id == attendeeId && a.EventId == eventId);

            if (attendee == null)
                return NotFound();

            _context.Attendees.Remove(attendee);
            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(ManageAttendees),
                new { eventId = eventId });
        }
    }
}
