
using Microsoft.Extensions.Caching.Memory;

namespace SADAssignment.Services
{
    public class AttendanceAttemptLimiter
    {
        private const int MaxAttempts = 5;
        private static readonly TimeSpan LockoutDuration =
            TimeSpan.FromMinutes(5);

        private readonly IMemoryCache _cache;
        private readonly object _sync = new();

        public AttendanceAttemptLimiter(IMemoryCache cache)
        {
            _cache = cache;
        }

        private class AttemptState
        {
            public int FailedAttempts { get; set; }
            public DateTimeOffset? LockedUntil { get; set; }
        }

        private static string GetKey(
            string studentId,
            int sessionId)
        {
            return $"attendance-attempts:{studentId}:{sessionId}";
        }

        public bool IsLockedOut(
            string studentId,
            int sessionId,
            out int remainingSeconds)
        {
            lock (_sync)
            {
                remainingSeconds = 0;

                var key = GetKey(studentId, sessionId);

                if (!_cache.TryGetValue(
                    key, out AttemptState? state) || state == null)
                {
                    return false;
                }

                if (state.LockedUntil is not null)
                {
                    var remaining =
                        state.LockedUntil.Value - DateTimeOffset.UtcNow;

                    if (remaining > TimeSpan.Zero)
                    {
                        remainingSeconds =
                            (int)Math.Ceiling(remaining.TotalSeconds);

                        return true;
                    }

                    _cache.Remove(key);
                }

                return false;
            }
        }

        public int RecordFailedAttempt(
            string studentId,
            int sessionId)
        {
            lock (_sync)
            {
                var key = GetKey(studentId, sessionId);

                if (!_cache.TryGetValue(
                    key, out AttemptState? state) || state == null)
                {
                    state = new AttemptState();
                }

                state.FailedAttempts++;

                if (state.FailedAttempts >= MaxAttempts)
                {
                    state.LockedUntil =
                        DateTimeOffset.UtcNow.Add(LockoutDuration);
                }

                _cache.Set(
                    key,
                    state,
                    new MemoryCacheEntryOptions()
                        .SetAbsoluteExpiration(
                            DateTimeOffset.UtcNow.Add(LockoutDuration)));

                return Math.Max(
                    0,
                    MaxAttempts - state.FailedAttempts);
            }
        }

        public void ResetAttempts(
            string studentId,
            int sessionId)
        {
            lock (_sync)
            {
                _cache.Remove(GetKey(studentId, sessionId));
            }
        }
    }
}
