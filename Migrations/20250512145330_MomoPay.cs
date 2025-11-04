using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace K21CNT2_NguyenHaiDang_2110900067_DATN.Migrations
{
    /// <inheritdoc />
    public partial class MomoPay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MomoPays",
                columns: table => new
                {
                    MomoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    AmountMomo = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TransferContent = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MomoPays", x => x.MomoId);
                    table.ForeignKey(
                        name: "FK_MomoPays_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MomoPays_UserId",
                table: "MomoPays",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MomoPays");
        }
    }
}
