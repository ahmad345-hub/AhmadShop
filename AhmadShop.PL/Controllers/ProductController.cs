
using AhmadShop.BLL;
using AhmadShop.BLL.Common;
using AhmadShop.DAL.DTO.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AhmadShop.PL.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ProductController : ControllerBase
    {
        private readonly IProductService _productService;

        public ProductController(IProductService productService)
        {
            _productService = productService;
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            [FromForm] ProductRequest request,
            CancellationToken cancellationToken)
        {
            var result = await _productService.CreateAsync(request, cancellationToken);

            if (!result.IsSuccess)
                return GetErrorResponse(result);

            return Ok(result.Data);
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var result = await _productService.GetAllAsync(cancellationToken);

            if (!result.IsSuccess)
                return GetErrorResponse(result);

            return Ok(result.Data);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _productService.GetByIdAsync(id);

            if (!result.IsSuccess)
                return GetErrorResponse(result);

            return Ok(result.Data);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(
            int id,
            [FromForm] ProductRequest request,
            CancellationToken cancellationToken)
        {
            var result = await _productService.UpdateAsync(
                id,
                request,
                cancellationToken);

            if (!result.IsSuccess)
                return GetErrorResponse(result);

            return Ok(result.Data);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _productService.DeleteAsync(id);

            if (!result.IsSuccess)
                return GetErrorResponse(result);

            return NoContent();
        }

        // Handle Errors
        private IActionResult GetErrorResponse<T>(Result<T> result)
        {
            return result.ErrorType switch
            {
                ErrorType.Validation => BadRequest(result.Errors),
                ErrorType.UnAuthorized => Unauthorized(result.Errors),
                ErrorType.Forbidden => StatusCode(403, result.Errors),
                ErrorType.NotFound => NotFound(result.Errors),
                ErrorType.Conflict => Conflict(result.Errors),
                _ => BadRequest(result.Errors)
            };
        }
    }
}
