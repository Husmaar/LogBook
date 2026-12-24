#nullable enable
using System.Threading;

namespace LogBook.Core.Import
{
    /// <summary>Process-wide gate so only one import writes at a time. Registered as a singleton.</summary>
    public sealed class ImportLock
    {
        private readonly SemaphoreSlim _gate = new(1, 1);

        public bool IsBusy => _gate.CurrentCount == 0;

        /// <summary>Takes the lock without waiting. Returns false when another import is running.</summary>
        public bool TryEnter() => _gate.Wait(0);

        public void Exit() => _gate.Release();
    }
}
