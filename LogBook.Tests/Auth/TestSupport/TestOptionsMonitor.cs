#nullable enable
using System;

using Microsoft.Extensions.Options;

namespace LogBook.Tests.Auth.TestSupport
{
    /// <summary>IOptionsMonitor whose value a test can replace, simulating an edit to appsettings.json.</summary>
    public sealed class TestOptionsMonitor<T> : IOptionsMonitor<T> where T : class
    {
        public TestOptionsMonitor(T value)
        {
            CurrentValue = value;
        }

        public T CurrentValue { get; set; }

        public T Get(string? name) => CurrentValue;

        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
