
using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Enums;

namespace ManuPlan.ReportAndKPI.Services
{
    public interface IReportService
    {
        Task<IEnumerable<ReportResponseDto>> GetAllAsync(ReportScope? scope = null, DateTime? from = null, DateTime?
to = null);
        Task<ReportResponseDto?> GetByIdAsync(Guid id);
        Task<ReportResponseDto> CreateAsync(ReportCreateDto dto);
        Task<bool> UpdateAsync(Guid id, ReportUpdateDto dto);
        Task<bool> DeleteAsync(Guid id);
    }
}