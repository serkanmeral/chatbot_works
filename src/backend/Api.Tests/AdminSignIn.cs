using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;

namespace CarbonIT.Helpdesk.Api.Tests;

internal static class AdminSignIn
{
    public const string Password = "test-admin-password";

    public static void Configure(IWebHostBuilder builder)
    {
        builder.UseSetting("ADMIN_PASSWORD", Password);
    }

    public static async Task EnterAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/admin/session", new { password = Password });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
    }
}
