using AutoMapper;
using EcomTemplate.Application.DTOs;
using EcomTemplate.Application.Interfaces;
using EcomTemplate.Domain.Entities;
using EcomTemplate.Infrastructure.Data;

namespace EcomTemplate.Infrastructure.Repositories;

public class CustomerOrderService : IOrderService
{
    private readonly ICustomerCartRepository _cartRepo;
    private readonly IOrderRepository _orderRepo;
    private readonly ICustomerCheckoutService _checkoutService;
    private readonly IMapper _mapper;
    private readonly AppDbContext _db;

    public CustomerOrderService(
        ICustomerCartRepository cartRepo,
        IOrderRepository orderRepo,
        ICustomerCheckoutService checkoutService,
        AppDbContext db,
        IMapper mapper)
    {
        _cartRepo = cartRepo;
        _orderRepo = orderRepo;
        _checkoutService = checkoutService;
        _db = db;
        _mapper = mapper;
    }

    public async Task<Guid> CreateOrderFromCheckoutAsync(CheckoutRequestDTO request, Guid customerId)
    {
        return await _checkoutService.ConfirmCheckoutAsync(request, customerId);
    }

    public async Task<OrderDTO?> GetOrderByIdAsync(Guid orderId)
    {
        var order = await _orderRepo.GetByIdAsync(orderId);
        return order == null ? null : _mapper.Map<OrderDTO>(order);
    }
}
