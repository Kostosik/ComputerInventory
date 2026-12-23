# ComputerInventory

Централизованная безагентная инвентаризация Windows-компьютеров в доменной локальной сети. Целевой масштаб — около 300 ПК в нескольких VLAN.

## Возможности реализуемого MVP
Обнаружение через Active Directory, ручной и плановый сбор через CIM/WinRM, 14 категорий аппаратных и программных характеристик, актуальное состояние, история изменений, журнал ошибок, веб-интерфейс с поиском и фильтрами. Установка ПО на обследуемые ПК не требуется.

## Стек
.NET 10 LTS / C# 14, ASP.NET Core Razor Pages, Bootstrap 5, PostgreSQL, EF Core 10/Npgsql, LDAP, Microsoft.Management.Infrastructure. Windows Authentication, IIS и Windows Service — целевая конфигурация развёртывания.

## Структура решения
- src/Inventory.Core — модели и правила.
- src/Inventory.Infrastructure — БД, AD, Windows.
- src/Inventory.Collector — фоновый сбор.
- src/Inventory.Web — веб-интерфейс.
- tests/Inventory.Tests — проект для критических проверок; тестовые классы пока отсутствуют.

## Документация
- [ROADMAP](ROADMAP.md)
- [Требования](docs/REQUIREMENTS.md)
- [Архитектура](docs/ARCHITECTURE.md)
- [Модель данных](docs/DATA_MODEL.md)
- [Спецификация инвентаризации](docs/INVENTORY_SPEC.md)
- [Реестр решений](docs/DECISIONS.md)
- [Риски и безопасность](docs/RISKS.md)
- [Производительность](docs/PERFORMANCE.md)

## Статус
Основные компоненты сбора, хранения, очереди и Web реализованы. Готовность к эксплуатации не подтверждена: необходимы авторизация, критические тесты, пилот и измерения.

## Локальная сборка
Windows, SDK согласно global.json (10.0.405, latestPatch), PostgreSQL. Из корня решения:

```powershell
dotnet restore Inventory.sln
dotnet build Inventory.sln
```

Настроить ConnectionStrings:Inventory отдельно для Web и Collector через локальную конфигурацию или переменную окружения ConnectionStrings__Inventory. Подготовить БД и применить миграции EF Core до запуска. SQL-сценарии находятся в deploy/postgres. Для локального запуска использовать отдельные терминалы:

```powershell
dotnet run --project src/Inventory.Web
dotnet run --project src/Inventory.Collector
```

Это ориентир для разработки, не проверенная инструкция промышленного развёртывания. Не запускать сбор в рабочем домене до выполнения условий RISKS.md. Репозиторий публичный: не размещать секреты и реальные данные организации.
