#nullable enable
using System.Threading.Tasks;

using LogBook.Core.Data;

namespace LogBook.Core.Services
{
    /// <summary>Tells the club's boat maintainers that a boat was reported damaged. Never throws: the report is already saved.</summary>
    public interface IBoatDamageNotifier
    {
        Task NotifyAsync(Boats boat, long? boatCategoryId, Rowers reportedBy, string? description, string? message);
    }
}
