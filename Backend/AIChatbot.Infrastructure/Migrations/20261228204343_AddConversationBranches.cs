using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AIChatbot.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddConversationBranches : Migration
    {
        /// <inheritdoc />

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Create branch table first.
            migrationBuilder.CreateTable(
                name: "ConversationBranches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConversationId = table.Column<int>(type: "int", nullable: false),
                    ParentBranchId = table.Column<int>(type: "int", nullable: true),
                    ForkedFromMessageId = table.Column<int>(type: "int", nullable: true),
                    Label = table.Column<string>(
                        type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(
                        type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConversationBranches", x => x.Id);

                    table.ForeignKey(
                        name: "FK_ConversationBranches_Conversations_ConversationId",
                        column: x => x.ConversationId,
                        principalTable: "Conversations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Add nullable columns first.
            migrationBuilder.AddColumn<int>(
                name: "ActiveBranchId",
                table: "Conversations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "Messages",
                type: "int",
                nullable: true);

            // Create an Original branch for every existing conversation.
            migrationBuilder.Sql(@"
        INSERT INTO ConversationBranches
            (ConversationId, ParentBranchId, ForkedFromMessageId, Label, CreatedAt)
        SELECT Id, NULL, NULL, 'Original', SYSUTCDATETIME()
        FROM Conversations;

        UPDATE m
        SET m.BranchId = b.Id
        FROM Messages m
        INNER JOIN ConversationBranches b
            ON b.ConversationId = m.ConversationId;

        UPDATE c
        SET c.ActiveBranchId = b.Id
        FROM Conversations c
        INNER JOIN ConversationBranches b
            ON b.ConversationId = c.Id;
    ");

            // Make BranchId mandatory after backfilling existing records.
            migrationBuilder.AlterColumn<int>(
                name: "BranchId",
                table: "Messages",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // Create indexes.
            migrationBuilder.CreateIndex(
                name: "IX_Messages_BranchId",
                table: "Messages",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ConversationId_BranchId_CreatedAt",
                table: "Messages",
                columns: new[] { "ConversationId", "BranchId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ConversationBranches_ConversationId_Id",
                table: "ConversationBranches",
                columns: new[] { "ConversationId", "Id" });

            // Add foreign key.
            migrationBuilder.AddForeignKey(
                name: "FK_Messages_ConversationBranches_BranchId",
                table: "Messages",
                column: "BranchId",
                principalTable: "ConversationBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Remove the old index after preserving its replacement indexes.
            //migrationBuilder.DropIndex(
            //    name: "IX_Messages_ConversationId",
            //    table: "Messages");
        }


        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_ConversationBranches_BranchId",
                table: "Messages");

            migrationBuilder.DropTable(
                name: "ConversationBranches");

            migrationBuilder.DropIndex(
                name: "IX_Messages_BranchId",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "IX_Messages_ConversationId_BranchId_CreatedAt",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ActiveBranchId",
                table: "Conversations");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ConversationId",
                table: "Messages",
                column: "ConversationId");
        }
    }
}
