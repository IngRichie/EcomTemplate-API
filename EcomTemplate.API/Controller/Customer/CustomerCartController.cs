using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using AutoMapper;
using EcomTemplate.Application.Interfaces;
using EcomTemplate.Application.DTOs;
using EcomTemplate.API.HelperFunctions;

namespace EcomTemplate.WebAPI.Controller;

[ApiController]
[Route("api/cart")]
public class CustomerCartController : ControllerBase
{
    private const string GuestHeader = "X-Guest-Id";
    private readonly ICustomerCartRepository _cartRepository;
    private readonly IMapper _mapper;

    public CustomerCartController(ICustomerCartRepository cartRepository, IMapper mapper)
    {
        _cartRepository = cartRepository;
        _mapper = mapper;
    }

    [Authorize(Roles = "Customer")]
    [HttpGet]
    public async Task<IActionResult> GetCart()
    {
        var customerId = UserHelper.GetUserId(User);
        var cart = await _cartRepository.GetCartByCustomer(customerId);
        if (cart == null)
            return NotFound("Cart not found.");

        return Ok(_mapper.Map<CartDTO>(cart));
    }

    [Authorize(Roles = "Customer")]
    [HttpPost("create")]
    public async Task<IActionResult> CreateCart()
    {
        var customerId = UserHelper.GetUserId(User);
        var cart = await _cartRepository.CreateCart(customerId);
        return Ok(_mapper.Map<CartDTO>(cart));
    }

    [Authorize(Roles = "Customer")]
    [HttpPost("add")]
    public async Task<IActionResult> AddItem(
        [FromQuery] Guid cartId,
        [FromQuery] Guid productVariantId,
        [FromQuery] int quantity)
    {
        var customerId = UserHelper.GetUserId(User);
        var cart = await _cartRepository.AddToCart(customerId, cartId, productVariantId, quantity);
        return Ok(_mapper.Map<CartDTO>(cart));
    }

    [Authorize(Roles = "Customer")]
    [HttpPut("update")]
    public async Task<IActionResult> UpdateItem(
        [FromQuery] Guid cartId,
        [FromQuery] Guid productVariantId,
        [FromQuery] int quantity)
    {
        var customerId = UserHelper.GetUserId(User);
        var cart = await _cartRepository.UpdateItemQuantity(customerId, cartId, productVariantId, quantity);
        return Ok(_mapper.Map<CartDTO>(cart));
    }

    [Authorize(Roles = "Customer")]
    [HttpDelete("remove")]
    public async Task<IActionResult> RemoveItem(
        [FromQuery] Guid cartId,
        [FromQuery] Guid productVariantId)
    {
        var customerId = UserHelper.GetUserId(User);
        var cart = await _cartRepository.RemoveItem(customerId, cartId, productVariantId);
        return Ok(_mapper.Map<CartDTO>(cart));
    }

    [Authorize(Roles = "Customer")]
    [HttpDelete("clear")]
    public async Task<IActionResult> ClearCart([FromQuery] Guid cartId)
    {
        var customerId = UserHelper.GetUserId(User);
        var cart = await _cartRepository.ClearCart(customerId, cartId);
        return Ok(_mapper.Map<CartDTO>(cart));
    }

    [AllowAnonymous]
    [HttpGet("guest")]
    public async Task<IActionResult> GetGuestCart([FromHeader(Name = GuestHeader)] string guestId)
    {
        var cart = await _cartRepository.GetCartByDeviceId(guestId);
        if (cart == null)
            return NotFound("Cart not found.");

        return Ok(_mapper.Map<CartDTO>(cart));
    }

    [AllowAnonymous]
    [HttpPost("guest/create")]
    public async Task<IActionResult> CreateGuestCart([FromHeader(Name = GuestHeader)] string guestId)
    {
        var cart = await _cartRepository.CreateGuestCart(guestId);
        return Ok(_mapper.Map<CartDTO>(cart));
    }

    [AllowAnonymous]
    [HttpPost("guest/add")]
    public async Task<IActionResult> AddGuestItem(
        [FromHeader(Name = GuestHeader)] string guestId,
        [FromQuery] Guid cartId,
        [FromQuery] Guid productVariantId,
        [FromQuery] int quantity)
    {
        var cart = await _cartRepository.AddToGuestCart(guestId, cartId, productVariantId, quantity);
        return Ok(_mapper.Map<CartDTO>(cart));
    }

    [AllowAnonymous]
    [HttpPut("guest/update")]
    public async Task<IActionResult> UpdateGuestItem(
        [FromHeader(Name = GuestHeader)] string guestId,
        [FromQuery] Guid cartId,
        [FromQuery] Guid productVariantId,
        [FromQuery] int quantity)
    {
        var cart = await _cartRepository.UpdateGuestItemQuantity(guestId, cartId, productVariantId, quantity);
        return Ok(_mapper.Map<CartDTO>(cart));
    }

    [AllowAnonymous]
    [HttpDelete("guest/remove")]
    public async Task<IActionResult> RemoveGuestItem(
        [FromHeader(Name = GuestHeader)] string guestId,
        [FromQuery] Guid cartId,
        [FromQuery] Guid productVariantId)
    {
        var cart = await _cartRepository.RemoveGuestItem(guestId, cartId, productVariantId);
        return Ok(_mapper.Map<CartDTO>(cart));
    }

    [AllowAnonymous]
    [HttpDelete("guest/clear")]
    public async Task<IActionResult> ClearGuestCart(
        [FromHeader(Name = GuestHeader)] string guestId,
        [FromQuery] Guid cartId)
    {
        var cart = await _cartRepository.ClearGuestCart(guestId, cartId);
        return Ok(_mapper.Map<CartDTO>(cart));
    }

    [Authorize(Roles = "Customer")]
    [HttpPost("merge-guest")]
    public async Task<IActionResult> MergeGuestCart([FromHeader(Name = GuestHeader)] string guestId)
    {
        var customerId = UserHelper.GetUserId(User);
        var cart = await _cartRepository.MergeGuestCartIntoCustomerCart(guestId, customerId);
        return Ok(_mapper.Map<CartDTO>(cart));
    }
}
