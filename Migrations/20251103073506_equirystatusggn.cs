using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace projectNew.Migrations
{
    /// <inheritdoc />
    public partial class equirystatusggn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Enquiries_Lawyers_LawyerId",
                table: "Enquiries");

            migrationBuilder.DropForeignKey(
                name: "FK_Enquiries_Lawyers_LawyerId1",
                table: "Enquiries");

            migrationBuilder.DropForeignKey(
                name: "FK_Enquiries_Users_ClientId",
                table: "Enquiries");

            migrationBuilder.DropIndex(
                name: "IX_Enquiries_ClientId",
                table: "Enquiries");

            migrationBuilder.DropIndex(
                name: "IX_Enquiries_LawyerId1",
                table: "Enquiries");

            migrationBuilder.DropColumn(
                name: "LawyerId1",
                table: "Enquiries");

            migrationBuilder.AddForeignKey(
                name: "FK_Enquiries_Lawyers_LawyerId",
                table: "Enquiries",
                column: "LawyerId",
                principalTable: "Lawyers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Enquiries_Lawyers_LawyerId",
                table: "Enquiries");

            migrationBuilder.AddColumn<int>(
                name: "LawyerId1",
                table: "Enquiries",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Enquiries_ClientId",
                table: "Enquiries",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_Enquiries_LawyerId1",
                table: "Enquiries",
                column: "LawyerId1");

            migrationBuilder.AddForeignKey(
                name: "FK_Enquiries_Lawyers_LawyerId",
                table: "Enquiries",
                column: "LawyerId",
                principalTable: "Lawyers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Enquiries_Lawyers_LawyerId1",
                table: "Enquiries",
                column: "LawyerId1",
                principalTable: "Lawyers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Enquiries_Users_ClientId",
                table: "Enquiries",
                column: "ClientId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
