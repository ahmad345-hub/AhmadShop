
using AhmadShop.BLL;
using AhmadShop.DAL.DTO.Requests;
using AhmadShop.PL.Authorization;
using AhmadShop.PL.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AhmadShop.PL.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = AppPolicies.AdminOrSuperAdmin)]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _service;

        public CategoriesController(ICategoryService service)
        {
            _service = service;
        }

        // GET: api/Categories
        [HttpGet]
        public async Task<IActionResult> GetAll(
            CancellationToken cancellationToken)
        {
            var result = await _service.GetAllAsync(cancellationToken);

            if (!result.IsSuccess)
                return result.ToErrorResponse();

            return Ok(result.Data);
        }

        // GET: api/Categories/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(
            int id,
            CancellationToken cancellationToken)
        {
            var result = await _service.GetByIdAsync(id, cancellationToken);

            if (!result.IsSuccess)
                return result.ToErrorResponse();

            return Ok(result.Data);
        }

        // POST: api/Categories
        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] CategoryRequest request,
            CancellationToken cancellationToken)
        {
            var result = await _service.CreateAsync(request, cancellationToken);

            if (!result.IsSuccess)
                return result.ToErrorResponse();

            return Ok(new
            {
                message = "Category created successfully."
            });
        }

        // PUT: api/Categories/5
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] CategoryRequest request,
            CancellationToken cancellationToken)
        {
            var result = await _service.UpdateAsync(id, request, cancellationToken);

            if (!result.IsSuccess)
                return result.ToErrorResponse();

            return Ok(new
            {
                message = "Category updated successfully."
            });
        }

        // DELETE: api/Categories/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(
            int id,
            CancellationToken cancellationToken)
        {
            var result = await _service.DeleteAsync(id, cancellationToken);

            if (!result.IsSuccess)
                return result.ToErrorResponse();

            return Ok(new
            {
                message = "Category deleted successfully."
            });
        }
    }
}
