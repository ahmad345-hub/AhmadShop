using AhmadShop.DAL.Model;
using System.Threading;
using System.Threading.Tasks;

namespace AhmadShop.DAL.Repositires
{
    public interface IUnitofwork
    {
        IGenericRepositry<Category> Categories { get; }
        IGenericRepositry<Product> Products { get; }
        IGenericRepositry<RefreshToken> RefreshTokens { get; }

        Task<int> SaveChangeAsync(CancellationToken cancellationToken = default);
    }
}