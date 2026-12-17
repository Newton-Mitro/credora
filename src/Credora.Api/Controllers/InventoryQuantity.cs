using System.Globalization;

namespace Credora.Api.Controllers;

internal static class InventoryQuantity
{
    public static bool TryParse(string? value, out decimal quantity)
    {
        quantity = 0m;
        return value is not null &&
               decimal.TryParse(
                   value,
                   NumberStyles.AllowDecimalPoint,
                   CultureInfo.InvariantCulture,
                   out quantity) &&
               quantity <= 99999999999999.9999m &&
               decimal.Round(quantity, 4) == quantity;
    }

    public static string Format(decimal quantity) =>
        quantity.ToString("0.####", CultureInfo.InvariantCulture);
}
