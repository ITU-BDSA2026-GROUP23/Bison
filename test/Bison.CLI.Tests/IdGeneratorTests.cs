namespace Bison.CLI.Tests;

public class IdGeneratorTests
{
    [Fact]
    public void NextObserveId_WhenFileDoesNotExist_ReturnsOne()
    {
        // Arrange
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv");

        // Act
        int id = IdGenerator.NextObserveId(path);

        // Assert
        Assert.Equal(1, id);
    }
}