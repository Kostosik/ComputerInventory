# Спецификация инвентаризации

14 категорий. Источники штатные, без агентов. Поля ниже — целевой набор, доступность проверяется прототипом. По умолчанию root/cimv2.

| Категория | Источник | Поля / ключ |
|---|---|---|
| Компьютер | Win32_ComputerSystem, ComputerSystemProduct, BIOS, SystemEnclosure | Name, Domain, Manufacturer, Model, SystemType, UUID, IdentifyingNumber, SerialNumber, ChassisTypes; singleton |
| AD | LDAP | objectGUID, name, dNSHostName, sAMAccountName, distinguishedName, description, userAccountControl, whenCreated, whenChanged, lastLogonTimestamp, operatingSystem, operatingSystemVersion; singleton |
| CPU | Win32_Processor | Name, Manufacturer, DeviceID, ProcessorId, SocketDesignation, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed, DataWidth, Architecture, L2/L3CacheSize; DeviceID |
| RAM | Win32_PhysicalMemory, PhysicalMemoryArray | Manufacturer, PartNumber, SerialNumber, Capacity, Speed, ConfiguredClockSpeed, SMBIOSMemoryType, FormFactor, DeviceLocator, BankLabel; DeviceLocator+BankLabel; MemoryDevices/MaxCapacityEx (bytes) или MaxCapacity (KiB) проверить |
| Плата | Win32_BaseBoard | Manufacturer, Product, SerialNumber, Version; singleton |
| Физические диски | MSFT_PhysicalDisk (root/Microsoft/Windows/Storage), MSFT_Disk/Win32_DiskDrive при необходимости | FriendlyName, Manufacturer, Model, SerialNumber, UniqueId, Size, MediaType, BusType, FirmwareVersion; UniqueId или идентификатор источника |
| Логические диски | Win32_LogicalDisk | DeviceID, VolumeName, VolumeSerialNumber, FileSystem, Size, FreeSpace; DriveType=3; буква диска |
| GPU | Win32_VideoController | Name, AdapterCompatibility, VideoProcessor, PNPDeviceID, DriverVersion, DriverDate, AdapterRAM; PNPDeviceID |
| Мониторы | WmiMonitorID, WmiMonitorBasicDisplayParams, WmiMonitorConnectionParams (root/wmi) | ManufacturerName, UserFriendlyName, ProductCodeID, SerialNumberID, YearOfManufacture, WeekOfManufacture, InstanceName, Active, размеры и подключение; InstanceName |
| BIOS | Win32_BIOS | Manufacturer, SMBIOSBIOSVersion, ReleaseDate, SerialNumber, SMBIOSMajor/MinorVersion; singleton; источник режима UEFI уточнить |
| ОС | Win32_OperatingSystem + HKLM SOFTWARE/Microsoft/Windows NT/CurrentVersion | Caption, Version, BuildNumber, OperatingSystemSKU, OSArchitecture, InstallDate, LastBootUpTime, OSLanguage, ProductType, DisplayVersion, EditionID, UBR; singleton |
| Сеть | Win32_NetworkAdapter + Configuration | Name, Manufacturer, PNPDeviceID, GUID, MACAddress, AdapterType, PhysicalAdapter, Speed, NetConnectionStatus, IPAddress, IPSubnet, DefaultIPGateway, DNSServerSearchOrder, DHCPEnabled; GUID |
| ПО | StdRegProv, HKLM SOFTWARE/Microsoft/Windows/CurrentVersion/Uninstall и WOW6432Node | DisplayName, DisplayVersion, Publisher, InstallDate, EstimatedSize, InstallLocation, SystemComponent, ReleaseType; scope+registry view/path+subkey (+ SID при пользовательском источнике) |
| Пользователь | Win32_ComputerSystem.UserName | Текущий консольный пользователь и время наблюдения; singleton |

## Правила
Байты для объёмов, CPU MHz, RAM единицы источника с явным обозначением, сеть bit/s, UTC, нормализованные MAC/IP, обрезка лишних пробелов, null для неизвестного. Порядок коллекций не влияет на сравнение, порядок DNS сохраняется если значим. Ключи локальны для ПК; пустые/дублирующиеся ключи делают результат неполным, не угадывать соответствие. Смена ключа может означать Removed+Added. Не использовать Win32_Product (проверки MSI). Не сканировать файловую систему. HKU/MSIX и RDP-сессии — исследование полноты, не обещание поддержки; обязательный минимум ПО — машинные uninstall-записи. EDID декодировать из массивов; отсутствие активного монитора не доказывает удаление. AdapterRAM uint32 ненадёжен для больших GPU; не выдавать ошибочные значения за достоверные. MediaType и BusType различны; VLAN не выводить из IP. AD lastLogonTimestamp приблизителен; ОС из AD отдельно от фактической. Пользователь не является владельцем ПК.

## История
Отслеживаем состав и устойчивые характеристики оборудования, BIOS, ОС, ПО, имя/домен/модель ПК, OU/описание/состояние AD, IP/MAC/маски/шлюзы/DNS/DHCP, размеры и метки томов. Только актуальное состояние: свободное место, текущий пользователь, последняя загрузка, доступность, скорость/состояние соединения, активность монитора, lastLogonTimestamp, время сканирования. Ошибки и частичные результаты обрабатываются по DATA_MODEL.md. Не считать отсутствие монитора удалением без достоверного подтверждения; ограничение источника фиксировать.
