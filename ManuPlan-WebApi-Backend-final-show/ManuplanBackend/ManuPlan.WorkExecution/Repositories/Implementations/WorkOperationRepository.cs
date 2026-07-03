using ManuPlan.WorkExecution.Data;
using ManuPlan.WorkExecution.DTOs;
using ManuPlan.WorkExecution.Enums;
using ManuPlan.WorkExecution.Models;
using ManuPlan.WorkExecution.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.WorkExecution.Repositories.Implementations
{
    public class WorkOperationRepository : IWorkOperationRepository
    {
        private readonly WorkExecutionDbContext _context;

        public WorkOperationRepository(WorkExecutionDbContext context)
        {
            _context = context;
        }

        public async Task<WorkOperation> CreateAsync(WorkOperation operation)
        {
            _context.Operations.Add(operation);
            await _context.SaveChangesAsync();
            return operation;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var operation = await _context.Operations.FirstOrDefaultAsync(o => o.OpID == id);

            if (operation == null) return false;

            _context.Operations.Remove(operation);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<WorkOperation> GetByIdAsync(Guid id)
        {
            return await _context.Operations
                .FirstOrDefaultAsync(
                    o => o.OpID == id);
        }

        public async Task<IEnumerable<WorkOperation>> GetByWorkOrderAsync(Guid woid)
        {
            return await _context.Operations.AsNoTracking().Where(o => o.WOID == woid).OrderBy(o => o.OpSeq).ToListAsync();
        }

        public async Task<bool> IsDuplicateOpSeqAsync(Guid woid, int opSeq)
        {
            return await _context.Operations
                .AnyAsync(o =>
                    o.WOID == woid &&
                    o.OpSeq == opSeq);
        }

        public async Task<WorkOperation> UpdateAsync(WorkOperation operation)
        {
            _context.Operations.Update(operation);
            await _context.SaveChangesAsync();
            return operation;
        }

        public async Task<IEnumerable<WorkOperation>> GetByWorkCenterAsync(Guid workCenterId)
        {
            return await _context.Operations
                .Where(o => o.WorkCenterID == workCenterId)
                .ToListAsync();
        }

        public async Task HoldAllInProgressByWorkCenterAsync(Guid workCenterId)
        {
            var ops = await _context.Operations
        .Where(o =>
            o.WorkCenterID == workCenterId &&
            o.Status == OperationStatus.InProgress)
        .ToListAsync();

            if (!ops.Any()) return;

            foreach (var op in ops)
                op.Status = OperationStatus.OnHold;

            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<WorkOperation>> GetByDateRangeAsync(Guid? productId, DateTime from, DateTime to)
        {
            // Join against WorkOrders so we can filter by ProductID when requested.
            var query = _context.Operations.AsNoTracking()
                .Join(_context.WorkOrders.AsNoTracking(),
                    op => op.WOID,
                    wo => wo.WOID,
                    (op, wo) => new { op, wo })
                .Where(x => x.op.StartAt != null && x.op.StartAt >= from && x.op.StartAt <= to);

            if (productId.HasValue)
                query = query.Where(x => x.wo.ProductID == productId.Value);

            return await query.Select(x => x.op).ToListAsync();
        }

        public async Task<IEnumerable<WorkOperation>> GetByAssignedOperatorAsync(Guid operatorId)
        {
            return await _context.Operations.AsNoTracking()
                .Where(o => o.AssignedToFK == operatorId)
                .OrderBy(o => o.OpSeq)
                .ToListAsync();
        }
    }
}
