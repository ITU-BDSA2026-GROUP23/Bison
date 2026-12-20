using CsvHelper;
using System.Globalization;

namespace SimpleDB;

public sealed class CSVDatabase<T> : IDatabaseRepository<T>
{
    private readonly string CSVPath;
    private static CSVDatabase<T> instance;
    // Private, so the only way to get a database is through GetInstance.
    private CSVDatabase(string CSVPath)
    {
        this.CSVPath = CSVPath;
    }

    // Returns the one database object for this record type, and creates it the first time.
    // This makes sure there is only one object writing to each CSV file. The path is only used on the first call.
    public static CSVDatabase<T> GetInstance(string CSVPath)
    {
        if (instance == null)
        {
            instance = new CSVDatabase<T>(CSVPath);
        }
        return instance;
    }
    // Reads all records from the CSV file with CsvHelper, or an empty list if the file does not exist yet.
    // The limit parameter comes from the IDatabaseRepository interface but is not used here.
    public IEnumerable<T> Read(int? limit = null)
    {
        if (!File.Exists(CSVPath))
        {
            Console.WriteLine("CSV file not found.");
            return Enumerable.Empty<T>();
        }
        using (var reader = new StreamReader(CSVPath))
        using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
        {
            var records = csv.GetRecords<T>().ToList();
            return records;
        }
    }
    // Adds one record to the end of the CSV file. If the file is new, the header line is written first,
    // so CsvHelper can read the columns back later.
    public void Store(T record)
    {
        bool fileExists = File.Exists(CSVPath);

        using (var writer = new StreamWriter(CSVPath, append: true))
        using (var csv = new CsvWriter(writer, CultureInfo.InvariantCulture)){
            if (!fileExists)
            {
                csv.WriteHeader<T>();
                csv.NextRecord();
            }
            csv.WriteRecord(record);
            csv.NextRecord();
        }

    Console.WriteLine("Input saved.");
    }
    
    // Returns the records whose "id" property matches the given id, used to find all comments on one observation.
    // It reads the property by name (reflection), because T is generic and the class does not know it has an id.
    public IEnumerable<T> discussion(int id)
    {
        if (!File.Exists(CSVPath))
        {
            Console.WriteLine("CSV file not found.");
            return Enumerable.Empty<T>();
        }
        using (var reader = new StreamReader(CSVPath))
        using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
        {
            var records = csv.GetRecords<T>().ToList();
            records = records.Where(r => (int)r.GetType().GetProperty("id").GetValue(r) == id).ToList();
            return records;
        }
    }
}
