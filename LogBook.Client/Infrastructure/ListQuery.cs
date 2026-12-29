using Microsoft.AspNetCore.Mvc;

namespace LogBook.Client.Infrastructure;

/// <summary>
/// The search, status filter and page number of an admin list. They follow along in the query string of the create,
/// edit and delete pages, so that the user returns to the list as they left it.
/// </summary>
public static class ListQuery
{
    private static readonly string[] Keys = ["q", "status", "p"];

    public static RouteValueDictionary Values(HttpRequest request)
    {
        var values = new RouteValueDictionary();
        foreach (var key in Keys)
        {
            var value = request.Query[key];
            if (!string.IsNullOrEmpty(value)) values[key] = value.Count == 1 ? value.ToString() : value.ToArray();
        }
        return values;
    }

    /// <summary>Link to a page in the same folder that keeps the list's query.</summary>
    public static string? ListPage(this IUrlHelper url, string page, object? id = null)
    {
        var values = Values(url.ActionContext.HttpContext.Request);
        if (id is not null) values["id"] = id;
        return url.Page(page, values);
    }
}
