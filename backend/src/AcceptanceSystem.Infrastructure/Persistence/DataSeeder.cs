using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Infrastructure.Persistence;

public static class DataSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context, IPasswordHasher passwordHasher)
    {
        await SeedAdminAsync(context, passwordHasher);
        await SeedSubTaskTemplatesAsync(context);
        await SeedDocumentTypesAsync(context);
    }

    // Development-only: гарантирует лида каждой исполнительской роли среди тест-юзеров. Идемпотентно —
    // повышает sre@/analyst@/rm@test.ru, только если у роли ещё нет лида. Условие = фильтр уникального индекса
    // «один лид на роль» (is_lead без учёта IsActive), иначе повышение при «спящем» лиде сломало бы индекс. В проде лидов назначает админ.
    public static async Task SeedTestLeadsAsync(ApplicationDbContext context)
    {
        var leads = new[]
        {
            (UserRole.SRE,            "sre@test.ru"),
            (UserRole.Analyst,        "analyst@test.ru"),
            (UserRole.ReleaseManager, "rm@test.ru"),
        };

        var changed = false;
        foreach (var (role, email) in leads)
        {
            if (await context.Users.AnyAsync(u => u.Role == role && u.IsLead))
                continue;

            var user = await context.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
            if (user is null) continue;

            user.PromoteToLead();
            changed = true;
        }

        if (changed) await context.SaveChangesAsync();
    }

    public static async Task SeedTestDataAsync(ApplicationDbContext context, IPasswordHasher passwordHasher)
    {
        if (await context.Users.AnyAsync(u => u.Email == "rp@test.ru"))
            return;

        var hash = passwordHasher.Hash("Test123!");

        // --- Пользователи (6: 2×RP, MP, SRE, Analyst, RM) ---
        var rp = User.Create("Иванов Иван Иванович", "rp@test.ru", UserRole.RP, hash);
        var rp2 = User.Create("Николаев Николай Александрович", "rp2@test.ru", UserRole.RP, hash);
        var mp = User.Create("Петрова Мария Сергеевна", "mp@test.ru", UserRole.MP, hash);
        var sre = User.Create("Сидоров Алексей Дмитриевич", "sre@test.ru", UserRole.SRE, hash);
        var analyst = User.Create("Козлова Елена Павловна", "analyst@test.ru", UserRole.Analyst, hash);
        var rm = User.Create("Морозов Дмитрий Андреевич", "rm@test.ru", UserRole.ReleaseManager, hash);
        // Лиды трёх исполнительских ролей — исполнители по умолчанию при автосоздании подзадач.
        sre.PromoteToLead();
        analyst.PromoteToLead();
        rm.PromoteToLead();
        context.Users.AddRange(rp, rp2, mp, sre, analyst, rm);

        // --- Хелпер: ближайший рабочий день от today+offset ---
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        DateOnly Wd(int offset)
        {
            var d = today.AddDays(offset);
            if (offset >= 0)
            {
                while (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) d = d.AddDays(1);
            }
            else
            {
                while (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) d = d.AddDays(-1);
            }
            return d;
        }

        // --- Контракты (5) ---
        var c1 = Contract.Create("ГК-2026/001",
            "https://zakupki.gov.ru/epz/order/notice/ea20/view/common-info.html?regNumber=0001",
            "АИС Документооборот", ContractKind.Modernization, rp.Id);
        var c2 = Contract.Create("ГК-2026/002", null,
            "ПТК Мониторинг", ContractKind.Maintenance, rp.Id);
        var c3 = Contract.Create("ГК-2026/003",
            "https://zakupki.gov.ru/epz/order/notice/ea20/view/common-info.html?regNumber=0003",
            "ЕИС Кадры", ContractKind.Modernization, rp.Id);
        var c4 = Contract.Create("ГК-2025/004", null,
            "АИС Бухгалтерия", ContractKind.Modernization, rp.Id);
        var c5 = Contract.Create("ГК-2026/005", null,
            "СЭД Регион", ContractKind.MaintenanceAdaptive, rp2.Id);
        context.Contracts.AddRange(c1, c2, c3, c4, c5);

        // --- Этапы (8) ---
        var s1_1 = Stage.Create(c1.Id, 1, "Разработка ТЗ", Wd(60));
        var s1_2 = Stage.Create(c1.Id, 2, "Приёмочные испытания", Wd(120));
        var s2_1 = Stage.Create(c2.Id, 1, "Обслуживание Q3-2026", Wd(90));
        var s2_2 = Stage.Create(c2.Id, 2, "Обслуживание Q4-2026", Wd(180));
        var s3_1 = Stage.Create(c3.Id, 1, "Разработка и внедрение", Wd(45));
        var s3_2 = Stage.Create(c3.Id, 2, "Опытная эксплуатация", Wd(150));
        var s4_1 = Stage.Create(c4.Id, 1, "Модернизация модуля расчётов");
        var s5_1 = Stage.Create(c5.Id, 1, "Подготовительные работы", Wd(90));
        context.Stages.AddRange(s1_1, s1_2, s2_1, s2_2, s3_1, s3_2, s4_1, s5_1);

        // Демо-сценарий (задачи, подзадачи, вложения, аудит, уведомления) намеренно не создаётся:
        // dev-сид наполняет только пользователей, контракты и этапы — задачи заводятся вручную.

        await context.SaveChangesAsync();
    }

    private static async Task SeedAdminAsync(ApplicationDbContext context, IPasswordHasher passwordHasher)
    {
        if (await context.Users.AnyAsync(u => u.Role == UserRole.Admin))
            return;

        var admin = User.Create(
            "Системный Администратор",
            "admin@acceptance-system.ru",
            UserRole.Admin,
            passwordHasher.Hash("Admin123!"));

        context.Users.Add(admin);
        await context.SaveChangesAsync();
    }

    private static async Task SeedSubTaskTemplatesAsync(ApplicationDbContext context)
    {
        var adminId = await context.Users
            .Where(u => u.Role == UserRole.Admin)
            .Select(u => u.Id)
            .FirstOrDefaultAsync();

        if (adminId == Guid.Empty) return;

        // Дефолтный набор — системный инвариант автосоздания первого круга. Досеваем
        // недостающие по (Role, Title), даже если необязательные шаблоны уже есть в БД.
        var defaults = new[]
        {
            (SubTaskRole.Analyst,        "Проверку документации в части описания."),
            (SubTaskRole.Analyst,        "проверку документации в части сетевой связанности."),
            (SubTaskRole.SRE,            "проверку документации в части надёжности"),
            (SubTaskRole.ReleaseManager, "проверку выполнения требований в части передачи кода и его компиляции."),
        };

        var existing = await context.Set<SubTaskTemplate>()
            .Select(t => new { t.Role, t.Title })
            .ToListAsync();
        var existingKeys = existing.Select(e => (e.Role, e.Title)).ToHashSet();

        foreach (var (role, title) in defaults)
            if (!existingKeys.Contains((role, title)))
                context.Set<SubTaskTemplate>().Add(SubTaskTemplate.CreateDefault(role, title, adminId));

        // Необязательные — только на полностью пустой таблице (как раньше), чтобы не плодить дубли.
        if (existing.Count == 0)
            context.Set<SubTaskTemplate>().AddRange(
                SubTaskTemplate.Create(SubTaskRole.SRE, "Проверка работоспособности стенда", adminId),
                SubTaskTemplate.Create(SubTaskRole.SRE, "Анализ метрик мониторинга", adminId),
                SubTaskTemplate.Create(SubTaskRole.SRE, "Проверка логирования", adminId),
                SubTaskTemplate.Create(SubTaskRole.Analyst, "Проверка функциональных требований", adminId),
                SubTaskTemplate.Create(SubTaskRole.Analyst, "Проверка тестовых сценариев", adminId),
                SubTaskTemplate.Create(SubTaskRole.Analyst, "Анализ документации", adminId),
                SubTaskTemplate.Create(SubTaskRole.ReleaseManager, "Проверка состава релиза", adminId),
                SubTaskTemplate.Create(SubTaskRole.ReleaseManager, "Проверка процедуры развёртывания", adminId),
                SubTaskTemplate.Create(SubTaskRole.ReleaseManager, "Проверка отката", adminId));

        await context.SaveChangesAsync();
    }

    private static async Task SeedDocumentTypesAsync(ApplicationDbContext context)
    {
        if (await context.DocumentTypes.AnyAsync())
            return;

        // Предварительный справочник из листа «Списки документов и ГК» (56→52: сведены 4 пары-дубля, оставлены подробные формулировки).
        // Финальные формулировки согласуются с заказчиком, справочник редактируется в UI.
        // Аргументы Create: name, order, isActive, usedIn{Modernization,Maintenance,MaintenanceAdaptive}, requiredFor{Analyst,Sre,ReleaseManager}.
        var documentTypes = new[]
        {
            DocumentType.Create("Техническое задание", 1, true, true, true, true, true, true, true),
            DocumentType.Create("Регламент оказания услуг", 2, true, false, true, true, true, true, true),
            DocumentType.Create("График ППР", 3, true, false, true, true, false, true, true),
            DocumentType.Create("База знаний", 4, true, false, true, true, true, true, false),
            DocumentType.Create("Руководство пользователя", 5, true, true, true, true, true, false, false),
            DocumentType.Create("Руководство администратор", 6, true, true, true, true, false, false, false),
            DocumentType.Create("Анкета постановки системы на мониторинг", 7, true, true, true, true, false, true, false),
            DocumentType.Create("Анкета резервного копирования", 8, true, false, true, true, false, true, false),
            DocumentType.Create("Отчет об оказанных услугах", 9, true, false, true, true, false, true, true),
            DocumentType.Create("Детализированный отчет", 10, true, false, true, true, true, true, true),
            DocumentType.Create("ЧТЗ", 11, true, true, false, true, true, true, true),
            DocumentType.Create("Расчет стоимости выполненных работ", 12, true, true, false, true, false, false, false),
            DocumentType.Create("Ведомость технического проекта", 13, true, true, false, true, false, false, false),
            DocumentType.Create("Пояснительная записка", 14, true, true, false, true, true, true, true),
            DocumentType.Create("Описание программного обеспечения", 15, true, true, false, true, true, true, false),
            DocumentType.Create("Акт о проведении пусконаладочных работ", 16, true, true, false, true, false, false, true),
            DocumentType.Create("Программа и методика предварительных испытаний", 17, true, true, false, true, true, true, true),
            DocumentType.Create("Программа опытной эксплуатации", 18, true, true, false, true, false, true, false),
            DocumentType.Create("Протокол предварительных испытаний", 19, true, true, false, true, false, false, true),
            DocumentType.Create("Протокол устранения недостатков, выявленных в ходе ППСИ", 20, true, true, false, true, false, false, true),
            DocumentType.Create("Акт о приемке Системы в опытную эксплуатацию", 21, true, true, false, true, false, true, true),
            DocumentType.Create("Отчет о проведении опытной эксплуатации с приложенным журналом опытной эксплуатации", 22, true, true, false, true, false, true, false),
            DocumentType.Create("Акт о завершении опытной эксплуатации", 23, true, true, false, true, false, true, true),
            DocumentType.Create("Программа и методика приемо-сдаточных испытаний", 24, true, true, false, true, true, true, true),
            DocumentType.Create("Протокол приемо-сдаточных испытаний", 25, true, true, false, true, false, false, true),
            DocumentType.Create("Программное обеспечение модернизированной Системы, включая исходные коды, на машинном носителе (CD и (или) DVD", 26, true, true, false, true, false, false, true),
            DocumentType.Create("Акт передачи исходного кода и дистрибутива", 27, true, true, false, true, false, false, true),
            DocumentType.Create("Акт о готовности системы к эксплуатации", 28, true, true, false, true, false, true, true),
            DocumentType.Create("Паспорт системы (проект)", 29, true, true, false, true, true, true, true),
            DocumentType.Create("Накладная на передачу эксплуатационной и технической документации", 30, true, true, false, true, false, false, false),
            DocumentType.Create("Акт приема-передачи исключительных прав", 31, true, true, false, true, false, false, false),
            DocumentType.Create("Инструкция программиста (разработчика)", 32, true, true, false, true, true, true, false),
            DocumentType.Create("Схема архитектуры программного обеспечения (с указанием: - всего ПО, которое используется: операционные системы, СУБД, веб-серверы, серверы приложений, брокеры сообщений, фреймворки, библиотеки и др.)", 33, true, true, false, true, true, true, false),
            DocumentType.Create("Схема функциональной архитектуры (с описанием функциональных модулей)", 34, true, true, false, true, true, true, false),
            DocumentType.Create("Схемы интеграционной архитектуры (с описанием реализованных интеграций с указанием: портов, протоколов, интеграционных платформ, методов, перечня передаваемых данных, инициаторов взаимодействия и др.)", 35, true, true, false, true, true, true, false),
            DocumentType.Create("Схема информационных потоков (с описанием передаваемых/принимаемых данных внутри системы и во внешние системы)", 36, true, true, false, true, true, true, false),
            DocumentType.Create("Схема логической модели данных", 37, true, true, false, true, false, true, false),
            DocumentType.Create("Схема физической модели данных", 38, true, true, false, true, false, true, false),
            DocumentType.Create("Спецификации на реализованные прикладные программные интерфейсы (API) с указанием протоколов, портов, форматов данных, методов вызова, примеров запросов и ответов", 39, true, true, false, true, true, false, false),
            DocumentType.Create("Проектные решения по интеграции со смежными информационными системами (отдельно на каждую интеграцию), включая схемы информационных потоков, перечни передаваемых данных, инициаторов взаимодействия.", 40, true, true, false, true, true, true, false),
            DocumentType.Create("Спецификации на реализованные функциональные модули (бизнес-функции) с описанием входных и выходных параметров, бизнес-правил, условий выполнения, ошибок", 41, true, true, false, true, true, false, false),
            DocumentType.Create("Схемы текущих и целевых бизнес-процессов в нотации BPMN или IDEF0", 42, true, true, false, true, true, false, false),
            DocumentType.Create("Схемы сценариев использования (Use Case) для каждой роли пользователя.", 43, true, true, false, true, true, false, true),
            DocumentType.Create("Описание архитектуры системы (структура, компоненты, связи, инфраструктура) с архитектурной схемой уровня C4.", 44, true, true, false, true, true, false, false),
            DocumentType.Create("Схемы технологической архитектуры / инфраструктуры с именами и IP-адресами серверов.", 45, true, true, false, true, true, true, false),
            DocumentType.Create("Модель угроз и нарушителя информационной безопасности", 46, true, true, false, true, false, true, false),
            DocumentType.Create("Акт классификации системы (по уровню защищённости и защищённости персональных данных)", 47, true, true, false, true, false, true, false),
            DocumentType.Create("Акт категорирования объекта критической информационной инфраструктуры (при наличии оснований)", 48, true, true, false, true, false, true, false),
            DocumentType.Create("Отчёт о выполнении анализа влияния функций развиваемых подсистем на классы защищённости", 49, true, true, false, true, false, true, false),
            DocumentType.Create("Отчет о проведении функционального тестирования", 50, true, true, false, true, false, false, true),
            DocumentType.Create("Отчет о проведении нагрузочного тестирования", 51, true, true, false, true, false, true, true),
            DocumentType.Create("Отчет о проведении интеграционного тестирования", 52, true, true, false, true, true, true, true),
        };

        context.DocumentTypes.AddRange(documentTypes);
        await context.SaveChangesAsync();
    }
}
