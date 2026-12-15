using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentAdvisorSystem.Migrations
{
    /// <inheritdoc />
    public partial class DomainModelCompletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_ProjectGroups_ProjectGroupID",
                table: "Appointments");

            migrationBuilder.DropForeignKey(
                name: "FK_Assignments_ProjectGroups_ProjectGroupID",
                table: "Assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_ProjectGroups_ProjectGroupID",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_ProjectGroupID",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Assignments_ProjectGroupID",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "ProjectGroupID",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ProjectGroupID",
                table: "Assignments");

            // The old shadow column ProjectGroupID is dropped and SlotID is added as a new
            // column (EF proposed a rename, which would turn old group ids into slot ids).
            migrationBuilder.DropIndex(
                name: "IX_Appointments_ProjectGroupID",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "ProjectGroupID",
                table: "Appointments");

            migrationBuilder.AddColumn<int>(
                name: "SlotID",
                table: "Appointments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_SlotID",
                table: "Appointments",
                column: "SlotID");

            migrationBuilder.AlterColumn<string>(
                name: "Role",
                table: "Users",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "FullName",
                table: "Users",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "Users",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                table: "Submissions",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "Feedback",
                table: "Submissions",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginalFileName",
                table: "Submissions",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewStatus",
                table: "Submissions",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedAt",
                table: "Submissions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "GroupName",
                table: "ProjectGroups",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<int>(
                name: "AdvisorID",
                table: "ProjectGroups",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                table: "Assignments",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Assignments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Assignments",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Appointments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "RequestedByID",
                table: "Appointments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Topic",
                table: "Appointments",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AvailabilitySlots",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AdvisorID = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsBooked = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AvailabilitySlots", x => x.ID);
                    table.ForeignKey(
                        name: "FK_AvailabilitySlots_Users_AdvisorID",
                        column: x => x.AdvisorID,
                        principalTable: "Users",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_GroupID",
                table: "Users",
                column: "GroupID");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_StudentID",
                table: "Submissions",
                column: "StudentID");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectGroups_AdvisorID",
                table: "ProjectGroups",
                column: "AdvisorID");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_GroupID",
                table: "Assignments",
                column: "GroupID");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_GroupID",
                table: "Appointments",
                column: "GroupID");

            migrationBuilder.CreateIndex(
                name: "IX_AvailabilitySlots_AdvisorID",
                table: "AvailabilitySlots",
                column: "AdvisorID");

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_AvailabilitySlots_SlotID",
                table: "Appointments",
                column: "SlotID",
                principalTable: "AvailabilitySlots",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_ProjectGroups_GroupID",
                table: "Appointments",
                column: "GroupID",
                principalTable: "ProjectGroups",
                principalColumn: "ID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Assignments_ProjectGroups_GroupID",
                table: "Assignments",
                column: "GroupID",
                principalTable: "ProjectGroups",
                principalColumn: "ID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectGroups_Users_AdvisorID",
                table: "ProjectGroups",
                column: "AdvisorID",
                principalTable: "Users",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Submissions_Users_StudentID",
                table: "Submissions",
                column: "StudentID",
                principalTable: "Users",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_ProjectGroups_GroupID",
                table: "Users",
                column: "GroupID",
                principalTable: "ProjectGroups",
                principalColumn: "ID",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_AvailabilitySlots_SlotID",
                table: "Appointments");

            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_ProjectGroups_GroupID",
                table: "Appointments");

            migrationBuilder.DropForeignKey(
                name: "FK_Assignments_ProjectGroups_GroupID",
                table: "Assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectGroups_Users_AdvisorID",
                table: "ProjectGroups");

            migrationBuilder.DropForeignKey(
                name: "FK_Submissions_Users_StudentID",
                table: "Submissions");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_ProjectGroups_GroupID",
                table: "Users");

            migrationBuilder.DropTable(
                name: "AvailabilitySlots");

            migrationBuilder.DropIndex(
                name: "IX_Users_Email",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_GroupID",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Submissions_StudentID",
                table: "Submissions");

            migrationBuilder.DropIndex(
                name: "IX_ProjectGroups_AdvisorID",
                table: "ProjectGroups");

            migrationBuilder.DropIndex(
                name: "IX_Assignments_GroupID",
                table: "Assignments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_GroupID",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "Feedback",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "OriginalFileName",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "ReviewStatus",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "RequestedByID",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "Topic",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_SlotID",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "SlotID",
                table: "Appointments");

            migrationBuilder.AddColumn<int>(
                name: "ProjectGroupID",
                table: "Appointments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_ProjectGroupID",
                table: "Appointments",
                column: "ProjectGroupID");

            migrationBuilder.AlterColumn<string>(
                name: "Role",
                table: "Users",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<string>(
                name: "FullName",
                table: "Users",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "Users",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.AddColumn<int>(
                name: "ProjectGroupID",
                table: "Users",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                table: "Submissions",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<string>(
                name: "GroupName",
                table: "ProjectGroups",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<int>(
                name: "AdvisorID",
                table: "ProjectGroups",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                table: "Assignments",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Assignments",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Assignments",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProjectGroupID",
                table: "Assignments",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Appointments",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.CreateIndex(
                name: "IX_Users_ProjectGroupID",
                table: "Users",
                column: "ProjectGroupID");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_ProjectGroupID",
                table: "Assignments",
                column: "ProjectGroupID");

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_ProjectGroups_ProjectGroupID",
                table: "Appointments",
                column: "ProjectGroupID",
                principalTable: "ProjectGroups",
                principalColumn: "ID");

            migrationBuilder.AddForeignKey(
                name: "FK_Assignments_ProjectGroups_ProjectGroupID",
                table: "Assignments",
                column: "ProjectGroupID",
                principalTable: "ProjectGroups",
                principalColumn: "ID");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_ProjectGroups_ProjectGroupID",
                table: "Users",
                column: "ProjectGroupID",
                principalTable: "ProjectGroups",
                principalColumn: "ID");
        }
    }
}
