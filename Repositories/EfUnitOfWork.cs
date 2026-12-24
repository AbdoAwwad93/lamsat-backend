using LamsatBeauty.Api.Data;

namespace LamsatBeauty.Api.Repositories;

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    public EfUnitOfWork(
        AppDbContext db,
        ICatalogRepository catalog,
        IOrderRepository orders,
        IAdminRepository admin,
        IMediaRepository media,
        IRefreshTokenRepository refreshTokens)
    {
        _db = db;
        Catalog = catalog;
        Orders = orders;
        Admin = admin;
        Media = media;
        RefreshTokens = refreshTokens;
    }

    public ICatalogRepository Catalog { get; }
    public IOrderRepository Orders { get; }
    public IAdminRepository Admin { get; }
    public IMediaRepository Media { get; }
    public IRefreshTokenRepository RefreshTokens { get; }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var result = await operation();
        await transaction.CommitAsync();
        return result;
    }
}
