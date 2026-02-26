using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QLNSCoKhi.Data.Migrations
{
    public partial class AddDepartmentCodeSafe : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1) Add column nullable trước để không phá dữ liệu cũ
            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Departments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            // 2) Fill Code cho các record cũ: PB001, PB002,...
            migrationBuilder.Sql(@"
                ;WITH cte AS (
                    SELECT Id,
                           'PB' + RIGHT('000' + CAST(ROW_NUMBER() OVER (ORDER BY Id) AS VARCHAR(10)), 3) AS NewCode
                    FROM dbo.Departments
                )
                UPDATE d
                SET d.Code = c.NewCode
                FROM dbo.Departments d
                INNER JOIN cte c ON d.Id = c.Id
                WHERE d.Code IS NULL OR LTRIM(RTRIM(d.Code)) = '';
            ");

            // 3) Alter column NOT NULL
            migrationBuilder.AlterColumn<string>(
                name: "Code",
                table: "Departments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            // 4) Create unique index
            migrationBuilder.CreateIndex(
                name: "IX_Departments_Code",
                table: "Departments",
                column: "Code",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Departments_Code",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Departments");
        }
    }
}