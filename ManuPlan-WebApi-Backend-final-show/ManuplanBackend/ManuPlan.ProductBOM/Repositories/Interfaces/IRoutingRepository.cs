using ManuPlan.ProductBOM.Models;



namespace ManuPlan.ProductBOM.Repositories.Interfaces
{
    public interface IRoutingRepository
    {
        Task<IEnumerable<Routing>> GetAllAsync();
        Task<Routing?> GetByIdAsync(Guid id);
        Task<IEnumerable<Routing>> GetByProductIdAsync(Guid productId);
        Task AddAsync(Routing routing);
        Task UpdateAsync(Routing routing);
        Task DeleteAsync(Guid id);
    }
}