using SimpleDB;

public class ObservationService
{
    private readonly CSVDatabase<ObserveCheep> dbObserve;
    // Gets the observation database from outside, so the tests can give it a test CSV file.
    public ObservationService(CSVDatabase<ObserveCheep> dbObserve)
    {
        this.dbObserve = dbObserve;
    }
    // Returns the observations made at the given location (the location feature).
    // Only the tests use this. Program.cs does the same filtering itself on the data from the web service.
    public IEnumerable<ObserveCheep> GetByLocation(string location) =>
        dbObserve.Read().Where(o => o.Location == location);
}
    