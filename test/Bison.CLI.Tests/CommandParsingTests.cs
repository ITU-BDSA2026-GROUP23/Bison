using CommandLine;

namespace Bison.CLI.Tests;

public class CommandParsingTests
{
    [Fact]
    public void Observe_MissingLocation_IsRejected()
    {
        // Act
        var result = CommandOptions.Parse(new[] { "observe", "A grey heron" });

        // Assert
        Assert.IsType<NotParsed<object>>(result);
    }

    [Fact]
    public void Comment_InvalidObservationId_IsRejected()
    {
        // Act
        var result = CommandOptions.Parse(new[] { "comment", "Nice observation", "abc" });

        // Assert
        Assert.IsType<NotParsed<object>>(result);
    }
}