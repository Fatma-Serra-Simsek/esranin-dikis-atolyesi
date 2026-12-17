using System.Globalization;

namespace EsraAtolye.Application.Catalog;

/// <summary>Ürün bedenlerini standart harf (XS..XXL), sayısal (36..46) ve diğer sırasıyla sıralar.</summary>
public static class ProductVariantOrdering
{
    private static readonly Dictionary<string, int> StandardSizeOrder = new(StringComparer.OrdinalIgnoreCase)
    {
        ["XS"] = 0,
        ["S"] = 1,
        ["M"] = 2,
        ["L"] = 3,
        ["XL"] = 4,
        ["XXL"] = 5
    };

    public static List<ProductVariantDto> Sort(IEnumerable<ProductVariantDto> variants)
    {
        var list = variants.ToList();
        list.Sort(static (left, right) =>
        {
            var leftKey = GetSizeSortKey(left.Size);
            var rightKey = GetSizeSortKey(right.Size);

            var groupCompare = leftKey.Group.CompareTo(rightKey.Group);
            if (groupCompare != 0)
            {
                return groupCompare;
            }

            var orderCompare = leftKey.Order.CompareTo(rightKey.Order);
            if (orderCompare != 0)
            {
                return orderCompare;
            }

            return StringComparer.OrdinalIgnoreCase.Compare(left.Size, right.Size);
        });

        return list;
    }

    private static (int Group, int Order) GetSizeSortKey(string size)
    {
        if (StandardSizeOrder.TryGetValue(size, out var standardIndex))
        {
            return (0, standardIndex);
        }

        if (int.TryParse(size, NumberStyles.None, CultureInfo.InvariantCulture, out var numericSize))
        {
            return (1, numericSize);
        }

        return (2, 0);
    }
}
