namespace WaAccount.Mortgage.Database.Models;

public class ScheduleVersion
{
    public int Id { get; set; }
    public int MortgageId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Mortgage Mortgage { get; set; } = null!;
    public ICollection<Installment> Entries { get; set; } = new List<Installment>();
}
