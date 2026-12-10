namespace Helpdesk.Domain.Entities;

public class Comment
{
    protected Comment()
    {
    }

    public static Comment Create(long ticketId, string text, long createdBy, DateTime nowUtc) => new()
    {
        TicketId = ticketId,
        Text = text,
        CreatedBy = createdBy,
        CreatedAt = nowUtc
    };

    public long Id { get; private set; }
    public long TicketId { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public long CreatedBy { get; private set; }

    public Ticket? Ticket { get; private set; }
    public User? CreatedByUser { get; private set; }
}