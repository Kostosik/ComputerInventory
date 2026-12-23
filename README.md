# ComputerInventory

Централизованная безагентная инвентаризация Windows-компьютеров в доменной локальной сети. Целевой масштаб — около 300 ПК в нескольких VLAN.

## Возможности MVP
Обнаружение через Active Directory, ручной и плановый сбор через CIM/WinRM, 14 категорий аппаратных и программных характеристик, актуальное состояние, история изменений, журнал ошибок, веб-интерфейс с поиском и фильтрами. Установка ПО на обследуемые ПК не требуется.

## Стек
.NET 10 LTS / C# 14, ASP.NET Core Razor Pages, Bootstrap 5, PostgreSQL, EF Core 10/Npgsql, LDAP, Microsoft.Management.Infrastructure, Windows Authentication, IIS, Windows Service.

## Планируемая структура
- src/Inventory.Core — модели и правила.
- src/Inventory.Infrastructure — БД, AD, Windows.
- src/Inventory.Collector — фоновый сбор.
- src/Inventory.Web — веб-интерфейс.
- tests/Inventory.Tests — критические проверки.

## Документация
- [ROADMAP](ROADMAP.md)
- [Требования](docs/REQUIREMENTS.md)
- [Архитектура](docs/ARCHITECTURE.md)
- [Модель данных](docs/DATA_MODEL.md)
- [Спецификация инвентаризации](docs/INVENTORY_SPEC.md)
- [Реестр решений](docs/DECISIONS.md)

## Статус
Проектирование завершено, исходный код ещё не создан. Следующий этап — создание решения и технический прототип .NET 10 для проверки LDAP/CIM. Инструкции сборки и установки появятся после реализации. Репозиторий публичный: не размещать секреты и реальные данные организации.
