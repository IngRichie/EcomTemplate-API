namespace EcomTemplate.Application.DTOs; 
public class InitializePaymentDTO
{
    public Guid OrderId { get; set; }
    public string? Email { get; set; }
    public string? CallbackUrl { get; set; }
}
