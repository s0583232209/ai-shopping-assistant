using Shop.Domain.Entities;
namespace Shop.Services.Interfaces
{
    public interface ISettingsRepository
    {
        Task<List<StoreSetting>> GetAllAsync(CancellationToken ct);
    }
}
