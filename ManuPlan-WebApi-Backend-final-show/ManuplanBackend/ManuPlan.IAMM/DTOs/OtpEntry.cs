namespace ManuPlan.IAM.DTOs
{
    public class OtpEntry
    {
        public string Otp { get; set; }
        public DateTime ExpiresAt { get; set; }
        public Guid UserId { get; set; }
        public string Email { get; set; }
    }
}
