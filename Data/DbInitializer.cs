
using EventSignup.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventSignup.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            // Apply database migrations
            await context.Database.MigrateAsync();

            // Create roles
            string[] roles = { "Organizer", "Attendee" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var roleResult = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    if (!roleResult.Succeeded)
                    {
                        throw new Exception(string.Join(", ",
                            roleResult.Errors.Select(e => e.Description)));
                    }
                }
            }

            // Create Organizer user
            var organizerEmail = "organizer@example.com";

            var organizer = await userManager.FindByEmailAsync(
                organizerEmail);

            if (organizer == null)
            {
                organizer = new ApplicationUser
                {
                    UserName = organizerEmail,
                    Email = organizerEmail,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(
                    organizer, "Organizer@123");

                if (!result.Succeeded)
                {
                    throw new Exception(string.Join(", ",
                        result.Errors.Select(e => e.Description)));
                }

                var roleResult = await userManager.AddToRoleAsync(
                    organizer, "Organizer");

                if (!roleResult.Succeeded)
                {
                    throw new Exception(string.Join(", ",
                        roleResult.Errors.Select(e => e.Description)));
                }
            }
            else if (!await userManager.IsInRoleAsync(
                organizer, "Organizer"))
            {
                var roleResult = await userManager.AddToRoleAsync(
                    organizer, "Organizer");

                if (!roleResult.Succeeded)
                {
                    throw new Exception(string.Join(", ",
                        roleResult.Errors.Select(e => e.Description)));
                }
            }

            // Create Attendee user
            var attendeeEmail = "attendee@example.com";

            var attendee = await userManager.FindByEmailAsync(
                attendeeEmail);

            if (attendee == null)
            {
                attendee = new ApplicationUser
                {
                    UserName = attendeeEmail,
                    Email = attendeeEmail,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(
                    attendee, "Attendee@123");

                if (!result.Succeeded)
                {
                    throw new Exception(string.Join(", ",
                        result.Errors.Select(e => e.Description)));
                }

                var roleResult = await userManager.AddToRoleAsync(
                    attendee, "Attendee");

                if (!roleResult.Succeeded)
                {
                    throw new Exception(string.Join(", ",
                        roleResult.Errors.Select(e => e.Description)));
                }
            }
            else if (!await userManager.IsInRoleAsync(
                attendee, "Attendee"))
            {
                var roleResult = await userManager.AddToRoleAsync(
                    attendee, "Attendee");

                if (!roleResult.Succeeded)
                {
                    throw new Exception(string.Join(", ",
                        roleResult.Errors.Select(e => e.Description)));
                }
            }

            // Seed existing events only if none exist
            if (!await context.Events.AnyAsync())
            {
                var events = new List<Event>
                {
                    new Event
                    {
                        Title = "Career Fair",
                        Description = "Explore career opportunities and meet employers.",
                        Date = new DateTime(2026, 2, 1),
                        Location = "Gym",
                        OrganizerUserId = organizer.Id,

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
                        OrganizerUserId = organizer.Id,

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
                        OrganizerUserId = organizer.Id,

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
}
