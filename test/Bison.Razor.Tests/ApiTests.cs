using System.Net;
using System.Text.RegularExpressions;
using Bison.Core.Interfaces;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Bison.Razor.Tests;

public class ApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;
    private readonly WebApplicationFactory<Program> factory;

    public ApiTests(WebApplicationFactory<Program> factory)
    {
        // own db file so the tests dont touch the real one
        Environment.SetEnvironmentVariable("BISONDBPATH", Path.Combine(Path.GetTempPath(), $"bison_test_{Guid.NewGuid()}.db"));
        Environment.SetEnvironmentVariable("Authentication__GitHub__ClientId", "test-client-id");
        Environment.SetEnvironmentVariable("Authentication__GitHub__ClientSecret", "test-client-secret");
        this.factory = factory;
        client = factory.CreateClient();
    }

    private async Task<string> GetPage(string url)
    {
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    [Fact]
    public async Task FrontPage_ShowsNewestObservation()
    {
        // Act
        var content = await GetPage("/");

        // Assert
        Assert.Contains("Nathan Sirmon", content);
        Assert.Contains("About 30 spoonbills at the lagoon, seen through the scope.", content);
    }

    [Fact]
    public async Task ObsPage_ShowsNewestObservation()
    {
        // Act
        var content = await GetPage("/ob");

        // Assert
        Assert.Contains("Nathan Sirmon", content);
        Assert.Contains("About 30 spoonbills at the lagoon, seen through the scope.", content);
    }

    [Fact]
    public async Task UserPage_ShowsTheirOwnObservation()
    {
        // Act
        var content = await GetPage("/Roger%20Histand");

        // Assert
        Assert.Contains("Three little egrets resting near the salt marsh.", content);
    }

    [Fact]
    public async Task UserPage_HidesOtherUsersObservations()
    {
        // Act
        var content = await GetPage("/Roger%20Histand");

        // Assert
        Assert.DoesNotContain("About 30 spoonbills at the lagoon, seen through the scope.", content);
    }

    [Fact]
    public async Task ObsPage_WithPageOne_IsSameAsWithoutPage()
    {
        // Act
        var withPage = await GetPage("/ob?page=1");
        var withoutPage = await GetPage("/ob");

        // Assert
        Assert.Equal(withoutPage, withPage);
    }

    [Fact]
    public async Task UserPage_WithPageOne_IsSameAsWithoutPage()
    {
        // Act
        var withPage = await GetPage("/Roger%20Histand?page=1");
        var withoutPage = await GetPage("/Roger%20Histand");

        // Assert
        Assert.Equal(withoutPage, withPage);
    }

    private HttpClient NewClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private static async Task<string> GetToken(HttpClient httpClient)
    {
        var loginPage = await httpClient.GetStringAsync("/Identity/Account/Login");
        return Regex.Match(loginPage, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
    }

    [Fact]
    public async Task NavBar_LoggedOut_ShowsLogin()
    {
        // Act
        var content = await GetPage("/");

        // Assert
        Assert.Contains("Public Observations", content);
        Assert.Contains("/Identity/Account/Register", content);
        Assert.Contains("/Identity/Account/Login", content);
        Assert.DoesNotContain("Logout", content);
        Assert.DoesNotContain("About Me", content);
    }

    [Fact]
    public async Task AboutMe_LoggedOut_GoesToLogin()
    {
        // Arrange
        var newClient = NewClient();

        // Act
        var response = await newClient.GetAsync("/AboutMe");

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Identity/Account/Login", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task PostObservation_LoggedOut_IsRefused()
    {
        // Arrange
        var newClient = NewClient();
        var token = await GetToken(newClient);
        var text = $"Anonymous heron {Guid.NewGuid()}";
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["text"] = text,
            ["__RequestVerificationToken"] = token
        });

        // Act
        var response = await newClient.PostAsync("/", form);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Identity/Account/Login", response.Headers.Location!.ToString());
        Assert.DoesNotContain(text, await GetPage("/"));
    }

    [Fact]
    public async Task Observation_ScriptTag_IsNotRun()
    {
        // Arrange
        await GetPage("/");
        var userService = factory.Services.GetRequiredService<IUserService>();
        var repository = factory.Services.GetRequiredService<IPostRepository>();
        userService.SavePublicName("xss-user", "xss@itu.dk", "xss_tester");
        repository.AddObservation("A Grey Heron <script>alert('XSS')</script>", "xss-user", "xss@itu.dk", null, null, license: null);
        
        // Act
        var content = await GetPage("/");

        // Assert
        Assert.DoesNotContain("<script>alert('XSS')</script>", content);
        Assert.Contains("&lt;script&gt;", content);
    }

    [Fact]
    public async Task PublicAlias_ShowsNewestObservation()
    {
        // Act
        var content = await GetPage("/obs");

        // Assert
        Assert.Contains("Nathan Sirmon", content);
        Assert.Contains("About 30 spoonbills at the lagoon, seen through the scope.", content);
    }

    [Fact]
    public async Task UserAlias_ShowsOnlyTheirOwnObservations()
    {
        // Act
        var content = await GetPage("/obs/Roger%20Histand");

        // Assert
        Assert.Contains("Three little egrets resting near the salt marsh.", content);
        Assert.DoesNotContain("About 30 spoonbills at the lagoon, seen through the scope.", content);
    }

    [Fact]
    public async Task TimelineAliases_PaginationMatchesOriginalRoutes()
    {
        // Act
        var publicAlias = await GetPage("/obs?page=2");
        var publicOriginal = await GetPage("/?page=2");

        var userAlias = await GetPage("/obs/Roger%20Histand?page=2");
        var userOriginal = await GetPage("/Roger%20Histand?page=2");

        // Assert
        Assert.Equal(publicOriginal, publicAlias);
        Assert.Equal(userOriginal, userAlias);

        Assert.Contains("Page 2", publicAlias);
        Assert.Contains("Page 2", userAlias);
    }

    [Fact]
    public async Task ObsPage_MalformedId_ReturnsNotFound()
    {
        // Act
        var response = await client.GetAsync("/ob/abc");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ObsPage_UnknownId_ReturnsNotFound()
    {
        // Act
        var response = await client.GetAsync("/ob/2147483647");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SearchPage_TextMatch_ShowsObservationLink()
    {
        // Act
        var content = await GetPage("/search?q=spoonbills");

        // Assert
        Assert.Contains("About 30 spoonbills at the lagoon, seen through the scope.", content);
        Assert.Contains("href=\"/ob/426\"", content);
    }

    [Fact]
    public async Task SearchPage_UserMatch_ShowsTimelineLink()
    {
        // Act
        var content = await GetPage("/search?q=Roger%20Histand");

        // Assert
        Assert.Contains("Roger Histand", content);
        Assert.Contains("href=\"/Roger%20Histand\"", content);
    }

    [Fact]
    public async Task SearchPage_DanishTaxonName_ShowsMatchingObservations()
    {
        // Act
        var content = await GetPage("/search?q=Fiskehejre");

        // Assert
        Assert.Contains("Observations of Fiskehejre and its subtaxa", content);
        Assert.Contains("Three grey herons flying over the marsh.", content);
    }
    
    [Fact]
    public async Task SearchPage_ScientificTaxonName_ShowsMatchingObservations()
    {
        // Act
        var content = await GetPage("/search?q=Ardea%20cinerea");

        // Assert
        Assert.Contains("Observations of Fiskehejre and its subtaxa", content);
        Assert.Contains("Three grey herons flying over the marsh.", content);
    }

    [Fact]
    public async Task SearchPage_PartialTaxonName_ShowsMatchingTaxa()
    {
        // Act
        var content = await GetPage("/search?q=Phalacrocorax%20carb");

        // Assert
        Assert.Contains("Skarv", content);
        Assert.Contains("Storskarv", content);
        Assert.Contains("Mellemskarv", content);

        Assert.Contains("/search?taxonId=39", content);
        Assert.Contains("/search?taxonId=45", content);
        Assert.Contains("/search?taxonId=46", content);
    }

}
