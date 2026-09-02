using EcomTemplate.Application.DTOs;
using EcomTemplate.Application.Interfaces;
using EcomTemplate.API.HelperFunctions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcomTemplate.WebAPI.Controller;

[ApiController]
[Authorize(Roles = "Customer")]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    // =======================
    // CREATE PAYMENT
    // =======================

  [HttpPost]
public async Task<IActionResult> CreatePayment([FromBody] PaymentDTO dto)
{
    try
    {
        if (dto == null)
            return BadRequest(new { error = "Invalid payment data" });

        var result = await _paymentService.CreatePaymentAsync(dto);

        return Ok(result);
    }
    catch 
    {
      
        return StatusCode(500, new
        {
            error = "Something went wrong while processing payment"
        });
    }
}

[HttpPost("initialize")]
[HttpPost("paystack/initialize")]
public async Task<IActionResult> InitializePayment([FromBody] InitializePaymentDTO dto)
{
    try
    {
        var customerId = UserHelper.GetUserId(User);
        var result = await _paymentService.InitializeAsync(dto, customerId);

        return Ok(result);
    }
    catch (UnauthorizedAccessException ex)
    {
        return Forbid(ex.Message);
    }
    catch (InvalidOperationException ex)
    {
        return BadRequest(new { error = ex.Message });
    }
    catch (HttpRequestException)
    {
        return StatusCode(503, new
        {
            error = "Payment provider is not reachable right now. Check internet access to Paystack and try again."
        });
    }
    catch (TaskCanceledException)
    {
        return StatusCode(504, new
        {
            error = "Payment provider took too long to respond. Please try again."
        });
    }
}

[AllowAnonymous]
[HttpGet("verify/{reference}")]
[HttpGet("paystack/verify/{reference}")]
public async Task<IActionResult> VerifyPayment(string reference)
{
    var result = await _paymentService.VerifyAsync(reference);
    return Ok(result);
}

[AllowAnonymous]
[HttpPost("webhook")]
public async Task<IActionResult> Webhook()
{
    using var reader = new StreamReader(Request.Body);
    var payload = await reader.ReadToEndAsync();
    var signature = Request.Headers["x-paystack-signature"].ToString();

    await _paymentService.ProcessWebhookAsync(payload, signature);
    return Ok();
}

    // =======================
    // GET PAYMENT BY ORDER
    // =======================

    [HttpGet("order/{orderId:guid}")]
    public async Task<IActionResult> GetByOrder(Guid orderId)
    {
        var payment = await _paymentService.GetByOrderIdAsync(orderId);
        if (payment == null)
            return NotFound();

        return Ok(payment);
    }
}
