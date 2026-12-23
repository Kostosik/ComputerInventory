# Модель данных

17 DbSet подтверждены InventoryDbContext. Ниже логическая схема; точные типы, ограничения и индексы определяются EF-конфигурациями и миграциями. Полная сверка каждого поля и ограничения ещё не выполнена. UUID внутренние ключи, PostgreSQL uuid/text/integer/bigint/boolean/date/timestamptz/jsonb, UTC, enum integer со стабильными значениями. Неизвестные характеристики nullable.

| Таблица | Поля (помимо ключей) |
|---|---|
| Computers | AdObjectGuid, Hostname, Fqdn, Domain, Manufacturer, Model, SerialNumber, HardwareUuid, SystemType, ChassisTypes, CurrentUser, CurrentUserObservedAt, FirstDiscoveredAt, LastDiscoveredAt, LastScanAt, LastSuccessfulScanAt, LastScanStatus, DirectoryStatus, BaselineCategories |
| ComputerDirectoryInfo | DistinguishedName, SamAccountName, Description, UserAccountControl, OperatingSystem, OperatingSystemVersion, CreatedAt, ChangedAt, LastLogonTimestamp, LastDiscoverySearchBaseDn |
| Processors | Name, Manufacturer, DeviceId, ProcessorId, SocketDesignation, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed, DataWidth, Architecture, L2CacheSize, L3CacheSize |
| MemoryModules | Manufacturer, PartNumber, SerialNumber, CapacityBytes, Speed, ConfiguredSpeed, MemoryType, FormFactor, DeviceLocator, BankLabel |
| Motherboards | Manufacturer, Product, SerialNumber, Version |
| PhysicalDisks | FriendlyName, Manufacturer, Model, SerialNumber, UniqueId, SizeBytes, MediaType, BusType, FirmwareVersion |
| LogicalDisks | DeviceId, VolumeName, VolumeSerialNumber, FileSystem, SizeBytes, FreeSpaceBytes |
| VideoAdapters | Name, AdapterCompatibility, VideoProcessor, PnpDeviceId, DriverVersion, DriverDate, AdapterRamBytes |
| Monitors | Manufacturer, FriendlyName, ProductCode, SerialNumber, YearOfManufacture, WeekOfManufacture, InstanceName, Active, Width, Height, ConnectionType |
| BiosInfo | Manufacturer, SmbiosBiosVersion, ReleaseDate, SerialNumber, SmbiosMajorVersion, SmbiosMinorVersion, FirmwareType |
| OperatingSystems | Caption, Version, BuildNumber, OperatingSystemSku, Architecture, InstallDate, LastBootUpTime, Language, ProductType, DisplayVersion, EditionId, Ubr |
| NetworkAdapters | Name, Manufacturer, PnpDeviceId, Guid, MacAddress, AdapterType, PhysicalAdapter, Speed, ConnectionStatus, Addresses, Gateways, DnsServers, DhcpEnabled |
| InstalledApplications | Name, Version, Publisher, InstallDate, EstimatedSizeBytes, InstallLocation, InstallScope, Source, UserSid, IsSystemComponent, ReleaseType |
| InventoryChanges | ComputerId, ScanResultId, DetectedAt, Category, ComponentKey, ComponentName, ChangeType, OldValues, NewValues |
| ScanRuns | TriggerType, Status, CreatedAt, StartedAt, CompletedAt, RequestedBy, Scope, ErrorMessage, CancellationRequestedAt |
| ScanResults | ScanRunId, ComputerId, Status, StartedAt, CompletedAt, ErrorMessage, CategoryResults |
| InventorySettings | singleton Id, SearchBaseDn, ScheduleEnabled, ScheduleDay, ScheduleTime, TimeZone, MaxConcurrency, ConnectionTimeout, QueryTimeout, ComputerTimeout |

## Ключи и связи
Computers.Id PK; AdObjectGuid UNIQUE NOT NULL. AD objectGUID определяет идентичность, не hostname/IP/MAC/аппаратный UUID. Новый объект AD — новый ПК; повторное использование объекта для другого железа — изменения той же карточки. Автоматического слияния нет.
ComputerDirectoryInfo, Motherboards, BiosInfo, OperatingSystems: ComputerId PK/FK, 0..1 запись. Коллекции: Id PK, ComputerId FK, ComponentKey NOT NULL, UNIQUE(ComputerId, ComponentKey). Ключи описаны в спецификации. ScanResults UNIQUE(ScanRunId, ComputerId). InventoryChanges ссылается на компьютер и результат, не на удаляемый компонент. Компьютеры автоматически не удаляются.
DirectoryStatus: Active, Disabled, Missing. Missing только после достоверного полного поиска в соответствующей области, не при смене scope или ошибке LDAP.
ScanRuns: Pending, Running, Completed, Failed, Cancelled; TriggerType Manual/Scheduled. ScanResults: Pending, Running, Success, Partial, Unreachable, Failed, Cancelled. Категории: Success, Partial, Failed, Unsupported, NotCollected. CategoryResults jsonb содержит статус, count, error и при необходимости время наблюдения.

## История
Added/Modified/Removed, одна запись на компонент за результат сканирования. OldValues/NewValues jsonb: изменившиеся поля для Modified, полный набор для Added/Removed. DetectedAt — время обнаружения, не фактическое время изменения. Первый полный успешный результат категории — baseline без событий. До baseline частичные данные можно показать, но не формировать историю. После baseline частичный результат обновляет только достоверные поля, не удаляет отсутствующие компоненты. Ошибка сохраняет прежнее состояние. Успешный пустой результат отличается от ошибки. Неизвестное значение не перезаписывает известное; достоверное отсутствие значения допускает очистку. Состояние, история и итог ScanResult атомарны; повторная обработка завершённого результата запрещена. Последняя успешная категория определяется по журналу. Нет полных снимков, автоматической очистки истории в MVP.

## Индексы и хранение
Computers: AdObjectGuid unique, Hostname, LastScanStatus, DirectoryStatus. Коллекции: unique ComputerId/ComponentKey. InstalledApplications.Name; InventoryChanges (ComputerId, DetectedAt), DetectedAt; ScanResults (ScanRunId, ComputerId) unique, (ComputerId, CompletedAt); ScanRuns.CreatedAt. FK и дополнительные индексы по запросам. Addresses jsonb (address/prefixLength), gateways/DNS inet[] либо эквивалентное отображение Npgsql после проверки. Не создавать отдельные каталоги ПО, оборудования, VLAN, агрегаты или EAV. Общие объёмы и счётчики вычисляются запросами; неизвестные значения не выдаются за ноль. Поиск средствами БД.

## Миграции
- InitialCreate — исходная схема.
- AddDiscoverySearchBase — nullable text LastDiscoverySearchBaseDn в ComputerDirectoryInfo.
- AddInventoryBaseline — integer[] BaselineCategories в Computers, пустой массив по умолчанию.
- AddScanCancellation — nullable timestamptz CancellationRequestedAt в ScanRuns.

Источники: src/Inventory.Infrastructure/Persistence/Migrations и src/Inventory.Core/Entities. BaselineCategories хранит категории с установленной базовой линией; CancellationRequestedAt фиксирует запрос отмены, а не завершение операции. Оценка роста БД: [PERFORMANCE.md](PERFORMANCE.md).

ScanRunConfiguration задаёт индекс CreatedAt, составной индекс Status/CreatedAt и условный уникальный индекс UX_ScanRuns_SingleRunning для Status = 1 (Running). Это ограничение состояния БД, не блокировка работающего процесса. См. R-16 в [RISKS.md](RISKS.md).
