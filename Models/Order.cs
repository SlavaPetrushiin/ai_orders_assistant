public class Order
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string City { get; set; }
    public string Address { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.New;
    public DateTime? ExpectedDeliveryDate { get; set; }
    public DateTime CreatedAt { get; set; }
}

public enum OrderStatus { New, Processing, Shipped, Delivered, Cancelled }