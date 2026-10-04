using Microsoft.AspNetCore.Mvc;
using EventSignup.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace EventSignup.Controllers
{
    public class EventController : Controller
    {
        private static List<Event> events = new List<Event>
        {
            new Event
            {
                Id = 1,
                Title = "Career Fair",
                Date = new DateTime(2026, 2, 1),
                Location = "Gym"
            },

            new Event
            {
                Id = 2,
                Title = "Tech Talk",
                Date = new DateTime(2026, 2, 8),
                Location = "Auditorium"
            },

            new Event
            {
                Id = 3,
                Title = "Hack Night",
                Date = new DateTime(2026, 2, 15),
                Location = "Library"
            }
        };

        public IActionResult Index()
        {
            ViewData["Title"] = "Event Manager";

            return View(events);
        }

        public IActionResult ManageAttendees(int id)
        {
            var selectedEvent = events.FirstOrDefault(e => e.Id == id);

            if (selectedEvent == null)
            {
                return NotFound();
            }

            ViewData["Title"] = "Manage Attendees";
            ViewData["EventName"] = selectedEvent.Title;

            return View(selectedEvent);
        }

        [HttpPost]
        public IActionResult ManageAttendees(int id, Attendee attendee)
        {
            var selectedEvent = events.FirstOrDefault(e => e.Id == id);

            if (selectedEvent == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                selectedEvent.Attendees.Add(attendee);

                ViewData["Message"] = "Attendee registered!";
            }

            ViewData["Title"] = "Manage Attendees";
            ViewData["EventName"] = selectedEvent.Title;

            return View(selectedEvent);
        }
    }
}