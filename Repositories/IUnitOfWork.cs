namespace LamsatBeauty.Api.Repositories;

public interface IUnitOfWork
{
    ICatalogRepository Catalog { get; }
    IOrderRepository Orders { get; }
    IAdminRepository Admin { get; }
    IMediaRepository Media { get; }
    IRefreshTokenRepository RefreshTokens { get; }

    Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation);
}
