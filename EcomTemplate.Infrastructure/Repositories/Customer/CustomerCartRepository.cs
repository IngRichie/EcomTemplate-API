using EcomTemplate.Application.Interfaces;
using EcomTemplate.Domain.Entities;
using EcomTemplate.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EcomTemplate.Infrastructure.Repositories;

public class CustomerCartRepository : ICustomerCartRepository
{
    private readonly AppDbContext _db;

    public CustomerCartRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Cart> CreateCart(Guid customerId)
    {
        var existing = await GetCartByCustomer(customerId);
        if (existing != null) return existing;

        var cart = new Cart
        {
            CustomerProfileId = customerId,
            CreatedAt = DateTime.UtcNow
        };

        _db.Carts.Add(cart);
        await _db.SaveChangesAsync();
        return cart;
    }

    public async Task<Cart> CreateGuestCart(string deviceId)
    {
        ValidateDeviceId(deviceId);

        var existing = await GetCartByDeviceId(deviceId);
        if (existing != null) return existing;

        var cart = new Cart
        {
            DeviceId = deviceId,
            CreatedAt = DateTime.UtcNow
        };

        _db.Carts.Add(cart);
        await _db.SaveChangesAsync();
        return cart;
    }

    public async Task<Cart?> GetCartByCustomer(Guid customerId)
    {
        return await CartGraph()
            .OrderByDescending(c => c.CartItems.Any())
            .ThenByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(c => c.CustomerProfileId == customerId && !c.IsCheckedOut);
    }

    public async Task<Cart?> GetCartByDeviceId(string deviceId)
    {
        ValidateDeviceId(deviceId);

        return await CartGraph()
            .FirstOrDefaultAsync(c =>
                c.DeviceId == deviceId &&
                c.CustomerProfileId == null &&
                !c.IsCheckedOut);
    }

    public async Task<Cart> AddToCart(Guid customerId, Guid cartId, Guid productVariantId, int quantity)
    {
        var cart = await _db.Carts.FirstOrDefaultAsync(c =>
            c.CartId == cartId &&
            c.CustomerProfileId == customerId &&
            !c.IsCheckedOut);

        await AddItem(cart, cartId, productVariantId, quantity);
        return await GetCartById(customerId, cartId);
    }

    public async Task<Cart> UpdateItemQuantity(Guid customerId, Guid cartId, Guid productVariantId, int quantity)
    {
        await UpdateQuantity(cartId, productVariantId, quantity, c => c.CustomerProfileId == customerId);
        return await GetCartById(customerId, cartId);
    }

    public async Task<Cart> RemoveItem(Guid customerId, Guid cartId, Guid productVariantId)
    {
        await Remove(cartId, productVariantId, c => c.CustomerProfileId == customerId);
        return await GetCartById(customerId, cartId);
    }

    public async Task<Cart> ClearCart(Guid customerId, Guid cartId)
    {
        await Clear(cartId, c => c.CustomerProfileId == customerId);
        return await GetCartById(customerId, cartId);
    }

    public async Task<Cart> AddToGuestCart(string deviceId, Guid cartId, Guid productVariantId, int quantity)
    {
        ValidateDeviceId(deviceId);

        var cart = await _db.Carts.FirstOrDefaultAsync(c =>
            c.CartId == cartId &&
            c.DeviceId == deviceId &&
            c.CustomerProfileId == null &&
            !c.IsCheckedOut);

        await AddItem(cart, cartId, productVariantId, quantity);
        return await GetGuestCartById(deviceId, cartId);
    }

    public async Task<Cart> UpdateGuestItemQuantity(string deviceId, Guid cartId, Guid productVariantId, int quantity)
    {
        ValidateDeviceId(deviceId);
        await UpdateQuantity(cartId, productVariantId, quantity, c => c.DeviceId == deviceId && c.CustomerProfileId == null);
        return await GetGuestCartById(deviceId, cartId);
    }

    public async Task<Cart> RemoveGuestItem(string deviceId, Guid cartId, Guid productVariantId)
    {
        ValidateDeviceId(deviceId);
        await Remove(cartId, productVariantId, c => c.DeviceId == deviceId && c.CustomerProfileId == null);
        return await GetGuestCartById(deviceId, cartId);
    }

    public async Task<Cart> ClearGuestCart(string deviceId, Guid cartId)
    {
        ValidateDeviceId(deviceId);
        await Clear(cartId, c => c.DeviceId == deviceId && c.CustomerProfileId == null);
        return await GetGuestCartById(deviceId, cartId);
    }

    public async Task<Cart> MergeGuestCartIntoCustomerCart(string deviceId, Guid customerId)
    {
        ValidateDeviceId(deviceId);

        await using var tx = await _db.Database.BeginTransactionAsync();

        var guestCart = await CartGraph()
            .FirstOrDefaultAsync(c =>
                c.DeviceId == deviceId &&
                c.CustomerProfileId == null &&
                !c.IsCheckedOut);

        var customerCart = await CartGraph()
            .FirstOrDefaultAsync(c => c.CustomerProfileId == customerId && !c.IsCheckedOut);

        if (customerCart == null)
        {
            customerCart = new Cart
            {
                CustomerProfileId = customerId,
                CreatedAt = DateTime.UtcNow
            };
            _db.Carts.Add(customerCart);
            await _db.SaveChangesAsync();
        }

        if (guestCart == null || !guestCart.CartItems.Any())
        {
            await tx.CommitAsync();
            return (await GetCartByCustomer(customerId))!;
        }

        foreach (var guestItem in guestCart.CartItems)
        {
            var customerItem = customerCart.CartItems
                .FirstOrDefault(i => i.ProductVariantId == guestItem.ProductVariantId);

            if (customerItem == null)
            {
                customerCart.CartItems.Add(new CartItem
                {
                    CartId = customerCart.CartId,
                    ProductId = guestItem.ProductId,
                    ProductVariantId = guestItem.ProductVariantId,
                    Quantity = guestItem.Quantity
                });
                continue;
            }

            var mergedQuantity = customerItem.Quantity + guestItem.Quantity;
            if (mergedQuantity > guestItem.ProductVariant.Stock)
                throw new InvalidOperationException("Merged cart quantity exceeds available stock.");

            customerItem.Quantity = mergedQuantity;
        }

        guestCart.IsCheckedOut = true;
        guestCart.DeviceId = $"{guestCart.DeviceId}:merged:{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return (await GetCartByCustomer(customerId))!;
    }

    private IQueryable<Cart> CartGraph()
    {
        return _db.Carts
            .AsSplitQuery()
            .Include(c => c.CartItems)
                .ThenInclude(ci => ci.Product)
                .ThenInclude(p => p.Images)
            .Include(c => c.CartItems)
                .ThenInclude(ci => ci.ProductVariant);
    }

    private async Task<Cart> GetCartById(Guid customerId, Guid cartId)
    {
        return await CartGraph()
            .FirstOrDefaultAsync(c =>
                c.CartId == cartId &&
                c.CustomerProfileId == customerId &&
                !c.IsCheckedOut)
            ?? throw new InvalidOperationException("Cart not found.");
    }

    private async Task<Cart> GetGuestCartById(string deviceId, Guid cartId)
    {
        return await CartGraph()
            .FirstOrDefaultAsync(c =>
                c.CartId == cartId &&
                c.DeviceId == deviceId &&
                c.CustomerProfileId == null &&
                !c.IsCheckedOut)
            ?? throw new InvalidOperationException("Cart not found.");
    }

    private async Task AddItem(Cart? cart, Guid cartId, Guid productVariantId, int quantity)
    {
        if (quantity <= 0)
            throw new InvalidOperationException("Quantity must be greater than zero.");

        if (cart == null)
            throw new InvalidOperationException("Cart not found.");

        var variant = await _db.ProductVariants.FirstOrDefaultAsync(v => v.ProductVariantId == productVariantId);
        if (variant == null)
            throw new InvalidOperationException("Product variant not found.");

        var existingItem = await _db.CartItems
            .FirstOrDefaultAsync(ci => ci.CartId == cartId && ci.ProductVariantId == productVariantId);

        if (existingItem != null)
        {
            var newQuantity = existingItem.Quantity + quantity;
            if (newQuantity > variant.Stock)
                throw new InvalidOperationException("Not enough stock available.");

            existingItem.Quantity = newQuantity;
        }
        else
        {
            if (quantity > variant.Stock)
                throw new InvalidOperationException("Not enough stock available.");

            _db.CartItems.Add(new CartItem
            {
                CartId = cartId,
                ProductId = variant.ProductId,
                ProductVariantId = variant.ProductVariantId,
                Quantity = quantity
            });
        }

        await _db.SaveChangesAsync();
    }

    private async Task UpdateQuantity(Guid cartId, Guid productVariantId, int quantity, Func<Cart, bool> ownsCart)
    {
        if (quantity <= 0)
            throw new InvalidOperationException("Quantity must be greater than zero.");

        var item = await _db.CartItems
            .Include(ci => ci.ProductVariant)
            .Include(ci => ci.Cart)
            .FirstOrDefaultAsync(ci => ci.CartId == cartId && ci.ProductVariantId == productVariantId);

        if (item == null || !ownsCart(item.Cart) || item.Cart.IsCheckedOut)
            throw new InvalidOperationException("Cart item not found.");

        if (quantity > item.ProductVariant.Stock)
            throw new InvalidOperationException("Not enough stock available.");

        item.Quantity = quantity;
        await _db.SaveChangesAsync();
    }

    private async Task Remove(Guid cartId, Guid productVariantId, Func<Cart, bool> ownsCart)
    {
        var item = await _db.CartItems
            .Include(ci => ci.Cart)
            .FirstOrDefaultAsync(ci => ci.CartId == cartId && ci.ProductVariantId == productVariantId);

        if (item == null || !ownsCart(item.Cart) || item.Cart.IsCheckedOut)
            throw new InvalidOperationException("Cart item not found.");

        _db.CartItems.Remove(item);
        await _db.SaveChangesAsync();
    }

    private async Task Clear(Guid cartId, Func<Cart, bool> ownsCart)
    {
        var cart = await _db.Carts
            .Include(c => c.CartItems)
            .FirstOrDefaultAsync(c => c.CartId == cartId && !c.IsCheckedOut);

        if (cart == null || !ownsCart(cart))
            throw new InvalidOperationException("Cart not found.");

        _db.CartItems.RemoveRange(cart.CartItems);
        await _db.SaveChangesAsync();
    }

    private static void ValidateDeviceId(string deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId) || deviceId.Length > 255)
            throw new InvalidOperationException("A valid guest id is required.");
    }
}
