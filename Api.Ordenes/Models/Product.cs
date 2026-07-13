namespace Api.Ordenes.Models;

public class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int Quantity { get; set; }
    public string Status { get; set; } = "Pendiente";
    public DateTime CreatedDate { get; set; }
    public DateTime ModifiedDate { get; set; }
}
