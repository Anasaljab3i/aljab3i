using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpressBooks.Infrastructure.src.ExpressBooks.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DecimalPrecision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var decimalType = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.Sqlite" ? "REAL" : "decimal(18,4)";
            var decimalOldType = migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.Sqlite" ? "REAL" : "decimal(18,2)";

            migrationBuilder.AlterColumn<decimal>(
                name: "Rate",
                table: "TaxRates",
                type: decimalType,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: decimalOldType);

            migrationBuilder.AlterColumn<decimal>(
                name: "Debit",
                table: "JournalLines",
                type: decimalType,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: decimalOldType);

            migrationBuilder.AlterColumn<decimal>(
                name: "Credit",
                table: "JournalLines",
                type: decimalType,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: decimalOldType);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "Rate",
                table: "TaxRates",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)");

            migrationBuilder.AlterColumn<decimal>(
                name: "Debit",
                table: "JournalLines",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)");

            migrationBuilder.AlterColumn<decimal>(
                name: "Credit",
                table: "JournalLines",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)");
        }
    }
}
