using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Twin.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLoanScenarios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "loan_scenarios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Source = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    PrincipalTry = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Rate = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    RatePeriod = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    TermMonths = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Method = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    InterestKind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    StartDate = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_scenarios", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loan_scenarios_OwnerId_CreatedUtc",
                table: "loan_scenarios",
                columns: new[] { "OwnerId", "CreatedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_scenarios_OwnerId_Name",
                table: "loan_scenarios",
                columns: new[] { "OwnerId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "loan_scenarios");
        }
    }
}
