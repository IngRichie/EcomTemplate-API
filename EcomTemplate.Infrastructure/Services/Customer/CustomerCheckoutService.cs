using EcomTemplate.Application.DTOs;
using EcomTemplate.Application.Interfaces;
using EcomTemplate.Domain.Entities;
using EcomTemplate.Domain.Entities.Admin;
using EcomTemplate.Infrastructure.Data;
using EcomTemplate.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EcomTemplate.Infrastructure.Repositories;

public class CustomerCheckoutService : ICustomerCheckoutService
{
    private readonly ICustomerCartRepository _cartRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly AppDbContext _dbContext;
    private readonly CheckoutDefaultsOptions _settings;

    public CustomerCheckoutService(
        ICustomerCartRepository cartRepository,
        IOrderRepository orderRepository,
        AppDbContext dbContext,
        IOptions<CheckoutDefaultsOptions> settings)
    {
        _cartRepository = cartRepository;
        _orderRepository = orderRepository;
        _dbContext = dbContext;
        _settings = settings.Value;
    }

    public async Task<CheckoutSummaryDTO> PreviewCheckoutAsync(CheckoutRequestDTO request, Guid customerId)
    {
  

        var cart = await _cartRepository
            .GetCartByCustomer(customerId);

        if (cart == null || !cart.CartItems.Any())
            throw new InvalidOperationException("Cart is empty.");

        var subTotal = cart.CartItems.Sum(item =>
            item.ProductVariant.Price * item.Quantity);

        decimal discountAmount = 0;

        var settings = await GetStoreSettingsAsync();
        var taxPercentage = settings?.TaxPercentage ?? _settings.TaxPercentage;
        var deliveryFeeSetting = settings?.DeliveryFee ?? _settings.DeliveryFee;
        var currency = string.IsNullOrWhiteSpace(settings?.Currency)
            ? "GHS"
            : settings.Currency;

        discountAmount = subTotal * (_settings.ReferralDiscountPercentage / 100);

        var taxableAmount = subTotal - discountAmount;
        var taxAmount = taxableAmount * (taxPercentage / 100);
        var deliveryFee = request.UseDelivery ? deliveryFeeSetting : 0;

        return new CheckoutSummaryDTO
        {
            SubTotal = subTotal,
            Discount = discountAmount,
            Tax = taxAmount,
            DeliveryFee = deliveryFee,
            Total = taxableAmount + taxAmount + deliveryFee,
            Currency = currency
        };
    }

    public async Task<Guid> ConfirmCheckoutAsync(CheckoutRequestDTO request, Guid customerId)
    {
        

        // Recalculate totals (security check)
        var summary = await PreviewCheckoutAsync(request, customerId);

        var cart = await _cartRepository
            .GetCartByCustomer(customerId);

        if (cart == null)
            throw new InvalidOperationException("Cart not found.");

        var order = new Order
        {
            CustomerProfileId = customerId,
            SubTotal = summary.SubTotal,
            DiscountAmount = summary.Discount,
            TaxAmount = summary.Tax,
            DeliveryFee = summary.DeliveryFee,
            TotalAmount = summary.Total,
            Status = "PendingPayment",
            Currency = summary.Currency,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var item in cart.CartItems)
        {
            order.Items.Add(new OrderItem
            {
                ProductId = item.ProductId,
                ProductVariantId = item.ProductVariantId,
                ProductNameSnapshot = item.Product.Name,
                SkuSnapshot = item.ProductVariant.Sku,
                Quantity = item.Quantity,
                UnitPrice = item.ProductVariant.Price,
                LineTotal = item.ProductVariant.Price * item.Quantity
            });
        }

        await _orderRepository.AddOrderAsync(order);

        await _dbContext.SaveChangesAsync();

        return order.OrderId;
    }

    private Task<StoreSettings?> GetStoreSettingsAsync()
    {
        return _dbContext.StoreSettings
            .AsNoTracking()
            .OrderByDescending(settings => settings.UpdatedAt)
            .FirstOrDefaultAsync();
    }
}
