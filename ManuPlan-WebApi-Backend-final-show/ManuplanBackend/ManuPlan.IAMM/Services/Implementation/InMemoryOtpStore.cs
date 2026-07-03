using System.Collections.Concurrent;
using ManuPlan.IAM.DTOs;
using ManuPlan.IAM.Services.Interface;

namespace ManuPlan.IAM.Services.Implementation
{
    public class InMemoryOtpStore : IOtpStore
    {
        private readonly ConcurrentDictionary<string, OtpEntry> _store = new();

        public void Save(string email, OtpEntry entry)
            => _store[email] = entry;

        public OtpEntry? Get(string email)
            => _store.TryGetValue(email, out var e) ? e : null;

        public void Remove(string email)
            => _store.TryRemove(email, out _);
    }
}
