using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Computers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AdObjectGuid = table.Column<Guid>(type: "uuid", nullable: false),
                    Hostname = table.Column<string>(type: "text", nullable: false),
                    Fqdn = table.Column<string>(type: "text", nullable: true),
                    Domain = table.Column<string>(type: "text", nullable: true),
                    Manufacturer = table.Column<string>(type: "text", nullable: true),
                    Model = table.Column<string>(type: "text", nullable: true),
                    SerialNumber = table.Column<string>(type: "text", nullable: true),
                    HardwareUuid = table.Column<Guid>(type: "uuid", nullable: true),
                    SystemType = table.Column<string>(type: "text", nullable: true),
                    ChassisTypes = table.Column<int[]>(type: "integer[]", nullable: true),
                    CurrentUser = table.Column<string>(type: "text", nullable: true),
                    CurrentUserObservedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FirstDiscoveredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastDiscoveredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastScanAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastSuccessfulScanAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastScanStatus = table.Column<int>(type: "integer", nullable: true),
                    DirectoryStatus = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Computers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InventorySettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    SearchBaseDn = table.Column<string>(type: "text", nullable: true),
                    ScheduleEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    ScheduleDay = table.Column<int>(type: "integer", nullable: false),
                    ScheduleTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    TimeZone = table.Column<string>(type: "text", nullable: false),
                    MaxConcurrency = table.Column<int>(type: "integer", nullable: false),
                    ConnectionTimeout = table.Column<int>(type: "integer", nullable: false),
                    QueryTimeout = table.Column<int>(type: "integer", nullable: false),
                    ComputerTimeout = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventorySettings", x => x.Id);
                    table.CheckConstraint("CK_InventorySettings_MaxConcurrency", "\"MaxConcurrency\" > 0");
                    table.CheckConstraint("CK_InventorySettings_ScheduleDay", "\"ScheduleDay\" BETWEEN 0 AND 6");
                    table.CheckConstraint("CK_InventorySettings_Singleton", "\"Id\" = 1");
                    table.CheckConstraint("CK_InventorySettings_Timeouts", "\"ConnectionTimeout\" > 0\r\nAND \"QueryTimeout\" > 0\r\nAND \"ComputerTimeout\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "ScanRuns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TriggerType = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RequestedBy = table.Column<string>(type: "text", nullable: true),
                    Scope = table.Column<string>(type: "jsonb", nullable: false),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScanRuns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BiosInfo",
                columns: table => new
                {
                    ComputerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Manufacturer = table.Column<string>(type: "text", nullable: true),
                    SmbiosBiosVersion = table.Column<string>(type: "text", nullable: true),
                    ReleaseDate = table.Column<DateOnly>(type: "date", nullable: true),
                    SerialNumber = table.Column<string>(type: "text", nullable: true),
                    SmbiosMajorVersion = table.Column<int>(type: "integer", nullable: true),
                    SmbiosMinorVersion = table.Column<int>(type: "integer", nullable: true),
                    FirmwareType = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BiosInfo", x => x.ComputerId);
                    table.ForeignKey(
                        name: "FK_BiosInfo_Computers_ComputerId",
                        column: x => x.ComputerId,
                        principalTable: "Computers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ComputerDirectoryInfo",
                columns: table => new
                {
                    ComputerId = table.Column<Guid>(type: "uuid", nullable: false),
                    DistinguishedName = table.Column<string>(type: "text", nullable: false),
                    SamAccountName = table.Column<string>(type: "text", nullable: true),
                    Description = table.Column<string>(type: "text", nullable: true),
                    UserAccountControl = table.Column<int>(type: "integer", nullable: true),
                    OperatingSystem = table.Column<string>(type: "text", nullable: true),
                    OperatingSystemVersion = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastLogonTimestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComputerDirectoryInfo", x => x.ComputerId);
                    table.ForeignKey(
                        name: "FK_ComputerDirectoryInfo_Computers_ComputerId",
                        column: x => x.ComputerId,
                        principalTable: "Computers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstalledApplications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ComputerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComponentKey = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Version = table.Column<string>(type: "text", nullable: true),
                    Publisher = table.Column<string>(type: "text", nullable: true),
                    InstallDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EstimatedSizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    InstallLocation = table.Column<string>(type: "text", nullable: true),
                    InstallScope = table.Column<string>(type: "text", nullable: false),
                    Source = table.Column<string>(type: "text", nullable: false),
                    UserSid = table.Column<string>(type: "text", nullable: true),
                    IsSystemComponent = table.Column<bool>(type: "boolean", nullable: true),
                    ReleaseType = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstalledApplications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstalledApplications_Computers_ComputerId",
                        column: x => x.ComputerId,
                        principalTable: "Computers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LogicalDisks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ComputerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComponentKey = table.Column<string>(type: "text", nullable: false),
                    DeviceId = table.Column<string>(type: "text", nullable: true),
                    VolumeName = table.Column<string>(type: "text", nullable: true),
                    VolumeSerialNumber = table.Column<string>(type: "text", nullable: true),
                    FileSystem = table.Column<string>(type: "text", nullable: true),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    FreeSpaceBytes = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LogicalDisks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LogicalDisks_Computers_ComputerId",
                        column: x => x.ComputerId,
                        principalTable: "Computers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MemoryModules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ComputerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComponentKey = table.Column<string>(type: "text", nullable: false),
                    Manufacturer = table.Column<string>(type: "text", nullable: true),
                    PartNumber = table.Column<string>(type: "text", nullable: true),
                    SerialNumber = table.Column<string>(type: "text", nullable: true),
                    CapacityBytes = table.Column<long>(type: "bigint", nullable: true),
                    Speed = table.Column<int>(type: "integer", nullable: true),
                    ConfiguredSpeed = table.Column<int>(type: "integer", nullable: true),
                    MemoryType = table.Column<int>(type: "integer", nullable: true),
                    FormFactor = table.Column<int>(type: "integer", nullable: true),
                    DeviceLocator = table.Column<string>(type: "text", nullable: true),
                    BankLabel = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemoryModules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MemoryModules_Computers_ComputerId",
                        column: x => x.ComputerId,
                        principalTable: "Computers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Monitors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ComputerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComponentKey = table.Column<string>(type: "text", nullable: false),
                    Manufacturer = table.Column<string>(type: "text", nullable: true),
                    FriendlyName = table.Column<string>(type: "text", nullable: true),
                    ProductCode = table.Column<string>(type: "text", nullable: true),
                    SerialNumber = table.Column<string>(type: "text", nullable: true),
                    YearOfManufacture = table.Column<int>(type: "integer", nullable: true),
                    WeekOfManufacture = table.Column<int>(type: "integer", nullable: true),
                    InstanceName = table.Column<string>(type: "text", nullable: true),
                    Active = table.Column<bool>(type: "boolean", nullable: true),
                    Width = table.Column<int>(type: "integer", nullable: true),
                    Height = table.Column<int>(type: "integer", nullable: true),
                    ConnectionType = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Monitors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Monitors_Computers_ComputerId",
                        column: x => x.ComputerId,
                        principalTable: "Computers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Motherboards",
                columns: table => new
                {
                    ComputerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Manufacturer = table.Column<string>(type: "text", nullable: true),
                    Product = table.Column<string>(type: "text", nullable: true),
                    SerialNumber = table.Column<string>(type: "text", nullable: true),
                    Version = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Motherboards", x => x.ComputerId);
                    table.ForeignKey(
                        name: "FK_Motherboards_Computers_ComputerId",
                        column: x => x.ComputerId,
                        principalTable: "Computers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NetworkAdapters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ComputerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComponentKey = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: true),
                    Manufacturer = table.Column<string>(type: "text", nullable: true),
                    PnpDeviceId = table.Column<string>(type: "text", nullable: true),
                    Guid = table.Column<Guid>(type: "uuid", nullable: true),
                    MacAddress = table.Column<string>(type: "text", nullable: true),
                    AdapterType = table.Column<int>(type: "integer", nullable: true),
                    PhysicalAdapter = table.Column<bool>(type: "boolean", nullable: true),
                    Speed = table.Column<long>(type: "bigint", nullable: true),
                    ConnectionStatus = table.Column<int>(type: "integer", nullable: true),
                    Addresses = table.Column<string>(type: "jsonb", nullable: true),
                    Gateways = table.Column<string[]>(type: "text[]", nullable: true),
                    DnsServers = table.Column<string[]>(type: "text[]", nullable: true),
                    DhcpEnabled = table.Column<bool>(type: "boolean", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NetworkAdapters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NetworkAdapters_Computers_ComputerId",
                        column: x => x.ComputerId,
                        principalTable: "Computers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OperatingSystems",
                columns: table => new
                {
                    ComputerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Caption = table.Column<string>(type: "text", nullable: true),
                    Version = table.Column<string>(type: "text", nullable: true),
                    BuildNumber = table.Column<string>(type: "text", nullable: true),
                    OperatingSystemSku = table.Column<int>(type: "integer", nullable: true),
                    Architecture = table.Column<string>(type: "text", nullable: true),
                    InstallDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastBootUpTime = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Language = table.Column<int>(type: "integer", nullable: true),
                    ProductType = table.Column<int>(type: "integer", nullable: true),
                    DisplayVersion = table.Column<string>(type: "text", nullable: true),
                    EditionId = table.Column<string>(type: "text", nullable: true),
                    Ubr = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperatingSystems", x => x.ComputerId);
                    table.ForeignKey(
                        name: "FK_OperatingSystems_Computers_ComputerId",
                        column: x => x.ComputerId,
                        principalTable: "Computers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PhysicalDisks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ComputerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComponentKey = table.Column<string>(type: "text", nullable: false),
                    FriendlyName = table.Column<string>(type: "text", nullable: true),
                    Manufacturer = table.Column<string>(type: "text", nullable: true),
                    Model = table.Column<string>(type: "text", nullable: true),
                    SerialNumber = table.Column<string>(type: "text", nullable: true),
                    UniqueId = table.Column<string>(type: "text", nullable: true),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    MediaType = table.Column<int>(type: "integer", nullable: true),
                    BusType = table.Column<int>(type: "integer", nullable: true),
                    FirmwareVersion = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhysicalDisks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhysicalDisks_Computers_ComputerId",
                        column: x => x.ComputerId,
                        principalTable: "Computers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Processors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ComputerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComponentKey = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: true),
                    Manufacturer = table.Column<string>(type: "text", nullable: true),
                    DeviceId = table.Column<string>(type: "text", nullable: true),
                    ProcessorId = table.Column<string>(type: "text", nullable: true),
                    SocketDesignation = table.Column<string>(type: "text", nullable: true),
                    NumberOfCores = table.Column<int>(type: "integer", nullable: true),
                    NumberOfLogicalProcessors = table.Column<int>(type: "integer", nullable: true),
                    MaxClockSpeed = table.Column<int>(type: "integer", nullable: true),
                    DataWidth = table.Column<int>(type: "integer", nullable: true),
                    Architecture = table.Column<int>(type: "integer", nullable: true),
                    L2CacheSize = table.Column<long>(type: "bigint", nullable: true),
                    L3CacheSize = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Processors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Processors_Computers_ComputerId",
                        column: x => x.ComputerId,
                        principalTable: "Computers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VideoAdapters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ComputerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComponentKey = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: true),
                    AdapterCompatibility = table.Column<string>(type: "text", nullable: true),
                    VideoProcessor = table.Column<string>(type: "text", nullable: true),
                    PnpDeviceId = table.Column<string>(type: "text", nullable: true),
                    DriverVersion = table.Column<string>(type: "text", nullable: true),
                    DriverDate = table.Column<DateOnly>(type: "date", nullable: true),
                    AdapterRamBytes = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoAdapters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VideoAdapters_Computers_ComputerId",
                        column: x => x.ComputerId,
                        principalTable: "Computers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ScanResults",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ScanRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComputerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true),
                    CategoryResults = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScanResults", x => x.Id);
                    table.UniqueConstraint("AK_ScanResults_Id_ComputerId", x => new { x.Id, x.ComputerId });
                    table.ForeignKey(
                        name: "FK_ScanResults_Computers_ComputerId",
                        column: x => x.ComputerId,
                        principalTable: "Computers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ScanResults_ScanRuns_ScanRunId",
                        column: x => x.ScanRunId,
                        principalTable: "ScanRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InventoryChanges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ComputerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScanResultId = table.Column<Guid>(type: "uuid", nullable: false),
                    DetectedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    ComponentKey = table.Column<string>(type: "text", nullable: true),
                    ComponentName = table.Column<string>(type: "text", nullable: true),
                    ChangeType = table.Column<int>(type: "integer", nullable: false),
                    OldValues = table.Column<JsonElement>(type: "jsonb", nullable: true),
                    NewValues = table.Column<JsonElement>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InventoryChanges_Computers_ComputerId",
                        column: x => x.ComputerId,
                        principalTable: "Computers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryChanges_ScanResults_ScanResultId_ComputerId",
                        columns: x => new { x.ScanResultId, x.ComputerId },
                        principalTable: "ScanResults",
                        principalColumns: new[] { "Id", "ComputerId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "InventorySettings",
                columns: new[] { "Id", "ComputerTimeout", "ConnectionTimeout", "MaxConcurrency", "QueryTimeout", "ScheduleDay", "ScheduleEnabled", "ScheduleTime", "SearchBaseDn", "TimeZone" },
                values: new object[] { 1, 180, 15, 6, 30, 1, false, new TimeOnly(10, 0, 0), null, "UTC" });

            migrationBuilder.CreateIndex(
                name: "IX_Computers_AdObjectGuid",
                table: "Computers",
                column: "AdObjectGuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Computers_DirectoryStatus",
                table: "Computers",
                column: "DirectoryStatus");

            migrationBuilder.CreateIndex(
                name: "IX_Computers_Hostname",
                table: "Computers",
                column: "Hostname");

            migrationBuilder.CreateIndex(
                name: "IX_Computers_LastScanStatus",
                table: "Computers",
                column: "LastScanStatus");

            migrationBuilder.CreateIndex(
                name: "IX_InstalledApplications_ComputerId_ComponentKey",
                table: "InstalledApplications",
                columns: new[] { "ComputerId", "ComponentKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InstalledApplications_Name",
                table: "InstalledApplications",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryChanges_ComputerId_DetectedAt",
                table: "InventoryChanges",
                columns: new[] { "ComputerId", "DetectedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryChanges_DetectedAt",
                table: "InventoryChanges",
                column: "DetectedAt");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryChanges_ScanResultId_Category_ComponentKey",
                table: "InventoryChanges",
                columns: new[] { "ScanResultId", "Category", "ComponentKey" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryChanges_ScanResultId_ComputerId",
                table: "InventoryChanges",
                columns: new[] { "ScanResultId", "ComputerId" });

            migrationBuilder.CreateIndex(
                name: "IX_LogicalDisks_ComputerId_ComponentKey",
                table: "LogicalDisks",
                columns: new[] { "ComputerId", "ComponentKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MemoryModules_ComputerId_ComponentKey",
                table: "MemoryModules",
                columns: new[] { "ComputerId", "ComponentKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Monitors_ComputerId_ComponentKey",
                table: "Monitors",
                columns: new[] { "ComputerId", "ComponentKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NetworkAdapters_ComputerId_ComponentKey",
                table: "NetworkAdapters",
                columns: new[] { "ComputerId", "ComponentKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhysicalDisks_ComputerId_ComponentKey",
                table: "PhysicalDisks",
                columns: new[] { "ComputerId", "ComponentKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Processors_ComputerId_ComponentKey",
                table: "Processors",
                columns: new[] { "ComputerId", "ComponentKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScanResults_ComputerId_CompletedAt",
                table: "ScanResults",
                columns: new[] { "ComputerId", "CompletedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ScanResults_ScanRunId_ComputerId",
                table: "ScanResults",
                columns: new[] { "ScanRunId", "ComputerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScanRuns_CreatedAt",
                table: "ScanRuns",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ScanRuns_Status_CreatedAt",
                table: "ScanRuns",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_ScanRuns_SingleRunning",
                table: "ScanRuns",
                column: "Status",
                unique: true,
                filter: "\"Status\" = 1");

            migrationBuilder.CreateIndex(
                name: "IX_VideoAdapters_ComputerId_ComponentKey",
                table: "VideoAdapters",
                columns: new[] { "ComputerId", "ComponentKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BiosInfo");

            migrationBuilder.DropTable(
                name: "ComputerDirectoryInfo");

            migrationBuilder.DropTable(
                name: "InstalledApplications");

            migrationBuilder.DropTable(
                name: "InventoryChanges");

            migrationBuilder.DropTable(
                name: "InventorySettings");

            migrationBuilder.DropTable(
                name: "LogicalDisks");

            migrationBuilder.DropTable(
                name: "MemoryModules");

            migrationBuilder.DropTable(
                name: "Monitors");

            migrationBuilder.DropTable(
                name: "Motherboards");

            migrationBuilder.DropTable(
                name: "NetworkAdapters");

            migrationBuilder.DropTable(
                name: "OperatingSystems");

            migrationBuilder.DropTable(
                name: "PhysicalDisks");

            migrationBuilder.DropTable(
                name: "Processors");

            migrationBuilder.DropTable(
                name: "VideoAdapters");

            migrationBuilder.DropTable(
                name: "ScanResults");

            migrationBuilder.DropTable(
                name: "Computers");

            migrationBuilder.DropTable(
                name: "ScanRuns");
        }
    }
}
