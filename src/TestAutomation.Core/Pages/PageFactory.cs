using System.Reflection;
using OpenQA.Selenium;

namespace TestAutomation.Core.Pages;

/// <summary>Fills the members of a page that carry a <see cref="FindByAttribute"/> with lazy elements.</summary>
public static class PageFactory
{
    private const BindingFlags DeclaredInstanceMembers =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    /// <param name="context">Where to look the elements up: a driver or a parent element.</param>
    /// <param name="page">Object whose own and inherited members are filled.</param>
    /// <param name="platform">Platform of the session, for locators that depend on it.</param>
    public static void InitElements(ISearchContext context, object page, string? platform = null)
    {
        for (Type? type = page.GetType(); type != null && type != typeof(object); type = type.BaseType)
        {
            foreach (FieldInfo field in type.GetFields(DeclaredInstanceMembers))
            {
                if (Create(field, field.FieldType, context, platform) is { } value)
                {
                    field.SetValue(page, value);
                }
            }
            foreach (PropertyInfo property in type.GetProperties(DeclaredInstanceMembers))
            {
                if (Create(property, property.PropertyType, context, platform) is { } value)
                {
                    if (!property.CanWrite)
                    {
                        throw new InvalidOperationException($"{Describe(property)} needs a setter");
                    }
                    property.SetValue(page, value);
                }
            }
        }
    }

    private static object? Create(MemberInfo member, Type memberType, ISearchContext context, string? platform)
    {
        FindByAttribute[] locators = [.. member.GetCustomAttributes<FindByAttribute>()];
        // A locator for this platform wins over one for every platform
        FindByAttribute? match =
            locators.FirstOrDefault(l => l.Platform != null && l.Platform.Equals(platform, StringComparison.OrdinalIgnoreCase))
            ?? locators.FirstOrDefault(l => l.Platform == null);
        if (match == null)
        {
            return null;
        }
        if (memberType == typeof(IWebElement))
        {
            return new LazyElement(context, match.ToBy());
        }
        return memberType == typeof(IReadOnlyList<IWebElement>)
            ? new LazyElementList(context, match.ToBy())
            : throw new InvalidOperationException(
                $"{Describe(member)} has [FindBy], so it must be an IWebElement or IReadOnlyList<IWebElement>");
    }

    private static string Describe(MemberInfo member) => $"{member.DeclaringType?.Name}.{member.Name}";
}
