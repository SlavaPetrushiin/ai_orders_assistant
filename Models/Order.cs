public class Order
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public required string City { get; set; }
    public required string Address { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.New;
    public DateTime? ExpectedDeliveryDate { get; set; }
    public DateTime CreatedAt { get; set; }
}

public enum OrderStatus { New, Processing, Shipped, Delivered, Cancelled }