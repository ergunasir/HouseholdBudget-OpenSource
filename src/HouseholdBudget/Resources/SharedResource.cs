using System.Globalization;
using System.Resources;

namespace HouseholdBudget;

public sealed class SharedResource
{
    private static readonly ResourceManager Manager = new("HouseholdBudget.SharedResource", typeof(SharedResource).Assembly);

    public static string AmountError => GetString(nameof(AmountError));

    public static string CurrencyCodeError => GetString(nameof(CurrencyCodeError));

    public static string InstallmentCountError => GetString(nameof(InstallmentCountError));

    public static string RequiredField => GetString(nameof(RequiredField));

    private static string GetString(string name) =>
        Manager.GetString(name, CultureInfo.CurrentUICulture) ?? name;
}
