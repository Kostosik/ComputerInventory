# Архитектура

Модульный монолит, два исполняемых приложения, общая PostgreSQL на одном Windows Server. .NET 10 LTS, C# 14, ASP.NET Core Razor Pages, Bootstrap 5 (локальные ресурсы), EF Core 10/Npgsql, IIS, Windows Service, ILogger, xUnit. Версии SDK и пакетов определяются global.json и Directory.Packages.props. IIS, Windows Service и эксплуатационная конфигурация — целевое размещение, не подтверждённый статус.

```mermaid
flowchart TD
 Browser -->|HTTPS| Web
 Web --> DB[(PostgreSQL)]
 Collector --> DB
 Collector -->|LDAP| AD
 Collector -->|CIM / WinRM / Kerberos| PCs[Windows PCs / VLANs]
```

## Проекты
| Проект | TFM | Ответственность |
|---|---|---|
| Inventory.Core | net10.0 | Entities, Enums, Models, Services; правила сравнения |
| Inventory.Infrastructure | net10.0-windows | Persistence, ActiveDirectory, Windows/Collectors, Mapping |
| Inventory.Collector | net10.0-windows | Workers, Scheduling, Scanning |
| Inventory.Web | net10.0-windows | Pages, wwwroot, авторизация и запросы |
| Inventory.Tests | net10.0-windows | Критические проверки |

Infrastructure зависит от Core; Web и Collector от Core и Infrastructure. Core не зависит от EF/WMI/LDAP/ASP.NET. Не вводить интерфейс для каждого класса или Generic Repository.

## Поток данных
ActiveDirectoryDiscovery (LdapConnection, постраничный LDAP) обнаруживает объекты. ScanCoordinator формирует ScanResults. ComputerInventoryCollector через WindowsConnection открывает основной CimSession на ПК (Microsoft.Management.Infrastructure, WSManSessionOptions, Kerberos по FQDN), последовательно вызывает сборщики категорий, закрывает ресурсы. Сборщики возвращают типизированный результат, не пишут БД. InventoryChangeDetector сравнивает нормализованные данные; InventoryUpdater сохраняет состояние, историю и итог результата транзакционно. StdRegProv для реестра. Совместимость CIM и тайм-ауты проверяются прототипом.

## Очередь и расписание
Web создаёт Pending ScanRun, Collector опрашивает БД каждые 5 секунд. ScanScheduler создаёт такие же задания. Одна запись Running защищена условным уникальным индексом UX_ScanRuns_SingleRunning; захват выполняется условным UPDATE, параллельность по ПК, отдельный DbContext на операцию. BackgroundService, PeriodicTimer, Parallel.ForEachAsync. Прогресс через обычные HTTP-запросы. Отмена прекращает новые обследования и отменяет текущие где возможно; отмена кооперативная, тайм-аут не гарантирует немедленного завершения нативных операций. После перезапуска незавершённые Running помечаются Failed с причиной прерывания, Pending сохраняются. Плановый запуск при активном запуске пропускается с записью в лог. Автоматические повторы отсутствуют.

Значения по умолчанию: расписание выключено, понедельник 10:00 UTC при включении, 6 параллельных ПК, 15 с подключение, 30 с запрос, 180 с ПК. Настройки изменяемы. При 300 ПК и условных 30 с на ПК — около 25 минут без задержек.

## Безопасность и размещение (целевые требования)
Web под непривилегированной учётной записью, Collector под отдельной доменной учётной записью с необходимыми правами. Существующая административная учётная запись допустима для контролируемого MVP-теста; для эксплуатации ограничить права целевыми ПК, не использовать Domain Admin как постоянную службу. Windows Authentication IIS, политики Viewer/Administrator по группам AD. Web не выполняет удалённые команды, задания только типизированные и проверяемые; Collector проверяет область и параметры. Раздельные роли БД, Web читает инвентарь и управляет заданиями/настройками, Collector пишет результаты, миграции отдельной ролью. БД локальная, секреты вне репозитория. LDAP с подписанием/защищённым соединением, WinRM Kerberos без Basic/AllowUnencrypted; TCP 5985 при разрешённом политикой защищённом Kerberos-трафике. GPO менять только при необходимости, ограничивать firewall адресом сервера.

IIS HTTPS + Hosting Bundle; Collector Windows Service; PostgreSQL; резервные копии и проверка восстановления. Начальная оценка сервера 4 vCPU, 8 GiB RAM, 100 GiB SSD, не подтверждена нагрузкой. Логи консоль в разработке, Event Log в эксплуатации. Ошибки обследований в БД. Миграции централизованно при развёртывании.

## Статус реализации и границы проверки
Основные компоненты существуют. Web Program.cs регистрирует Razor Pages и UseAuthorization, но доменная аутентификация и политики ролей не подтверждены. Collector Program.cs регистрирует Worker и диагностический режим --probe (ldap, cim, registry, storage, monitor); промышленная регистрация Windows Service не подтверждена. Требования глобальной эксклюзивности заданий, восстановления и разделения прав подлежат проверке. См. [RISKS.md](RISKS.md) и [PERFORMANCE.md](PERFORMANCE.md).

Восстановление RecoverInterruptedRunsAsync завершает все найденные Running как Failed без проверки владельца задания. До отдельной проверки и реализации безопасного восстановления допускается только один экземпляр Collector; уникальный индекс сам по себе не гарантирует эксклюзивность фактических удалённых операций.
