namespace Bison.Core.DTOs;

public record ObservationDTO(
    string Author,
    string Text,
    string Timestamp,
    byte[]? ImageData,
    string? ImageContentType,
    int PostId,
    string? License = null,
    int? TaxonId = null,
    string? TaxonName = null
);

public record CommentDTO(
    string Author,
    string Text,
    string Timestamp,
    int? ObservationId = null
);

public record ProposalDTO(
    string Author,
    string Text,
    string Timestamp,
    string TaxonName,
    int? TaxonId = null,
    int? ObservationId = null
);

public record TaxonDTO(
    string TaxonID,
    string? DanishVernacularName,
    int Id,
    string? ScientificName
)
{
    public string DisplayName => DanishVernacularName ?? ScientificName ?? $"Taxon #{Id}";
}

public record AuthorDTO(
    string Name,
    string Email
);

public record UserPostsDTO(
    AuthorDTO? Author,
    List<ObservationDTO> Observations,
    List<CommentDTO> Comments,
    List<ProposalDTO> Proposals
);