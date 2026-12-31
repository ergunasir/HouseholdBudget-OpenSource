using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using HouseholdBudget;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace HouseholdBudget.Tests;

public sealed class LocalizationResourceTests
{
    [Fact]
    public void EnglishAndTurkishResourcesHaveMatchingKeysAndPlaceholders()
    {
        var english = ReadResource("SharedResource.resx");
        var turkish = ReadResource("SharedResource.tr.resx");

        Assert.Equal(english.Keys.Order(), turkish.Keys.Order());
        foreach (var key in english.Keys)
        {
            Assert.Equal(GetPlaceholders(english[key]), GetPlaceholders(turkish[key]));
        }
    }

    [Fact]
    public void LocalizerResolvesEnglishAndTurkishResourceSets()
    {
        var factory = new ResourceManagerStringLocalizerFactory(
            Options.Create(new LocalizationOptions()),
            NullLoggerFactory.Instance);
        var localizer = factory.Create(typeof(SharedResource));
        var previousCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            Assert.Equal("Household Budget", localizer["AppName"].Value);
            Assert.Equal("This field is required.", SharedResource.RequiredField);
            Assert.Equal("Enter an amount greater than zero.", SharedResource.AmountError);

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("tr");
            Assert.Equal("Hane Bütçesi", localizer["AppName"].Value);
            Assert.Equal("Bu alan zorunludur.", SharedResource.RequiredField);
            Assert.Equal("Sıfırdan büyük bir tutar girin.", SharedResource.AmountError);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Fact]
    public void EveryRazorLocalizerReferenceHasAnEnglishAndTurkishValue()
    {
        var english = ReadResource("SharedResource.resx");
        var turkish = ReadResource("SharedResource.tr.resx");
        var componentsDirectory = Path.Combine(AppContext.BaseDirectory, "Components");
        var keys = Directory.EnumerateFiles(componentsDirectory, "*.razor", SearchOption.AllDirectories)
            .SelectMany(file => Regex.Matches(File.ReadAllText(file), "Localizer\\[([^\\]]+)\\]")
                .SelectMany(expression => Regex.Matches(expression.Groups[1].Value, "\"([^\"]+)\"")
                    .Select(match => match.Groups[1].Value)))
            .Distinct();

        foreach (var key in keys)
        {
            Assert.Contains(key, english.Keys);
            Assert.Contains(key, turkish.Keys);
        }
    }

    private static Dictionary<string, string> ReadResource(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Resources", fileName);
        return XDocument.Load(path).Root!.Elements("data").ToDictionary(
            element => element.Attribute("name")!.Value,
            element => element.Element("value")!.Value,
            StringComparer.Ordinal);
    }

    private static string[] GetPlaceholders(string value) =>
        Regex.Matches(value, @"\{(\d+)(?:[,}:])")
            .Select(match => match.Groups[1].Value)
            .Order(StringComparer.Ordinal)
            .ToArray();
}
