namespace EventPlatform.Web.Models.Entities;

/// <summary>Something the organizer can put in order: page sections, section items and form fields.</summary>
public interface ISortable
{
    int Id { get; }
    int SortOrder { get; set; }
}

public static class SortableExtensions
{
    /// <summary>Swaps an item with its neighbour. Does nothing at either end of the list.</summary>
    public static void Move<T>(this IEnumerable<T> items, int id, bool up) where T : ISortable
    {
        var ids = items.OrderBy(i => i.SortOrder).Select(i => i.Id).ToList();
        var from = ids.IndexOf(id);
        var to = up ? from - 1 : from + 1;
        if (from < 0 || to < 0 || to >= ids.Count) return;
        (ids[from], ids[to]) = (ids[to], ids[from]);
        items.Arrange(ids);
    }

    /// <summary>Numbers the items in the given order. Items that are not listed go to the end.</summary>
    public static void Arrange<T>(this IEnumerable<T> items, IList<int> ids) where T : ISortable
    {
        var order = 1;
        foreach (var item in items.OrderBy(i => ids.Contains(i.Id) ? ids.IndexOf(i.Id) : int.MaxValue)
                                  .ThenBy(i => i.SortOrder).ToList())
            item.SortOrder = order++;
    }

    public static int NextSortOrder<T>(this IEnumerable<T> items) where T : ISortable =>
        items.Select(i => i.SortOrder).DefaultIfEmpty(0).Max() + 1;
}
