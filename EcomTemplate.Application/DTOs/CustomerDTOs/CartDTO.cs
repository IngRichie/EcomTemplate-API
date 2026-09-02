namespace EcomTemplate.Application.DTOs;

public class CartDTO
{
    public Guid CartId { get; set; }
    public Guid? CustomerProfileId { get; set; }
    public string? DeviceId { get; set; }
    public List<CartItemDTO> Items { get; set; } = new();
}
