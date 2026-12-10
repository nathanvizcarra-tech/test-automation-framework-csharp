using OpenQA.Selenium;
using TestAutomation.Core.Pages;

namespace TestAutomation.Tests.PageObjects.Demo;

/// <summary>Login form at https://the-internet.herokuapp.com/login</summary>
public sealed class LoginPage : BasePage
{
    [FindBy(Id = "username")]
    private IWebElement TxtUsername { get; set; } = null!;

    [FindBy(Id = "password")]
    private IWebElement TxtPassword { get; set; } = null!;

    [FindBy(Css = "button[type='submit']")]
    private IWebElement BtnLogin { get; set; } = null!;

    [FindBy(Id = "flash")]
    private IWebElement LblFlash { get; set; } = null!;

    [FindBy(Css = "a[href='/logout']")]
    private IWebElement BtnLogout { get; set; } = null!;

    public LoginPage LoginAs(string username, string password)
    {
        SendKeys(TxtUsername, username);
        SendKeys(TxtPassword, password);
        ClickOnElement(BtnLogin);
        return this;
    }

    /// <summary>Text of the green or red banner shown after submitting the form, without the close "×".</summary>
    public string GetFlashMessage() => WaitForElementVisible(LblFlash).Text.Replace("×", "").Trim();

    public bool IsLogoutButtonDisplayed() => IsVisible(BtnLogout, MediumTimeout);

    public void Logout() => ClickOnElement(BtnLogout);
}
