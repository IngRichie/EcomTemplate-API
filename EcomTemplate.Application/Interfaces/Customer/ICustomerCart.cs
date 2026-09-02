using EcomTemplate.Domain.Entities;

namespace EcomTemplate.Application.Interfaces;

public interface ICustomerCartRepository
{
    Task<Cart> CreateCart(Guid customerId);
    Task<Cart> CreateGuestCart(string deviceId);

    Task<Cart?> GetCartByCustomer(Guid customerId);
    Task<Cart?> GetCartByDeviceId(string deviceId);

    Task<Cart> AddToCart(Guid customerId, Guid cartId, Guid productVariantId, int quantity);
    Task<Cart> UpdateItemQuantity(Guid customerId, Guid cartId, Guid productVariantId, int quantity);
    Task<Cart> RemoveItem(Guid customerId, Guid cartId, Guid productVariantId);
    Task<Cart> ClearCart(Guid customerId, Guid cartId);

    Task<Cart> AddToGuestCart(string deviceId, Guid cartId, Guid productVariantId, int quantity);
    Task<Cart> UpdateGuestItemQuantity(string deviceId, Guid cartId, Guid productVariantId, int quantity);
    Task<Cart> RemoveGuestItem(string deviceId, Guid cartId, Guid productVariantId);
    Task<Cart> ClearGuestCart(string deviceId, Guid cartId);
    Task<Cart> MergeGuestCartIntoCustomerCart(string deviceId, Guid customerId);
}
