using OpenQA.Selenium;
using OpenQA.Selenium.Appium;

namespace TestAutomation.Core.Pages;

/// <summary>
/// Locator of a page element. Set exactly one locator, e.g. <c>[FindBy(Css = "#start button")]</c>, on a field or
/// property of type <see cref="IWebElement"/> or <see cref="IReadOnlyList{T}"/> of it. Apps that differ between
/// platforms repeat the attribute with another <see cref="Platform"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = true)]
public sealed class FindByAttribute : Attribute
{
    public string? Id { get; init; }
    public string? Name { get; init; }
    public string? ClassName { get; init; }
    public string? Css { get; init; }
    public string? XPath { get; init; }
    public string? LinkText { get; init; }
    public string? PartialLinkText { get; init; }
    public string? TagName { get; init; }

    /// <summary>Native apps: resource id (Android) or name (iOS).</summary>
    public string? MobileId { get; init; }

    /// <summary>Native apps: content description (Android) or accessibility identifier (iOS).</summary>
    public string? AccessibilityId { get; init; }
    public string? AndroidUiAutomator { get; init; }
    public string? IosPredicate { get; init; }
    public string? IosClassChain { get; init; }

    /// <summary><c>Android</c> or <c>iOS</c>; empty for every platform.</summary>
    public string? Platform { get; init; }

    public By ToBy()
    {
        (string? Value, Func<string, By> Create)[] locators =
        [
            (Id, By.Id), (Name, By.Name), (ClassName, By.ClassName), (Css, By.CssSelector), (XPath, By.XPath),
            (LinkText, By.LinkText), (PartialLinkText, By.PartialLinkText), (TagName, By.TagName),
            (MobileId, MobileBy.Id), (AccessibilityId, MobileBy.AccessibilityId),
            (AndroidUiAutomator, MobileBy.AndroidUIAutomator), (IosPredicate, MobileBy.IosNSPredicate),
            (IosClassChain, MobileBy.IosClassChain),
        ];
        (string? Value, Func<string, By> Create)[] set = [.. locators.Where(locator => locator.Value != null)];
        return set.Length == 1
            ? set[0].Create(set[0].Value!)
            : throw new InvalidOperationException($"[FindBy] needs exactly one locator but has {set.Length}");
    }
}
