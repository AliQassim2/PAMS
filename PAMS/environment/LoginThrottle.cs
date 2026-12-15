namespace PAMS.environment
{
    /// <summary>
    /// Slows down password guessing: after MaxFailures wrong passwords for one username,
    /// that username is locked for LockDuration. Kept in memory for the app session.
    /// </summary>
    public class LoginThrottle
    {
        public const int MaxFailures = 5;
        public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(1);

        private readonly Func<DateTime> now;
        private readonly Dictionary<string, (int Failures, DateTime? LockedUntil)> state =
            new(StringComparer.OrdinalIgnoreCase);

        public LoginThrottle(Func<DateTime>? clock = null)
        {
            now = clock ?? (() => DateTime.UtcNow);
        }

        /// <summary>Time left on the lock, or null when the username may try again.</summary>
        public TimeSpan? LockedFor(string username)
        {
            if (state.TryGetValue(username, out var s) && s.LockedUntil is DateTime until)
            {
                if (until > now())
                    return until - now();
                state.Remove(username); // lock expired: start counting again
            }
            return null;
        }

        public void RecordFailure(string username)
        {
            state.TryGetValue(username, out var s);
            int failures = s.Failures + 1;
            state[username] = failures >= MaxFailures
                ? (0, now() + LockDuration)
                : (failures, null);
        }

        public void RecordSuccess(string username) => state.Remove(username);
    }
}
