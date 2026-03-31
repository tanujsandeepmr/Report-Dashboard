using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReportsApp.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NCLReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FIR_REG_NUM = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FIR_REG_DT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DISTRICT_CD = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PS_CD = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OFFICE_TYPE_CD = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OFFENCE_DETAILS = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FIR_COUNT = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NCLReports", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NCLReports");
        }
    }
}
