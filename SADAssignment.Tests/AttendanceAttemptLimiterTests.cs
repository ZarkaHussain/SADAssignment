
using Microsoft.Extensions.Caching.Memory;
using SADAssignment.Services;
using Xunit;

namespace SADAssignment.Tests
{
    public class AttendanceAttemptLimiterTests
    {
        private static AttendanceAttemptLimiter CreateLimiter()
        {
            var cache = new MemoryCache(
                new MemoryCacheOptions());

            return new AttendanceAttemptLimiter(cache);
        }

        [Fact]
        public void RecordFailedAttempt_FirstFourAttempts_DoNotLockStudent()
        {
            var limiter = CreateLimiter();

            for (int attempt = 1; attempt <= 4; attempt++)
            {
                int remaining = limiter.RecordFailedAttempt(
                    "student-1", 10);

                Assert.Equal(5 - attempt, remaining);

                Assert.False(limiter.IsLockedOut(
                    "student-1", 10, out _));
            }
        }

        [Fact]
        public void RecordFailedAttempt_FifthAttempt_LocksStudent()
        {
            var limiter = CreateLimiter();

            for (int i = 0; i < 5; i++)
            {
                limiter.RecordFailedAttempt("student-1", 10);
            }

            bool isLocked = limiter.IsLockedOut(
                "student-1", 10, out int remainingSeconds);

            Assert.True(isLocked);
            Assert.InRange(remainingSeconds, 1, 300);
        }

        [Fact]
        public void Lockout_DoesNotAffectOtherStudentsOrSessions()
        {
            var limiter = CreateLimiter();

            for (int i = 0; i < 5; i++)
            {
                limiter.RecordFailedAttempt("student-1", 10);
            }

            Assert.True(limiter.IsLockedOut(
                "student-1", 10, out _));

            Assert.False(limiter.IsLockedOut(
                "student-2", 10, out _));

            Assert.False(limiter.IsLockedOut(
                "student-1", 20, out _));
        }

        [Fact]
        public void ResetAttempts_ClearsPreviousFailures()
        {
            var limiter = CreateLimiter();

            for (int i = 0; i < 4; i++)
            {
                limiter.RecordFailedAttempt("student-1", 10);
            }

            limiter.ResetAttempts("student-1", 10);

            int remaining = limiter.RecordFailedAttempt(
                "student-1", 10);

            Assert.Equal(4, remaining);

            Assert.False(limiter.IsLockedOut(
                "student-1", 10, out _));
        }

        [Fact]
        public void ResetAttempts_ClearsExistingLockout()
        {
            var limiter = CreateLimiter();

            for (int i = 0; i < 5; i++)
            {
                limiter.RecordFailedAttempt("student-1", 10);
            }

            Assert.True(limiter.IsLockedOut(
                "student-1", 10, out _));

            limiter.ResetAttempts("student-1", 10);

            Assert.False(limiter.IsLockedOut(
                "student-1", 10, out _));
        }
    }
}
