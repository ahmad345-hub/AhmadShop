
using AhmadShop.BLL.Common;
using AhmadShop.BLL.Settings;
using AhmadShop.DAL.DTO.Requests;
using AhmadShop.DAL.Model;
using AhmadShop.DAL.Repositires;
using Mapster;
using Microsoft.Extensions.Logging;

using CategoryResponseDto = AhmadShop.DAL.DTO.Response.CategoryResponse;

namespace AhmadShop.BLL
{
    public class CategoryService : ICategoryService
    {
        private readonly IUnitofwork _unitOfWork;
        private readonly ILogger<CategoryService> _logger;

        public CategoryService(
            IUnitofwork unitOfWork,
            ILogger<CategoryService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        // Create
        public async Task<Result<object>> CreateAsync(
            CategoryRequest request,
            CancellationToken cancellationToken = default)
        {
            if (!AreTranslationValid(request.Translations))
            {
                _logger.LogWarning("Category creation failed: Invalid translations.");

                return Result<object>.Validation(
                    ["Invalid translations."]);
            }

            var englishTranslation = request.Translations
                .First(t => t.Language.Equals(
                    SupportedLanguage.Default,
                    StringComparison.OrdinalIgnoreCase));

            if (!string.Equals(
                request.Name?.Trim(),
                englishTranslation.Name.Trim(),
                StringComparison.Ordinal))
            {
                _logger.LogWarning(
                    "Category creation failed: Category name does not match English translation.");

                return Result<object>.Validation(
                    ["Category name must match the English translation."]);
            }

            var exists = await _unitOfWork.Categories.GetOneAsync(
                filter: c => c.Name == englishTranslation.Name.Trim(),
                cancellationToken: cancellationToken);

            if (exists is not null)
            {
                _logger.LogWarning(
                    "Category creation failed: Category already exists.");

                return Result<object>.Conflict(
                    ["Category already exists."]);
            }

            var category = new Category
            {
                Name = englishTranslation.Name.Trim(),
                Status = request.Status,

                Translations = request.Translations
                    .Select(t => new CategoryTranslation
                    {
                        Name = t.Name.Trim(),
                        Language = t.Language.Trim().ToLowerInvariant()
                    })
                    .ToList()
            };

            await _unitOfWork.Categories.CreateAsync(
                category, cancellationToken);

            await _unitOfWork.SaveChangeAsync(cancellationToken);

            _logger.LogInformation(
                "Category created successfully with ID {CategoryId}.",
                category.Id);

            return Result<object>.Success(null!);
        }

        // Get All
        public async Task<Result<List<CategoryResponseDto>>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            var categories = await _unitOfWork.Categories.GetAsync(
                includes: new()
                {
                    c => c.Translations
                },
                cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Retrieved {CategoryCount} categories.",
                categories.Count);

            return Result<List<CategoryResponseDto>>.Success(
                categories.Adapt<List<CategoryResponseDto>>());
        }

        // Get By Id
        public async Task<Result<CategoryResponseDto>> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            var category = await _unitOfWork.Categories.GetOneAsync(
                filter: c => c.Id == id,
                includes: new()
                {
                    c => c.Translations
                },
                cancellationToken: cancellationToken);

            if (category is null)
            {
                _logger.LogWarning(
                    "Category with ID {CategoryId} was not found.",
                    id);

                return Result<CategoryResponseDto>.NotFound(
                    ["Category not found."]);
            }

            return Result<CategoryResponseDto>.Success(
                category.Adapt<CategoryResponseDto>());
        }

        // Update
        public async Task<Result<object>> UpdateAsync(
            int id,
            CategoryRequest request,
            CancellationToken cancellationToken = default)
        {
            if (!AreTranslationValid(request.Translations))
            {
                _logger.LogWarning(
                    "Category update failed for ID {CategoryId}: Invalid translations.",
                    id);

                return Result<object>.Validation(
                    ["Invalid translations."]);
            }

            var englishTranslation = request.Translations
                .First(t => t.Language.Equals(
                    SupportedLanguage.Default,
                    StringComparison.OrdinalIgnoreCase));

            if (!string.Equals(
                request.Name?.Trim(),
                englishTranslation.Name.Trim(),
                StringComparison.Ordinal))
            {
                _logger.LogWarning(
                    "Category update failed for ID {CategoryId}: Category name does not match English translation.",
                    id);

                return Result<object>.Validation(
                    ["Category name must match the English translation."]);
            }

            var category = await _unitOfWork.Categories.GetOneAsync(
                filter: c => c.Id == id,
                includes: new()
                {
                    c => c.Translations
                },
                tracked: true,
                cancellationToken: cancellationToken);

            if (category is null)
            {
                _logger.LogWarning(
                    "Category update failed: Category with ID {CategoryId} was not found.",
                    id);

                return Result<object>.NotFound(
                    ["Category not found."]);
            }

            var exists = await _unitOfWork.Categories.GetOneAsync(
                filter: c =>
                    c.Id != id &&
                    c.Name == englishTranslation.Name.Trim(),
                cancellationToken: cancellationToken);

            if (exists is not null)
            {
                _logger.LogWarning(
                    "Category update failed for ID {CategoryId}: Another category with the same name already exists.",
                    id);

                return Result<object>.Conflict(
                    ["Another category with this name already exists."]);
            }

            category.Name = englishTranslation.Name.Trim();
            category.Status = request.Status;

            foreach (var translationRequest in request.Translations)
            {
                var language = translationRequest.Language.Trim()
                    .ToLowerInvariant();

                var existingTranslation = category.Translations
                    .FirstOrDefault(t => t.Language == language);

                if (existingTranslation is not null)
                {
                    existingTranslation.Name = translationRequest.Name.Trim();
                }
                else
                {
                    category.Translations.Add(new CategoryTranslation
                    {
                        Name = translationRequest.Name.Trim(),
                        Language = language
                    });
                }
            }

            var requestedLanguages = request.Translations
                .Select(t => t.Language.Trim().ToLowerInvariant())
                .ToHashSet();

            var translationsToRemove = category.Translations
                .Where(t => !requestedLanguages.Contains(t.Language))
                .ToList();

            foreach (var translation in translationsToRemove)
            {
                category.Translations.Remove(translation);
            }

            await _unitOfWork.Categories.UpdateAsync(
                category, cancellationToken);

            await _unitOfWork.SaveChangeAsync(cancellationToken);

            _logger.LogInformation(
                "Category with ID {CategoryId} updated successfully.",
                id);

            return Result<object>.Success(null!);
        }

        // Delete
        public async Task<Result<object>> DeleteAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            var category = await _unitOfWork.Categories.FindAsync(
                id,
                cancellationToken);

            if (category is null)
            {
                _logger.LogWarning(
                    "Category deletion failed: Category with ID {CategoryId} was not found.",
                    id);

                return Result<object>.NotFound(
                    ["Category not found."]);
            }

            await _unitOfWork.Categories.RemoveAsync(
                category, cancellationToken);

            await _unitOfWork.SaveChangeAsync(cancellationToken);

            _logger.LogInformation(
                "Category with ID {CategoryId} deleted successfully.",
                id);

            return Result<object>.Success(null!);
        }

        // Validate Translations
        private static bool AreTranslationValid(
            List<CategoryTranslationRequest>? translations)
        {
            if (translations is null || translations.Count == 0)
                return false;

            if (translations.Any(t =>
                t is null ||
                string.IsNullOrWhiteSpace(t.Name) ||
                string.IsNullOrWhiteSpace(t.Language)))
                return false;

            var languages = translations
                .Select(t => t.Language.Trim())
                .ToList();

            if (languages.Distinct(
                StringComparer.OrdinalIgnoreCase).Count() != languages.Count)
                return false;

            return languages.Count == SupportedLanguage.Languages.Length
                && SupportedLanguage.Languages.All(language =>
                    languages.Contains(
                        language,
                        StringComparer.OrdinalIgnoreCase));
        }
    }
}
