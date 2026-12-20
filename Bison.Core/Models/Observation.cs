namespace Models;
public class Observation : Post
{
    public Taxon? Taxon { get; set; }
    public List<Comment> Comments { get; set; } = new();
    public List<Proposal> Proposals { get; set; } = new();
    public byte[]? ImageData { get; set; }
    public string? ImageContentType { get; set; }
    public string? License { get; set; }
    
    // Returns the taxon of this observation. It exists because the verified Dafny filter calls it ({:extern}),
    // and the Dafny code only knows the methods declared in Filter.dfy. Observations without a taxon are removed before the filter runs.
    public Taxon getTaxon()
    {
        return Taxon;
    }
}