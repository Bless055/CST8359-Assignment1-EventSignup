using System;
using System.Collections.Generic;

namespace EventSignup.Models
{
    public class Event
    {
        public int Id { get; set; }

        public required string Title { get; set; }

        public DateTime Date { get; set; }

        public required string Location { get; set; }

        public List<Attendee> Attendees { get; set; } = new List<Attendee>();
    }
}
