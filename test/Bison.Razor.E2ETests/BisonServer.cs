using System.Diagnostics;

namespace Bison.Razor.E2ETests;

public static class BisonServer
{
    public const string BaseUrl = "http://localhost:5299";

    public static async Task<Process> StartServer(string databasePath)
    {
        var startInfo = new ProcessStartInfo("dotnet",
            $"run --project \"{FindRazorProject()}\" --no-launch-profile --urls {BaseUrl}")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        startInfo.Environment["BISONDBPATH"] = databasePath;
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        startInfo.Environment["Authentication__GitHub__ClientId"] = "test-client-id";
        startInfo.Environment["Authentication__GitHub__ClientSecret"] = "test-client-secret";

        var serverProcess = Process.Start(startInfo)!;
        serverProcess.BeginOutputReadLine();
        serverProcess.BeginErrorReadLine();

        await WaitUntilServerAnswers();
        return serverProcess;
    }

    public static void StopServer(Process serverProcess)
    {
        if (!serverProcess.HasExited)
        {
            serverProcess.Kill(entireProcessTree: true);
            serverProcess.WaitForExit();
        }
        serverProcess.Dispose();
    }

    private static async Task WaitUntilServerAnswers()
    {
        using var http = new HttpClient();
        var deadline = DateTime.Now.AddMinutes(3);

        while (DateTime.Now < deadline)
        {
            try
            {
                var response = await http.GetAsync(BaseUrl);
                if (response.IsSuccessStatusCode)
                    return;
            }
            catch (HttpRequestException)
            {
            }
            await Task.Delay(500);
        }
        throw new TimeoutException("Bison did not start within 3 minutes.");
    }

    private static string FindRazorProject()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "Bison.sln")))
            folder = folder.Parent;

        if (folder == null)
            throw new DirectoryNotFoundException("Could not find Bison.sln");

        return Path.Combine(folder.FullName, "Bison.Razor", "Bison.Razor.csproj");
    }
}
