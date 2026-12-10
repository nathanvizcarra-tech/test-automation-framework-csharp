using System.Collections;
using System.Collections.ObjectModel;
using System.Drawing;
using OpenQA.Selenium;

namespace TestAutomation.Core.Pages;

/// <summary>Looks its element up again on every use, so it may be declared before the element exists.</summary>
internal sealed class LazyElement(ISearchContext context, By locator) : IWebElement, IWrapsElement
{
    /// <summary>The driver's own element, for scripts and actions.</summary>
    public IWebElement WrappedElement
    {
        get
        {
            IWebElement element = Find();
            while (element is IWrapsElement wrapper)
            {
                element = wrapper.WrappedElement;
            }
            return element;
        }
    }

    public string TagName => Find().TagName;
    public string Text => Find().Text;
    public bool Enabled => Find().Enabled;
    public bool Selected => Find().Selected;
    public Point Location => Find().Location;
    public Size Size => Find().Size;
    public bool Displayed => Find().Displayed;

    public void Clear() => Find().Clear();
    public void SendKeys(string text) => Find().SendKeys(text);
    public void Submit() => Find().Submit();
    public void Click() => Find().Click();
    public string? GetAttribute(string attributeName) => Find().GetAttribute(attributeName);
    public string? GetDomAttribute(string attributeName) => Find().GetDomAttribute(attributeName);
    public string? GetDomProperty(string propertyName) => Find().GetDomProperty(propertyName);
    public string GetCssValue(string propertyName) => Find().GetCssValue(propertyName);
    public ISearchContext GetShadowRoot() => Find().GetShadowRoot();
    public IWebElement FindElement(By by) => Find().FindElement(by);
    public ReadOnlyCollection<IWebElement> FindElements(By by) => Find().FindElements(by);

    public override string ToString() => locator.ToString();

    private IWebElement Find() => context.FindElement(locator);
}

/// <summary>Looks its elements up again each time it is counted, indexed or enumerated.</summary>
internal sealed class LazyElementList(ISearchContext context, By locator) : IReadOnlyList<IWebElement>
{
    public int Count => Find().Count;

    public IWebElement this[int index] => Find()[index];

    public IEnumerator<IWebElement> GetEnumerator() => Find().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override string ToString() => locator.ToString();

    private ReadOnlyCollection<IWebElement> Find() => context.FindElements(locator);
}
