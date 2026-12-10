using NUnit.Framework;
using TestAutomation.Core.Testing;
using TestAutomation.Tests.PageObjects.Demo;

namespace TestAutomation.Tests.TestCases.Demo;

/// <summary>Demo UI tests against https://the-internet.herokuapp.com/login</summary>
[Category("DemoWeb")]
public sealed class LoginTest : WebBaseTest
{
    private readonly LoginPage _loginPage = new();

    [Test(Description = "A valid user can log in and log out"), RetryFailed]
    public void ValidUserCanLogInAndOut()
    {
        NavigateToUrl(Profile(BaseUrl) + "/login");

        _loginPage.LoginAs(Profile("DEMO_USERNAME"), Profile("DEMO_PASSWORD"));
        Assert.That(_loginPage.GetFlashMessage(), Does.StartWith("You logged into a secure area!"));
        Assert.That(_loginPage.IsLogoutButtonDisplayed(), Is.True, "Logout button is not displayed");

        _loginPage.Logout();
        Assert.That(_loginPage.GetFlashMessage(), Does.StartWith("You logged out of the secure area!"));
    }

    [RetryFailed]
    [TestCase("wronguser", "SuperSecretPassword!", "Your username is invalid!")]
    [TestCase("tomsmith", "wrong-password", "Your password is invalid!")]
    [TestCase("", "", "Your username is invalid!")]
    public void InvalidCredentialsShowError(string username, string password, string expectedError)
    {
        NavigateToUrl(Profile(BaseUrl) + "/login");
        _loginPage.LoginAs(username, password);
        Assert.That(_loginPage.GetFlashMessage(), Is.EqualTo(expectedError));
    }
}
