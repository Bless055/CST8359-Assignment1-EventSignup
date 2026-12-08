
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using EventSignup.Models;
using EventSignup.Data;
using EventSignup.Services;
using EventSignup.Hubs;

namespace EventSignup.Controllers
{
    [Route("events")]
    public class EventController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly BlobStorageService _blobStorageService;
        private readonly IHubContext<EventHub> _hubContext;
        private readonly UserManager<ApplicationUser> _userManager;

        public EventController(
            ApplicationDbContext context,
            BlobStorageService blobStorageService,
            IHubContext<EventHub> hubContext,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _blobStorageService = blobStorageService;
            _hubContext = hubContext;
            _userManager = userManager;
        }

        // GET: /events
        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Event Manager";

            var events = await _context.Events
                .ToListAsync();

            return View(events);
        }

        // GET: /events/create
        [Authorize(Roles = "Organizer")]
        [HttpGet("create")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: /events/create
        [Authorize(Roles = "Organizer")]
        [HttpPost("create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Event eventItem,
            IFormFile? bannerImage)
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
                eventItem.OrganizerUserId =
                    User.FindFirstValue(ClaimTypes.NameIdentifier);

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
        [Authorize(Roles = "Organizer")]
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
        [Authorize(Roles = "Organizer")]
        [HttpPost("{id:int}/edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            Event eventItem,
            IFormFile? bannerImage)
        {
            if (id != eventItem.Id)
                return NotFound();

            var existingEvent = await _context.Events
                .FirstOrDefaultAsync(e => e.Id == id);

            if (existingEvent == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                existingEvent.Title = eventItem.Title;
                existingEvent.Description = eventItem.Description;
                existingEvent.Date = eventItem.Date;
                existingEvent.Location = eventItem.Location;

                // Preserve existing OrganizerUserId.
                // Never accept it from the submitted form.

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
                        return View(existingEvent);
                    }
                }

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(existingEvent);
        }

        // GET: /events/1/delete
        [Authorize(Roles = "Organizer")]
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
        [Authorize(Roles = "Organizer")]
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

        // ATTENDEE SELF-REGISTRATION
        // POST: /events/1/register
        [Authorize]
        [HttpPost("{id:int}/register")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(int id)
        {
            var selectedEvent = await _context.Events
                .Include(e => e.Attendees)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (selectedEvent == null)
                return NotFound();

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var alreadyRegistered = await _context.Attendees
                .AnyAsync(a =>
                    a.EventId == id &&
                    a.UserId == userId);

            if (alreadyRegistered)
            {
                TempData["Message"] =
                    "You are already registered for this event.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var attendee = new Attendee
            {
                Name = user.UserName ?? user.Email ?? "Attendee",
                Email = user.Email ?? "",
                EventId = id,
                UserId = userId
            };

            _context.Attendees.Add(attendee);

            await _context.SaveChangesAsync();

            var attendeeCount = await _context.Attendees
                .CountAsync(a => a.EventId == id);

            // Broadcast to everyone viewing this event
            await _hubContext.Clients
                .Group($"event-{id}")
                .SendAsync("AttendeeRegistered", new
                {
                    attendeeCount = attendeeCount,
                    attendeeName = attendee.Name,
                    attendeeId = attendee.Id
                });

            // Notify the event's Organizer privately
            if (!string.IsNullOrEmpty(selectedEvent.OrganizerUserId))
            {
                await _hubContext.Clients
                    .User(selectedEvent.OrganizerUserId)
                    .SendAsync(
                        "OrganizerNotification",
                        $"{attendee.Email} just registered for your {selectedEvent.Title}."
                    );
            }

            TempData["Message"] = "Successfully registered!";

            return RedirectToAction(nameof(Details), new { id });
        }

        // ATTENDEE SELF-UNREGISTER
        // POST: /events/1/unregister
        [Authorize]
        [HttpPost("{id:int}/unregister")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unregister(int id)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var attendee = await _context.Attendees
                .FirstOrDefaultAsync(a =>
                    a.EventId == id &&
                    a.UserId == userId);

            if (attendee == null)
                return NotFound();

            _context.Attendees.Remove(attendee);

            await _context.SaveChangesAsync();

            var attendeeCount = await _context.Attendees
                .CountAsync(a => a.EventId == id);

            await _hubContext.Clients
                .Group($"event-{id}")
                .SendAsync("AttendeeUnregistered", new
                {
                    attendeeCount = attendeeCount,
                    attendeeId = attendee.Id
                });

            TempData["Message"] = "You have unregistered.";

            return RedirectToAction(nameof(Details), new { id });
        }

        // ORGANIZER: MANAGE ATTENDEES
        [Authorize(Roles = "Organizer")]
        [HttpGet("{eventId:int}/attendees")]
        public async Task<IActionResult> ManageAttendees(int eventId)
        {
            var selectedEvent = await _context.Events
                .Include(e => e.Attendees)
                .FirstOrDefaultAsync(e => e.Id == eventId);

            if (selectedEvent == null)
                return NotFound();

            ViewData["Title"] = "Manage Attendees";

            return View(selectedEvent);
        }

        // ORGANIZER: MANUALLY ADD ATTENDEE
        [Authorize(Roles = "Organizer")]
        [HttpPost("{eventId:int}/attendees")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManageAttendees(
            int eventId,
            Attendee attendee)
        {
            var selectedEvent = await _context.Events
                .FirstOrDefaultAsync(e => e.Id == eventId);

            if (selectedEvent == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                attendee.Id = Guid.NewGuid().ToString();
                attendee.EventId = eventId;
                attendee.UserId = null;

                _context.Attendees.Add(attendee);

                await _context.SaveChangesAsync();

                return RedirectToAction(
                    nameof(ManageAttendees),
                    new { eventId });
            }

            selectedEvent = await _context.Events
                .Include(e => e.Attendees)
                .FirstAsync(e => e.Id == eventId);

            return View(selectedEvent);
        }

        // ORGANIZER: EDIT ATTENDEE
        [Authorize(Roles = "Organizer")]
        [HttpGet("{eventId:int}/attendees/{attendeeId}/edit")]
        public async Task<IActionResult> EditAttendee(
            int eventId,
            string attendeeId)
        {
            var attendee = await _context.Attendees
                .FirstOrDefaultAsync(a =>
                    a.Id == attendeeId &&
                    a.EventId == eventId);

            if (attendee == null)
                return NotFound();

            ViewData["EventId"] = eventId;

            return View(attendee);
        }

        // POST: Edit attendee
        [Authorize(Roles = "Organizer")]
        [HttpPost("{eventId:int}/attendees/{attendeeId}/edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAttendee(
            int eventId,
            string attendeeId,
            Attendee attendee)
        {
            var existingAttendee = await _context.Attendees
                .FirstOrDefaultAsync(a =>
                    a.Id == attendeeId &&
                    a.EventId == eventId);

            if (existingAttendee == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                existingAttendee.Name = attendee.Name;
                existingAttendee.Email = attendee.Email;

                await _context.SaveChangesAsync();

                return RedirectToAction(
                    nameof(ManageAttendees),
                    new { eventId });
            }

            attendee.Id = attendeeId;
            ViewData["EventId"] = eventId;

            return View(attendee);
        }

        // ORGANIZER: DELETE ATTENDEE
        [Authorize(Roles = "Organizer")]
        [HttpGet("{eventId:int}/attendees/{attendeeId}/delete")]
        public async Task<IActionResult> DeleteAttendee(
            int eventId,
            string attendeeId)
        {
            var attendee = await _context.Attendees
                .FirstOrDefaultAsync(a =>
                    a.Id == attendeeId &&
                    a.EventId == eventId);

            if (attendee == null)
                return NotFound();

            ViewData["EventId"] = eventId;

            return View(attendee);
        }

        // POST: Delete attendee
        [Authorize(Roles = "Organizer")]
        [HttpPost("{eventId:int}/attendees/{attendeeId}/delete")]
        [ActionName("DeleteAttendee")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAttendeeConfirmed(
            int eventId,
            string attendeeId)
        {
            var attendee = await _context.Attendees
                .FirstOrDefaultAsync(a =>
                    a.Id == attendeeId &&
                    a.EventId == eventId);

            if (attendee == null)
                return NotFound();

            _context.Attendees.Remove(attendee);

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(ManageAttendees),
                new { eventId });
        }
    }
}
