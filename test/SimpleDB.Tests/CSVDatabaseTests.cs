namespace SimpleDB.Tests;

public record TestCheep(string Author, string Text, long Timestamp, int id);
public class CSVDatabaseTests
{
    [Fact]
    public void StoredRecord_CanBeReadBack()
    {
        // Arrange
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv");
        var db = CSVDatabase<TestCheep>.GetInstance(path);
        var cheep = new TestCheep("emili", "test observation", 1000, 1);

        // Act
        db.Store(cheep);
        var result = db.Read();

        // Assert
        Assert.Contains(cheep, result);
    }

    [Fact]
    public void Discussion_ReturnsOnlyMatchingId()
    {
        // Arrange
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv");
        var db = CSVDatabase<TestCheep>.GetInstance(path);

        db.Store(new TestCheep("a", "first", 1000, 1));
        db.Store(new TestCheep("b", "second", 1001, 2));

        // Act
        var result = db.discussion(1);

        // Assert
        Assert.Single(result);
        Assert.Equal("first", result.First().Text);
    }
}