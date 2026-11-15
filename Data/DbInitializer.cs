
using EventSignup.Models;
using Microsoft.EntityFrameworkCore;

namespace EventSignup.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(
            ApplicationDbContext context)
        {
            await context.Database.EnsureCreatedAsync();

            if (await context.Events.AnyAsync())
            {
                return;
            }

            var events = new List<Event>
            {
                new Event
                {
                    Title = "Career Fair",
                    Description = "Explore career opportunities and meet employers.",
                    Date = new DateTime(2026, 2, 1),
                    Location = "Gym",
                    Attendees = new List<Attendee>
                    {
                        new Attendee
                        {
                            Name = "Alice Smith",
                            Email = "alice@example.com"
                        },
                        new Attendee
                        {
                            Name = "Bob Jones",
                            Email = "bob@example.com"
                        }
                    }
                },

                new Event
                {
                    Title = "Tech Talk",
                    Description = "A technology discussion and networking event.",
                    Date = new DateTime(2026, 2, 8),
                    Location = "Auditorium",
                    Attendees = new List<Attendee>
                    {
                        new Attendee
                        {
                            Name = "John Wilson",
                            Email = "john@example.com"
                        },
                        new Attendee
                        {
                            Name = "Sarah Brown",
                            Email = "sarah@example.com"
                        }
                    }
                },

                new Event
                {
                    Title = "Hack Night",
                    Description = "An evening of collaborative programming and innovation.",
                    Date = new DateTime(2026, 2, 15),
                    Location = "Library",
                    Attendees = new List<Attendee>
                    {
                        new Attendee
                        {
                            Name = "David Miller",
                            Email = "david@example.com"
                        },
                        new Attendee
                        {
                            Name = "Emma Davis",
                            Email = "emma@example.com"
                        }
                    }
                }
            };

            await context.Events.AddRangeAsync(events);
            await context.SaveChangesAsync();
        }
    }
}
