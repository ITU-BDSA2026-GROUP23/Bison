using System.Diagnostics;
using Deque.AxeCore.Playwright;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using Models;

namespace Bison.Razor.E2ETests;

[TestFixture]
public class EndToEndTests : PageTest
{
    private const string BaseUrl = BisonServer.BaseUrl;
    private static readonly string DatabasePath = Path.Combine(Path.GetTempPath(), $"bison_e2e_{Guid.NewGuid()}.db");
    private Process server = null!;

    private async Task UploadPicture()
    {
        await Page.GetByLabel("Picture").SetInputFilesAsync(
            new FilePayload
            {
                Name = "bird.png",
                MimeType = "image/png",
                Buffer = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZkAAAAASUVORK5CYII=")
            });
    }

    [OneTimeSetUp]
    public async Task StartBison()
    {
        server = await BisonServer.StartServer(DatabasePath);
    }

    [OneTimeTearDown]
    public void StopBison()
    {
        BisonServer.StopServer(server);
    }

    private async Task<string> RegisterNewUser()
    {
        var username = $"user_{Guid.NewGuid():N}"[..20];

        await Page.GotoAsync($"{BaseUrl}/Identity/Account/Register");
        await Page.GetByLabel("Username").FillAsync(username);
        await Page.GetByLabel("Email").FillAsync($"{username}@itu.dk");
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync("password123");
        await Page.GetByLabel("Confirm password").FillAsync("password123");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Register" }).ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{BaseUrl}/");

        return username;
    }

    private async Task ShareObservation(string text)
    {
        await Page.GetByLabel("Description").FillAsync(text);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Share" }).ClickAsync();
    }

    [Test]
    public async Task PublicPage_LoggedOut_HasNoBox()
    {
        // Act
        await Page.GotoAsync(BaseUrl);

        // Assert
        await Expect(Page.Locator(".observationbox")).ToHaveCountAsync(0);
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Login" })).ToBeVisibleAsync();
    }

    [Test]
    public async Task Register_NewUser_SeesBox()
    {
        // Act
        var username = await RegisterNewUser();

        // Assert
        await Expect(Page.GetByText($"What did you see, {username}?")).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = $"Logout [{username}]" })).ToBeVisibleAsync();
    }

    [Test]
    public async Task Login_ValidUser_IsLoggedIn()
    {
        // Arrange
        var username = await RegisterNewUser();
        await Context.ClearCookiesAsync();

        // Act
        await Page.GotoAsync($"{BaseUrl}/Identity/Account/Login");
        await Page.GetByLabel("Email").FillAsync($"{username}@itu.dk");
        await Page.GetByLabel("Password").FillAsync("password123");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Log in" }).ClickAsync();

        // Assert
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = $"Logout [{username}]" })).ToBeVisibleAsync();
    }

    [Test]
    public async Task Share_LoggedIn_SavesRightAuthor()
    {
        // Arrange
        var username = await RegisterNewUser();
        var text = $"Three herons by the lake {Guid.NewGuid()}";

        // Act
        await ShareObservation(text);
        await Expect(Page.GetByText(text)).ToBeVisibleAsync();

        // Assert
        var options = new DbContextOptionsBuilder<BisonDBContext>().UseSqlite($"Data Source={DatabasePath}").Options;
        using var database = new BisonDBContext(options);
        var saved = database.Posts.OfType<Observation>().Include(o => o.Author).Single(o => o.Text == text);
        Assert.That(saved.Author.Name, Is.EqualTo(username));
        Assert.That(saved.Author.Email, Is.EqualTo($"{username}@itu.dk"));
    }

    [Test]
    public async Task Share_OnOwnPage_IsShown()
    {
        // Arrange
        var username = await RegisterNewUser();
        var text = $"A cormorant on my own page {Guid.NewGuid()}";
        await Page.GetByRole(AriaRole.Link, new() { Name = "My Observations" }).ClickAsync();

        // Act
        await ShareObservation(text);

        // Assert
        await Expect(Page).ToHaveURLAsync($"{BaseUrl}/{username}");
        await Expect(Page.GetByText(text)).ToBeVisibleAsync();
    }

    [Test]
    public async Task Comment_Valid_IsShown()
    {
        // Arrange
        await RegisterNewUser();
        var comment = $"Great find! {Guid.NewGuid()}";
        await Page.GotoAsync($"{BaseUrl}/ob/1");

        // Act
        await Page.GetByLabel("Comment").FillAsync(comment);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Add Comment" }).ClickAsync();

        // Assert
        await Expect(Page.GetByText(comment)).ToBeVisibleAsync();
    }

    [Test]
    public async Task Proposal_Valid_IsShown()
    {
        // Arrange
        await RegisterNewUser();
        var proposal = $"I think it is a grey heron {Guid.NewGuid()}";
        await Page.GotoAsync($"{BaseUrl}/ob/1");

        // Act
        await Page.GetByLabel("Proposal").FillAsync(proposal);
        await Page.GetByLabel("Proposed taxon").SelectOptionAsync("26");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Add Proposal" }).ClickAsync();

        // Assert
        var item = Page.Locator("li li", new() { HasText = proposal });
        await Expect(item).ToBeVisibleAsync();
        await Expect(item.GetByText("Fiskehejre")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Script_in_description_is_shown_not_run()
    {
        // Arrange
        await RegisterNewUser();
        var payload = $"A Grey Heron {Guid.NewGuid()} <script>alert('XSS')</script>";
        var popup = false;
        Page.Dialog += async (_, dialog) => { popup = true; await dialog.DismissAsync(); };

        // Act
        await ShareObservation(payload);

        // Assert
        await Expect(Page.GetByText(payload)).ToBeVisibleAsync();
        Assert.That(popup, Is.False);
    }

    [Test]
    public async Task AboutMe_LoggedIn_ShowsMyPost()
    {
        // Arrange
        var username = await RegisterNewUser();
        var text = $"A heron for my profile {Guid.NewGuid()}";
        await ShareObservation(text);

        // Act
        await Page.GetByRole(AriaRole.Link, new() { Name = "About Me" }).ClickAsync();

        // Assert
        await Expect(Page.GetByText($"{username}@itu.dk")).ToBeVisibleAsync();
        await Expect(Page.GetByText(text)).ToBeVisibleAsync();
    }

    [Test]
    public async Task ForgetMe_DeleteAll_RemovesPost()
    {
        // Arrange
        await RegisterNewUser();
        var text = $"A heron that will be forgotten {Guid.NewGuid()}";
        await ShareObservation(text);
        await Page.GotoAsync($"{BaseUrl}/AboutMe");

        // Act
        await Page.GetByRole(AriaRole.Button, new() { Name = "Forget me!" }).ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "No, delete my observations" }).ClickAsync();
        await Page.GotoAsync(BaseUrl);

        // Assert
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Login" })).ToBeVisibleAsync();
        await Expect(Page.GetByText(text)).ToHaveCountAsync(0);
    }

    [Test]
    public async Task ForgetMe_KeepPosts_ShowsDeletedUser()
    {
        // Arrange
        await RegisterNewUser();
        var text = $"A heron that stays {Guid.NewGuid()}";
        await ShareObservation(text);
        await Page.GotoAsync($"{BaseUrl}/AboutMe");

        // Act
        await Page.GetByRole(AriaRole.Button, new() { Name = "Forget me!" }).ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Yes, keep my observations" }).ClickAsync();
        await Page.GotoAsync(BaseUrl);

        // Assert
        var observation = Page.Locator("li", new() { HasText = text });
        await Expect(observation).ToBeVisibleAsync();
        await Expect(observation.GetByText("deleted user")).ToBeVisibleAsync();
    }

    [Test]
    public async Task PublicPage_LoggedOut_PassesAxe()
    {
        // Arrange
        await Page.GotoAsync(BaseUrl);

        // Act
        var results = await Page.RunAxe();

        // Assert
        Assert.That(results.Violations.Select(v => v.Id), Is.Empty);
    }

    [Test]
    public async Task PublicPage_LoggedIn_PassesAxe()
    {
        // Arrange
        await RegisterNewUser();

        // Act
        var results = await Page.RunAxe();

        // Assert
        Assert.That(results.Violations.Select(v => v.Id), Is.Empty);
    }

    [Test]
    public async Task Post_AfterLogin_IsOnBothTimelines()
    {
        // Arrange
        await Page.GotoAsync(BaseUrl);
        await Expect(Page.Locator(".observationbox")).ToHaveCountAsync(0);
        var username = await RegisterNewUser();
        var text = $"A unique little grebe {Guid.NewGuid()}";

        // Act
        await ShareObservation(text);
        await Page.ReloadAsync();

        // Assert
        await Expect(Page.GetByText(text)).ToBeVisibleAsync();
        await Page.GotoAsync($"{BaseUrl}/{username}");
        await Expect(Page.GetByText(text)).ToBeVisibleAsync();
    }

    [Test]
    public async Task Share_ImageWithoutLicenseAcceptance_IsRejected()
    {
        // Arrange
        await RegisterNewUser();
        await UploadPicture();
        await Page.GetByLabel("Choose a license:").SelectOptionAsync("by_license.txt");

        await Page.Locator(".observationbox form").EvaluateAsync("form => { form.noValidate = true; }");

        // Act
        await ShareObservation("A heron without license acceptance");

        // Assert
        await Expect(Page.GetByText("You must accept the license when uploading an image.")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Share_ImageWithoutSelectedLicense_IsRejected()
    {
        // Arrange
        await RegisterNewUser();
        await UploadPicture();
        await Page.GetByLabel("I agree to add the selected license").CheckAsync();

        await Page.Locator(".observationbox form").EvaluateAsync("form => { form.noValidate = true; }");

        // Act
        await ShareObservation("A heron without a selected license");

        // Assert
        await Expect(Page.GetByText("You must select a valid license when uploading an image.")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Share_ImageWithInvalidLicense_IsRejected()
    {
        // Arrange
        await RegisterNewUser();
        await UploadPicture();

        await Page.Locator("#selectedLicense").EvaluateAsync("select => select.add(new Option('Invalid license', 'invalid_license.txt'))");

        await Page.GetByLabel("Choose a license:").SelectOptionAsync("invalid_license.txt");
        await Page.GetByLabel("I agree to add the selected license").CheckAsync();

        // Act
        await ShareObservation("A heron with an invalid license");

        // Assert
        await Expect(Page.GetByText("You must select a valid license when uploading an image.")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Share_LicensedPicture_IsShownOnAllPages()
    {
        // Arrange
        var username = await RegisterNewUser();
        var text = $"A licensed heron {Guid.NewGuid()}";

        await UploadPicture();
        await Page.GetByLabel("Choose a license:").SelectOptionAsync("by-nc_license.txt");
        await Page.GetByLabel("I agree to add the selected license").CheckAsync();

        // Act
        await ShareObservation(text);

        // Assert - public timeline
        var observation = Page.Locator("li", new() { HasText = text });
        await Expect(observation).ToBeVisibleAsync();
        await Expect(observation.Locator("img")).ToBeVisibleAsync();
        await Expect(observation.GetByRole(AriaRole.Link, new() { Name = "View license" })).ToHaveAttributeAsync("href", "/images/by-nc_license.txt");

        // Assert - personal timeline
        await Page.GotoAsync($"{BaseUrl}/{username}");
        await Expect(observation.GetByRole(AriaRole.Link, new() { Name = "View license" })).ToHaveAttributeAsync("href", "/images/by-nc_license.txt");

        // Assert - observation details
        await Page.GetByRole(AriaRole.Link, new() { Name = text }).ClickAsync();
        await Expect(observation.GetByRole(AriaRole.Link, new() { Name = "View license" })).ToHaveAttributeAsync("href", "/images/by-nc_license.txt");

        // Assert - search results
        await Page.GotoAsync($"{BaseUrl}/search?q={Uri.EscapeDataString(text)}");
        await Expect(observation.GetByRole(AriaRole.Link, new() { Name = "View license" })).ToHaveAttributeAsync("href", "/images/by-nc_license.txt");
    }
    [Test]
    public async Task AboutMe_CommentsAndProposals_LinkToObservation()
    {
        // Arrange
        await RegisterNewUser();
        var comment = $"My comment {Guid.NewGuid()}";
        var proposal = $"My proposal {Guid.NewGuid()}";

        await Page.GotoAsync($"{BaseUrl}/ob/1");

        await Page.GetByLabel("Comment").FillAsync(comment);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Add Comment" }).ClickAsync();

        await Page.GetByLabel("Proposal").FillAsync(proposal);
        await Page.GetByLabel("Proposed taxon").SelectOptionAsync("26");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Add Proposal" }).ClickAsync();

        // Act
        await Page.GotoAsync($"{BaseUrl}/AboutMe");

        // Assert
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = comment })).ToHaveAttributeAsync("href", "/ob/1");
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = proposal })).ToHaveAttributeAsync("href", "/ob/1");
    }

    [Test]
    public async Task Search_ObservationResult_OpensObservationDetails()
    {
        // Arrange
        await RegisterNewUser();
        var text = $"A searchable heron {Guid.NewGuid()}";
        await ShareObservation(text);

        // Act
        await Page.GetByLabel("Search").FillAsync(text);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Search" }).ClickAsync();
        await Page.GetByRole(AriaRole.Link, new() { Name = text }).ClickAsync();

        // Assert
        await Expect(Page.GetByText(text)).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Comments", Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Proposals", Exact = true })).ToBeVisibleAsync();
    }
}
