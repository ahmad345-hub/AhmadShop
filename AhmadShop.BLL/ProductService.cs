
using AhmadShop.BLL.Common;
using AhmadShop.DAL.DTO.Requests;
using AhmadShop.DAL.DTO.Response;
using AhmadShop.DAL.Model;
using AhmadShop.DAL.Repositires;
using Mapster;
using Microsoft.Extensions.Logging;
using System.Linq.Expressions;

namespace AhmadShop.BLL
{
    public class ProductService : IProductService
    {
        private readonly IUnitofwork _unitOfWork;
        private readonly IFileService _fileService;
        private readonly ILogger<ProductService> _logger;

        public ProductService(
            IUnitofwork unitOfWork,
            IFileService fileService,
            ILogger<ProductService> logger)
        {
            _unitOfWork = unitOfWork;
            _fileService = fileService;
            _logger = logger;
        }

        // Create Product
        public async Task<Result<ProductResponse>> CreateAsync(
            ProductRequest request,
            CancellationToken cancellationToken = default)
        {
            var product = new Product
            {
                Price = request.Price ?? 0,
                Quantity = request.Quantity ?? 0,
                Rate = request.Rate ?? 0,
                Discount = request.Discount ?? 0,
                CategoryId = request.CategoryId ?? 0
            };

            // Upload image
            if (request.MainImage is not null)
            {
                var imageName = await _fileService.UploadAsync(
                    request.MainImage,
                    cancellationToken
                );

                product.MainImag = imageName ?? string.Empty;
            }

            // Add translations
            if (request.Translations is not null)
            {
                foreach (var translation in request.Translations)
                {
                    product.Translations.Add(
                        translation.Adapt<ProductTranslation>()
                    );
                }
            }

            await _unitOfWork.Products.CreateAsync(
                product,
                cancellationToken
            );

            await _unitOfWork.SaveChangeAsync(cancellationToken);

            _logger.LogInformation(
                "Product created successfully with ID {ProductId}.",
                product.Id);

            return Result<ProductResponse>.Success(
                product.Adapt<ProductResponse>());
        }

        // Get All Products
        public async Task<Result<List<ProductResponse>>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            var products = await _unitOfWork.Products.GetAsync(
                includes: new List<Expression<Func<Product, object>>>
                {
                    p => p.Translations
                },
                cancellationToken: cancellationToken
            );

            _logger.LogInformation(
                "Retrieved {ProductCount} products.",
                products.Count);

            return Result<List<ProductResponse>>.Success(
                products.Adapt<List<ProductResponse>>());
        }

        // Get Product By Id
        public async Task<Result<ProductResponse>> GetByIdAsync(int id)
        {
            var product = await _unitOfWork.Products.GetOneAsync(
                p => p.Id == id,
                new List<Expression<Func<Product, object>>>
                {
                    p => p.Translations
                }
            );

            if (product is null)
            {
                _logger.LogWarning(
                    "Product with ID {ProductId} was not found.",
                    id);

                return Result<ProductResponse>.NotFound(
                    ["Product not found."]);
            }

            return Result<ProductResponse>.Success(
                product.Adapt<ProductResponse>());
        }

        // Update Product
        public async Task<Result<ProductResponse>> UpdateAsync(
            int id,
            ProductRequest request,
            CancellationToken cancellationToken = default)
        {
            var product = await _unitOfWork.Products.GetOneAsync(
                p => p.Id == id,
                new List<Expression<Func<Product, object>>>
                {
                    p => p.Translations
                },
                tracked: true,
                cancellationToken: cancellationToken
            );

            if (product is null)
            {
                _logger.LogWarning(
                    "Product update failed: Product with ID {ProductId} was not found.",
                    id);

                return Result<ProductResponse>.NotFound(
                    ["Product not found."]);
            }

            // Update only provided properties
            if (request.Price.HasValue)
                product.Price = request.Price.Value;

            if (request.Quantity.HasValue)
                product.Quantity = request.Quantity.Value;

            if (request.Rate.HasValue)
                product.Rate = request.Rate.Value;

            if (request.Discount.HasValue)
                product.Discount = request.Discount.Value;

            if (request.CategoryId.HasValue)
                product.CategoryId = request.CategoryId.Value;

            // Update image if a new image was uploaded
            if (request.MainImage is not null)
            {
                var newImageName = await _fileService.UploadAsync(
                    request.MainImage,
                    cancellationToken
                );

                if (newImageName is not null)
                {
                    var oldImage = product.MainImag;

                    product.MainImag = newImageName;

                    if (!string.IsNullOrWhiteSpace(oldImage))
                        _fileService.Delete(oldImage);
                }
            }

            // Update translations only if provided
            if (request.Translations is not null)
            {
                product.Translations.Clear();

                foreach (var translationRequest in request.Translations)
                {
                    product.Translations.Add(
                        translationRequest.Adapt<ProductTranslation>()
                    );
                }
            }

            await _unitOfWork.Products.UpdateAsync(
                product,
                cancellationToken
            );

            await _unitOfWork.SaveChangeAsync(cancellationToken);

            _logger.LogInformation(
                "Product with ID {ProductId} updated successfully.",
                id);

            return Result<ProductResponse>.Success(
                product.Adapt<ProductResponse>());
        }

        // Delete Product
        public async Task<Result<object>> DeleteAsync(int id)
        {
            var product = await _unitOfWork.Products.GetOneAsync(
                p => p.Id == id,
                tracked: true
            );

            if (product is null)
            {
                _logger.LogWarning(
                    "Product deletion failed: Product with ID {ProductId} was not found.",
                    id);

                return Result<object>.NotFound(
                    ["Product not found."]);
            }

            if (!string.IsNullOrWhiteSpace(product.MainImag))
                _fileService.Delete(product.MainImag);

            await _unitOfWork.Products.RemoveAsync(product);

            await _unitOfWork.SaveChangeAsync();

            _logger.LogInformation(
                "Product with ID {ProductId} deleted successfully.",
                id);

            return Result<object>.Success(null!);
        }
    }
}
