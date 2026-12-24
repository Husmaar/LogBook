#nullable enable
using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

using LogBook.Core.Data;

namespace LogBook.Core.Logging
{
    /// <summary>
    /// Entries on their way from the loggers to the database, so logging never waits for, or fails with, the database.
    /// Bounded: when the database cannot keep up, new entries are counted and dropped instead of filling the memory.
    /// </summary>
    public sealed class SystemLogQueue
    {
        private const int Capacity = 10_000;

        private readonly Channel<SystemLog> _channel = Channel.CreateBounded<SystemLog>(new BoundedChannelOptions(Capacity));
        private int _dropped;

        public void Enqueue(SystemLog entry)
        {
            if (!_channel.Writer.TryWrite(entry)) Interlocked.Increment(ref _dropped);
        }

        /// <summary>False when the queue is completed and empty.</summary>
        public ValueTask<bool> WaitToReadAsync(CancellationToken cancellationToken = default) => _channel.Reader.WaitToReadAsync(cancellationToken);

        public List<SystemLog> Take(int max)
        {
            var entries = new List<SystemLog>();
            while (entries.Count < max && _channel.Reader.TryRead(out var entry)) entries.Add(entry);
            return entries;
        }

        /// <summary>How many entries were dropped since the last call.</summary>
        public int TakeDropped() => Interlocked.Exchange(ref _dropped, 0);

        public void Complete() => _channel.Writer.TryComplete();
    }
}
