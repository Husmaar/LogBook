using Microsoft.EntityFrameworkCore;

namespace LogBook.Client.Infrastructure;

public interface IPaged
{
    int Total { get; }
    int Page { get; }
    int PageSize { get; }
    int From { get; }
    int To { get; }
    bool HasPrev { get; }
    bool HasNext { get; }
}

public sealed class Paged<T> : IPaged
{
    public static readonly Paged<T> Empty = new(Array.Empty<T>(), 0, 1, 1);

    public Paged(IReadOnlyList<T> items, int total, int page, int pageSize)
    {
        Items = items;
        Total = total;
        Page = page;
        PageSize = pageSize;
    }

    public IReadOnlyList<T> Items { get; }
    public int Total { get; }
    public int Page { get; }
    public int PageSize { get; }
    public int From => Total == 0 ? 0 : (Page - 1) * PageSize + 1;
    public int To => Math.Min(Page * PageSize, Total);
    public bool HasPrev => Page > 1;
    public bool HasNext => To < Total;
}

public static class PagingExtensions
{
    public static async Task<Paged<T>> ToPagedAsync<T>(this IQueryable<T> query, int page, int pageSize)
    {
        var total = await query.CountAsync();
        var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, lastPage);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new Paged<T>(items, total, page, pageSize);
    }
}
