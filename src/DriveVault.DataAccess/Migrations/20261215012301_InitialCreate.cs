using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DriveVault.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GoogleSub = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    StorageProvider = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    KdfSalt = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    KdfIterations = table.Column<int>(type: "integer", nullable: false),
                    EncryptedVaultKey = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    VaultKeyNonce = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    RecoveryEncryptedVaultKey = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    RecoveryKeyNonce = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "connected_storages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProtectedRefreshToken = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    RootDriveFolderId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ConnectedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_connected_storages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_connected_storages_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "vault_folders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentFolderId = table.Column<Guid>(type: "uuid", nullable: true),
                    EncryptedName = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    NameNonce = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vault_folders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_vault_folders_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_vault_folders_vault_folders_ParentFolderId",
                        column: x => x.ParentFolderId,
                        principalTable: "vault_folders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "vault_files",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    FolderId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExternalStorageId = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    EncryptedName = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    NameNonce = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EncryptedMimeType = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    MimeNonce = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EncryptedFileKey = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    FileKeyNonce = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ContentNonce = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PlainSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    EncryptedSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vault_files", x => x.Id);
                    table.ForeignKey(
                        name: "FK_vault_files_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_vault_files_vault_folders_FolderId",
                        column: x => x.FolderId,
                        principalTable: "vault_folders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_connected_storages_UserId",
                table: "connected_storages",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_Email",
                table: "users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_GoogleSub",
                table: "users",
                column: "GoogleSub",
                unique: true,
                filter: "\"GoogleSub\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_vault_files_ExternalStorageId",
                table: "vault_files",
                column: "ExternalStorageId");

            migrationBuilder.CreateIndex(
                name: "IX_vault_files_FolderId",
                table: "vault_files",
                column: "FolderId");

            migrationBuilder.CreateIndex(
                name: "IX_vault_files_UserId_FolderId",
                table: "vault_files",
                columns: new[] { "UserId", "FolderId" });

            migrationBuilder.CreateIndex(
                name: "IX_vault_folders_ParentFolderId",
                table: "vault_folders",
                column: "ParentFolderId");

            migrationBuilder.CreateIndex(
                name: "IX_vault_folders_UserId_ParentFolderId",
                table: "vault_folders",
                columns: new[] { "UserId", "ParentFolderId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "connected_storages");

            migrationBuilder.DropTable(
                name: "vault_files");

            migrationBuilder.DropTable(
                name: "vault_folders");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
