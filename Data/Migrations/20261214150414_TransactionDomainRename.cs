using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseTrackerServerApp.Data.Migrations
{
    /// <inheritdoc />
    public partial class TransactionDomainRename : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Expenses_Categories_ExpenseCategoryId",
                table: "Expenses");

            migrationBuilder.DropForeignKey(
                name: "FK_Receipts_Expenses_ExpenseItemId",
                table: "Receipts");

            migrationBuilder.RenameTable(
                name: "Expenses",
                newName: "Transactions");

            migrationBuilder.RenameColumn(
                name: "ExpenseDate",
                table: "Transactions",
                newName: "Date");

            migrationBuilder.RenameColumn(
                name: "ExpenseCategoryId",
                table: "Transactions",
                newName: "CategoryId");

            migrationBuilder.RenameColumn(
                name: "ExpenseItemId",
                table: "Receipts",
                newName: "TransactionId");

            migrationBuilder.RenameIndex(
                name: "IX_Expenses_ExpenseCategoryId",
                table: "Transactions",
                newName: "IX_Transactions_CategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_Categories_CategoryId",
                table: "Transactions",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Receipts_Transactions_TransactionId",
                table: "Receipts",
                column: "TransactionId",
                principalTable: "Transactions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.Sql("UPDATE dbo.RoleClaims SET ClaimValue = N'Manage transactions' WHERE ClaimType = N'permission' AND ClaimValue = N'Manage expenses'; UPDATE dbo.RoleClaims SET ClaimValue = N'Review transactions' WHERE ClaimType = N'permission' AND ClaimValue = N'Review expenses'; UPDATE dbo.UserClaims SET ClaimValue = N'Manage transactions' WHERE ClaimType = N'permission' AND ClaimValue = N'Manage expenses'; UPDATE dbo.UserClaims SET ClaimValue = N'Review transactions' WHERE ClaimType = N'permission' AND ClaimValue = N'Review expenses';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE dbo.RoleClaims SET ClaimValue = N'Manage expenses' WHERE ClaimType = N'permission' AND ClaimValue = N'Manage transactions'; UPDATE dbo.RoleClaims SET ClaimValue = N'Review expenses' WHERE ClaimType = N'permission' AND ClaimValue = N'Review transactions'; UPDATE dbo.UserClaims SET ClaimValue = N'Manage expenses' WHERE ClaimType = N'permission' AND ClaimValue = N'Manage transactions'; UPDATE dbo.UserClaims SET ClaimValue = N'Review expenses' WHERE ClaimType = N'permission' AND ClaimValue = N'Review transactions';");

            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_Categories_CategoryId",
                table: "Transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_Receipts_Transactions_TransactionId",
                table: "Receipts");

            migrationBuilder.RenameIndex(
                name: "IX_Transactions_CategoryId",
                table: "Transactions",
                newName: "IX_Expenses_ExpenseCategoryId");

            migrationBuilder.RenameColumn(
                name: "Date",
                table: "Transactions",
                newName: "ExpenseDate");

            migrationBuilder.RenameColumn(
                name: "CategoryId",
                table: "Transactions",
                newName: "ExpenseCategoryId");

            migrationBuilder.RenameColumn(
                name: "TransactionId",
                table: "Receipts",
                newName: "ExpenseItemId");

            migrationBuilder.RenameTable(
                name: "Transactions",
                newName: "Expenses");

            migrationBuilder.AddForeignKey(
                name: "FK_Expenses_Categories_ExpenseCategoryId",
                table: "Expenses",
                column: "ExpenseCategoryId",
                principalTable: "Categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Receipts_Expenses_ExpenseItemId",
                table: "Receipts",
                column: "ExpenseItemId",
                principalTable: "Expenses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
