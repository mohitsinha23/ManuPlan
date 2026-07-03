using ManuPlan.IAM.DTOs;

namespace ManuPlan.IAM.Services.Interface
{
    public interface IOtpStore
    {
        void Save(string email, OtpEntry entry);
        OtpEntry? Get(string email);
        void Remove(string email);
    }
}
