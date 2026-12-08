
namespace EventSignup.Models
{
    public class Attendee
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();

        public required string Name { get; set; }

        public required string Email { get; set; }

        public int EventId { get; set; }

        // Identity ID of the user who registered
        // Null is allowed for manually added or older attendees
        public string? UserId { get; set; }
    }
}
