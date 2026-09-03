using AutoMapper;
using EcomTemplate.Application.DTOs;
using EcomTemplate.Application.Interfaces.Admin;
using EcomTemplate.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcomTemplate.API.Controllers;

[ApiController]
[Route("api/admin/products/add-new-products")]
[Authorize(Roles = "Admin,SuperAdmin,Manager,Support")] 
public class NewProductsController : ControllerBase
{
    private readonly IAddProducts _repo;
    private readonly IMapper _mapper;

    public NewProductsController(IAddProducts repo, IMapper mapper)
    {
        _repo = repo;
        _mapper = mapper;
    }

[HttpPost]
public async Task<IActionResult> AddNewProducts([FromBody] List<ProductDTO> productsDTO)
{
    var products = _mapper.Map<List<Product>>(productsDTO);

    var result = await _repo.AddNewProducts(products);

    var response = _mapper.Map<List<ProductDTO>>(result);

    return Ok(response);
}

[HttpPost("images")]
[RequestSizeLimit(10_000_000)]
public async Task<IActionResult> UploadProductImage(IFormFile file)
{
    if (file == null || file.Length == 0)
    {
        return BadRequest(new { message = "Please select an image file." });
    }

    if (!file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
    {
        return BadRequest(new { message = "Only image files are allowed." });
    }

    var extension = Path.GetExtension(file.FileName);
    var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp",
        ".gif"
    };

    if (string.IsNullOrWhiteSpace(extension) || !allowedExtensions.Contains(extension))
    {
        return BadRequest(new { message = "Unsupported image format." });
    }

    var webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
    var uploadDirectory = Path.Combine(webRoot, "uploads", "products");
    Directory.CreateDirectory(uploadDirectory);

    var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
    var filePath = Path.Combine(uploadDirectory, fileName);

    await using (var stream = System.IO.File.Create(filePath))
    {
        await file.CopyToAsync(stream);
    }

    var fileUrl = $"{Request.Scheme}://{Request.Host}/uploads/products/{fileName}";

    return Ok(new
    {
        fileUrl,
        thumbnailUrl = fileUrl,
        previewImageUrl = fileUrl
    });
}
    
[HttpDelete("{productId:guid}")]
public async Task<IActionResult> DeleteProduct(Guid productId)
{
var deleted = await _repo.DeleteProduct(productId);


if (!deleted)
{
    return NotFound(new
    {
        Message = "Product not found"
    });
}

return Ok(new
{
    Message = "Product deleted successfully"
});


}

[HttpPut("{productId:guid}")]
public async Task<IActionResult> UpdateProduct(
Guid productId,
[FromBody] ProductDTO productDto)
{
var product = _mapper.Map<Product>(productDto);


var updatedProduct =
    await _repo.UpdateProduct(product, productId);

if (updatedProduct == null)
{
    return NotFound(new
    {
        Message = "Product not found"
    });
}

var response =
    _mapper.Map<ProductDTO>(updatedProduct);

return Ok(response);


}


}
