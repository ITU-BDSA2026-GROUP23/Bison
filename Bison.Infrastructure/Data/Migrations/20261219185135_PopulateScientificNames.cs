using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bison.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PopulateScientificNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.Sql("""
        UPDATE Taxons
        SET ScientificName = CASE TaxonId
            WHEN 1 THEN 'Pelecaniformes'
            WHEN 2 THEN 'Ardeidae'
            WHEN 3 THEN 'Fregatidae'
            WHEN 4 THEN 'Pelecanidae'
            WHEN 5 THEN 'Phalacrocoracidae'
            WHEN 6 THEN 'Sulidae'
            WHEN 7 THEN 'Threskiornithidae'
            WHEN 8 THEN 'Ardea'
            WHEN 9 THEN 'Ardeola'
            WHEN 10 THEN 'Botaurus'
            WHEN 11 THEN 'Bubulcus'
            WHEN 12 THEN 'Egretta'
            WHEN 13 THEN 'Ixobrychus'
            WHEN 14 THEN 'Nycticorax'
            WHEN 15 THEN 'Fregata'
            WHEN 16 THEN 'Pelecanus'
            WHEN 17 THEN 'Gulosus'
            WHEN 18 THEN 'Microcarbo'
            WHEN 19 THEN 'Phalacrocorax'
            WHEN 20 THEN 'Morus'
            WHEN 21 THEN 'Sula'
            WHEN 22 THEN 'Geronticus'
            WHEN 23 THEN 'Platalea'
            WHEN 24 THEN 'Plegadis'
            WHEN 25 THEN 'Ardea alba'
            WHEN 26 THEN 'Ardea cinerea'
            WHEN 27 THEN 'Ardea ibis'
            WHEN 28 THEN 'Ardea purpurea'
            WHEN 29 THEN 'Ardeola ralloides'
            WHEN 30 THEN 'Botaurus lentiginosus'
            WHEN 31 THEN 'Botaurus minutus'
            WHEN 32 THEN 'Botaurus stellaris'
            WHEN 33 THEN 'Egretta garzetta'
            WHEN 34 THEN 'Nycticorax nycticorax'
            WHEN 35 THEN 'Fregata magnificens'
            WHEN 36 THEN 'Pelecanus crispus'
            WHEN 37 THEN 'Gulosus aristotelis'
            WHEN 38 THEN 'Microcarbo pygmaeus'
            WHEN 39 THEN 'Phalacrocorax carbo'
            WHEN 40 THEN 'Morus bassanus'
            WHEN 41 THEN 'Sula leucogaster'
            WHEN 42 THEN 'Geronticus eremita'
            WHEN 43 THEN 'Platalea leucorodia'
            WHEN 44 THEN 'Plegadis falcinellus'
            WHEN 45 THEN 'Phalacrocorax carbo carbo'
            WHEN 46 THEN 'Phalacrocorax carbo sinensis'
        END
        WHERE TaxonId BETWEEN 1 AND 46
          AND ScientificName IS NULL;
        """);
}

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
