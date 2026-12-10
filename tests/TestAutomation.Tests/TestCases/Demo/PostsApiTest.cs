using System.Text.Json.Nodes;
using NUnit.Framework;
using RestSharp;
using TestAutomation.Core.Helpers;
using TestAutomation.Core.Testing;
using TestAutomation.Tests.Services;

namespace TestAutomation.Tests.TestCases.Demo;

/// <summary>Demo API tests against https://jsonplaceholder.typicode.com</summary>
[Category("DemoApi")]
public sealed class PostsApiTest : BaseTest
{
    protected override bool IsApiTest => true;

    [Test(Description = "GET /posts/{id} returns the requested post"), RetryFailed]
    public void GetPostById()
    {
        using PostsApiServices posts = CreateService();
        RestResponse response = posts.GetPost(1);

        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        JsonNode post = response.Json();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(post["id"]!.GetValue<int>(), Is.EqualTo(1));
            Assert.That(post["userId"]!.GetValue<int>(), Is.EqualTo(1));
            Assert.That(post["title"]!.GetValue<string>(), Is.Not.Empty);
        }
    }

    [Test(Description = "GET /posts/{id} for an unknown id returns 404"), RetryFailed]
    public void GetUnknownPostReturns404()
    {
        using PostsApiServices posts = CreateService();
        Assert.That((int)posts.GetPost(99999).StatusCode, Is.EqualTo(404));
    }

    [Test(Description = "GET /posts?userId= filters by user"), RetryFailed]
    public void FilterPostsByUser()
    {
        using PostsApiServices posts = CreateService();
        RestResponse response = posts.GetPostsByUser(1);

        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        int[] userIds = [.. response.Json().AsArray().Select(post => post!["userId"]!.GetValue<int>())];
        Assert.That(userIds, Is.Not.Empty.And.All.EqualTo(1));
    }

    [Test(Description = "POST /posts echoes the created post with a new id"), RetryFailed]
    public void CreatePost()
    {
        using PostsApiServices posts = CreateService();
        RestResponse response = posts.CreatePost(
            new { title = "Automation demo", body = "Created by PostsApiTest", userId = 7 });

        Assert.That((int)response.StatusCode, Is.EqualTo(201));
        JsonNode post = response.Json();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(post["title"]!.GetValue<string>(), Is.EqualTo("Automation demo"));
            Assert.That(post["userId"]!.GetValue<int>(), Is.EqualTo(7));
            Assert.That(post["id"]!.GetValue<int>(), Is.Positive);
        }
    }

    private static PostsApiServices CreateService() => new(Profile(Constants.ApiBaseUrl));
}
