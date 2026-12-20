using CommandLine;

public static class CommandOptions
{
    public static ParserResult<object> Parse(string[] args)
    {
        return Parser.Default.ParseArguments(
            args,
            typeof(ReadCommand),
            typeof(ObserveCommand),
            typeof(CommentCommand),
            typeof(DiscussionCommand),
            typeof(ProposalCommand),
            typeof(ProposalsCommand),
            typeof(LocationCommand));
    }
}

[Verb("read")]
public class ReadCommand
{
}

[Verb("observe")]
public class ObserveCommand
{
    [Value(0, Required = true)]
    public string Observation { get; set; } = "";

    [Value(1, Required = true)]
    public string Location { get; set; } = "";
}

[Verb("comment")]
public class CommentCommand
{
    [Value(0, Required = true)]
    public string Comment { get; set; } = "";

    [Value(1, Required = true)]
    public int ObservationId { get; set; }
}

[Verb("discussion")]
public class DiscussionCommand
{
    [Value(0, Required = true)]
    public int ObservationId { get; set; }
}

[Verb("proposal")]
public class ProposalCommand
{
    [Value(0, Required = true)]
    public string TaxonId { get; set; } = "";

    [Value(1, Required = true)]
    public int ObservationId { get; set; }
}

[Verb("proposals")]
public class ProposalsCommand
{
}

[Verb("location")]
public class LocationCommand
{
    [Value(0, Required = true)]
    public string Location { get; set; } = "";
}