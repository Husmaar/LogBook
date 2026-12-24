using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace LogBook.Client.Infrastructure;

public static class ModelStateExtensions
{
    /// <summary>
    /// Replaces whatever the model binder recorded for the key (e.g. "The value '' is invalid." when an
    /// empty select option is posted for a non-nullable id) with a single message.
    /// </summary>
    public static void SetError(this ModelStateDictionary modelState, string key, string message)
    {
        var attempted = modelState.TryGetValue(key, out var entry) ? entry.AttemptedValue : null;
        modelState.Remove(key);
        modelState.SetModelValue(key, attempted, attempted);
        modelState.AddModelError(key, message);
    }
}
