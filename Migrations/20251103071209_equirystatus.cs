using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace projectNew.Migrations
{
    /// <inheritdoc />
    public partial class equirystatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Enquiries_Lawyers_LawyerId",
                table: "Enquiries");

            migrationBuilder.DropForeignKey(
                name: "FK_Enquiries_Users_UserId",
                table: "Enquiries");

            migrationBuilder.DropColumn(
                name: "AcceptedAt",
                table: "Enquiries");

            migrationBuilder.DropColumn(
                name: "CaseDescription",
                table: "Enquiries");

            migrationBuilder.RenameColumn(
                name: "Status",
                table: "Enquiries",
                newName: "EnquiryStatus");

            migrationBuilder.AlterColumn<int>(
                name: "UserId",
                table: "Enquiries",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "ClientId",
                table: "Enquiries",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "LawyerId1",
                table: "Enquiries",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Message",
                table: "Enquiries",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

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

            migrationBuilder.AddForeignKey(
                name: "FK_Enquiries_Users_UserId",
                table: "Enquiries",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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

            migrationBuilder.DropForeignKey(
                name: "FK_Enquiries_Users_UserId",
                table: "Enquiries");

            migrationBuilder.DropIndex(
                name: "IX_Enquiries_ClientId",
                table: "Enquiries");

            migrationBuilder.DropIndex(
                name: "IX_Enquiries_LawyerId1",
                table: "Enquiries");

            migrationBuilder.DropColumn(
                name: "ClientId",
                table: "Enquiries");

            migrationBuilder.DropColumn(
                name: "LawyerId1",
                table: "Enquiries");

            migrationBuilder.DropColumn(
                name: "Message",
                table: "Enquiries");

            migrationBuilder.RenameColumn(
                name: "EnquiryStatus",
                table: "Enquiries",
                newName: "Status");

            migrationBuilder.AlterColumn<int>(
                name: "UserId",
                table: "Enquiries",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AcceptedAt",
                table: "Enquiries",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CaseDescription",
                table: "Enquiries",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddForeignKey(
                name: "FK_Enquiries_Lawyers_LawyerId",
                table: "Enquiries",
                column: "LawyerId",
                principalTable: "Lawyers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Enquiries_Users_UserId",
                table: "Enquiries",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
