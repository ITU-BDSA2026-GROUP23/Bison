public static class IdGenerator
{
// Returns the id for the next observation: 1 if the CSV file does not exist yet, otherwise the number of lines.
// The line count works because the first line is the header, so a file with 3 observations has 4 lines and the next id is 4.
public static int NextObserveId(string path)
    {
        if (!File.Exists(path))
        {
            return 1;
        }
        return File.ReadAllLines(path).Length;
    }
}