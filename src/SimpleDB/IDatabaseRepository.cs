namespace SimpleDB;

interface IDatabaseRepository<T>
{
    // Reads the stored records. limit can be used to read only some of them.
    public IEnumerable<T> Read(int? limit = null);
    // Saves one new record.
    public void Store(T record);
}