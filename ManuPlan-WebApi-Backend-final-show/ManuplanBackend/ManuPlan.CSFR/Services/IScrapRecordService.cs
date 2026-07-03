using ManuPlan.CSFR.DTOs;
using ManuPlan.CSFR.Models;

namespace ManuPlan.CSFR.Services
{
    public interface IScrapRecordService
    {
        Task<IEnumerable<ScrapRecord>> GetAllAsync(Guid? woid = null, Guid? productId = null, DateTime? from = null, DateTime? to = null);
        Task<ScrapRecord?> GetByIdAsync(Guid id);
        Task<ScrapRecord> CreateAsync(ScrapRecordCreateDto dto);
        Task<bool> UpdateAsync(Guid id, ScrapRecordUpdateDto dto);
        Task<bool> DeleteAsync(Guid id);
        Task<IEnumerable<ScrapSummaryDto>> GetSummaryByProductAsync(DateTime? from = null, DateTime? to = null);
        Task<IEnumerable<ScrapReasonSummaryDto>> GetSummaryByReasonAsync(DateTime? from = null, DateTime? to = null);
        Task<ScrapRecordResponseDto?> GetByIdEnrichedAsync(Guid id);
    }
}
