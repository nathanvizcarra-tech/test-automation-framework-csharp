using RestSharp;

namespace TestAutomation.Tests.Services;

/// <summary>The <c>/posts</c> resource of https://jsonplaceholder.typicode.com</summary>
public sealed class PostsApiServices(string baseUrl) : ApiServices(baseUrl)
{
    public RestResponse GetPost(int id) => SendGet($"posts/{id}");

    public RestResponse GetPostsByUser(int userId) =>
        SendGet("posts", new Dictionary<string, string> { ["userId"] = userId.ToString() });

    public RestResponse CreatePost(object post) => SendPost("posts", post);
}
