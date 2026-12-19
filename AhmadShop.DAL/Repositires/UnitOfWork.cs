using AhmadShop.DAL.Data;
using AhmadShop.DAL.Model;

namespace AhmadShop.DAL.Repositires
{
    public class UnitOfWork : IUnitofwork
    {
        private readonly ApplicationDbContext _context;

        private IGenericRepositry<Category>? _categories;
        private IGenericRepositry<Product>? _products;
        private IGenericRepositry<RefreshToken>? _refreshTokens;

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
        }

        public IGenericRepositry<Category> Categories
        {
            get
            {
                if (_categories is null)
                {
                    _categories = new GenericRepository<Category>(_context);
                }

                return _categories;
            }
        }

        public IGenericRepositry<Product> Products
        {
            get
            {
                if (_products is null)
                {
                    _products = new GenericRepository<Product>(_context);
                }

                return _products;
            }
        }

        public IGenericRepositry<RefreshToken> RefreshTokens
        {
            get
            {
                if (_refreshTokens is null)
                {
                    _refreshTokens = new GenericRepository<RefreshToken>(_context);
                }

                return _refreshTokens;
            }
        }

        public async Task<int> SaveChangeAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
    }
}