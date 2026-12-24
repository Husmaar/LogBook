#nullable enable
using System;

namespace LogBook.Tests.Auth.TestSupport
{
    /// <summary>A clock the tests move by hand, for lockout windows, token expiry and revalidation intervals.</summary>
    public sealed class TestTimeProvider : TimeProvider
    {
        public TestTimeProvider(DateTimeOffset now)
        {
            Now = now;
        }

        public DateTimeOffset Now { get; set; }

        public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Local;

        public void Advance(TimeSpan by) => Now = Now.Add(by);
    }
}
