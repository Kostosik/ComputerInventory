BEGIN;

REVOKE CREATE ON SCHEMA public FROM PUBLIC;

GRANT USAGE ON SCHEMA public
TO inventory_web, inventory_collector;

GRANT SELECT ON TABLE
    public."Computers",
    public."ComputerDirectoryInfo",
    public."Processors",
    public."MemoryModules",
    public."Motherboards",
    public."PhysicalDisks",
    public."LogicalDisks",
    public."VideoAdapters",
    public."Monitors",
    public."BiosInfo",
    public."OperatingSystems",
    public."NetworkAdapters",
    public."InstalledApplications",
    public."InventoryChanges",
    public."ScanRuns",
    public."ScanResults",
    public."InventorySettings"
TO inventory_web, inventory_collector;

-- Web

GRANT INSERT ON TABLE public."ScanRuns"
TO inventory_web;

GRANT UPDATE ("CancellationRequestedAt")
ON TABLE public."ScanRuns"
TO inventory_web;

GRANT UPDATE ON TABLE public."InventorySettings"
TO inventory_web;

-- Collector

GRANT INSERT, UPDATE ON TABLE
    public."Computers",
    public."ScanRuns",
    public."ScanResults"
TO inventory_collector;

GRANT INSERT, UPDATE, DELETE ON TABLE
    public."ComputerDirectoryInfo",
    public."Processors",
    public."MemoryModules",
    public."Motherboards",
    public."PhysicalDisks",
    public."LogicalDisks",
    public."VideoAdapters",
    public."Monitors",
    public."BiosInfo",
    public."OperatingSystems",
    public."NetworkAdapters",
    public."InstalledApplications"
TO inventory_collector;

GRANT INSERT ON TABLE public."InventoryChanges"
TO inventory_collector;

COMMIT;