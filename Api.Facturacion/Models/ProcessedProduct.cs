using System;

namespace Api.Facturacion.Models;

public class ProcessedProduct
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int QuantityBilled { get; set; }
    public DateTime ProcessedDate { get; set; }
}
