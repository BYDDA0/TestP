using System.Windows.Media;
using TestP.Services;

namespace TestP.Models;

/// <summary>Проект (в TestY — объект верхнего уровня, содержит наборы и планы).</summary>
public class Project
{
    private string? _iconPath;
    private ImageSource? _iconImage;
    private bool _iconImageLoaded;

    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsArchived { get; set; }
    public bool IsPrivate { get; set; }
    public bool IsFavorite { get; set; }
    public string? IconText { get; set; }

    /// <summary>Относительный путь к загруженной иконке в локальном хранилище.</summary>
    public string? IconPath
    {
        get => _iconPath;
        set
        {
            _iconPath = value;
            _iconImageLoaded = false;
            _iconImage = null;
        }
    }

    /// <summary>Иконка проекта для отображения (загружается по требованию).</summary>
    public ImageSource? IconImage
    {
        get
        {
            if (!_iconImageLoaded)
            {
                _iconImageLoaded = true;
                _iconImage = ProjectIconStorage.Load(_iconPath);
            }

            return _iconImage;
        }
    }

    public bool HasIconImage => IconImage is not null;
    public int? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public int SuiteCount { get; set; }
    public int CaseCount { get; set; }
    public int PlanCount { get; set; }
    public int TestCount { get; set; }

    /// <summary>Может ли текущий пользователь редактировать и удалять проект.</summary>
    public bool CanManage { get; set; }

    /// <summary>Символ для кружка-иконки проекта.</summary>
    public string IconDisplay =>
        string.IsNullOrWhiteSpace(IconText)
            ? (string.IsNullOrWhiteSpace(Name) ? "?" : Name[..1].ToUpperInvariant())
            : IconText!;
}

/// <summary>Тестовый набор (Test Suite).</summary>
public class TestSuite
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public int? ParentSuiteId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsArchived { get; set; }
    public DateTime CreatedAt { get; set; }
    public int CaseCount { get; set; }
}

/// <summary>Пользовательский атрибут сущности (набор, кейс и т. п.).</summary>
public class CustomAttribute
{
    public int Id { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Value { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>Тест-кейс.</summary>
public class TestCase
{
    public int Id { get; set; }
    public int SuiteId { get; set; }
    public int ProjectId { get; set; }
    public string SuiteName { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Preconditions { get; set; }
    public string? Steps { get; set; }
    public string? ExpectedResult { get; set; }
    public string? Postconditions { get; set; }
    public string? Estimate { get; set; }
    public string Priority { get; set; } = "Medium";
    public bool IsArchived { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Labels { get; set; } = string.Empty;
    public string LabelIds { get; set; } = string.Empty;
    public string LastStatus { get; set; } = string.Empty;
    public string LastStatusColor { get; set; } = "#E5E7EB";
}

/// <summary>Шаг тест-кейса (режим «Шаги»).</summary>
public class TestCaseStep
{
    public int Id { get; set; }
    public int TestCaseId { get; set; }
    public int SortOrder { get; set; }
    public string? Title { get; set; }
    public string? Scenario { get; set; }
    public string? ExpectedResult { get; set; }
    public string? AttachmentName { get; set; }
    public string? AttachmentPath { get; set; }
}

/// <summary>Тест плана (кейс, добавленный в прогон) для окна результатов.</summary>
public class PlanTestItem
{
    public int TestId { get; set; }
    public int TestRunId { get; set; }
    public int TestCaseId { get; set; }
    public string CaseTitle { get; set; } = string.Empty;
    public string? CaseDescription { get; set; }
    public string? Preconditions { get; set; }
    public string? Postconditions { get; set; }
    public string? Steps { get; set; }
    public string? ExpectedResult { get; set; }
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string StatusColor { get; set; } = "#9AA5B1";
    public int? AssignedToUserId { get; set; }
    public string RunName { get; set; } = string.Empty;
    public string? Comment { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>Тестовый прогон плана.</summary>
public class TestRunInfo
{
    public int Id { get; set; }
    public int TestPlanId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Version { get; set; }

    public string Display => string.IsNullOrWhiteSpace(Version) ? Name : $"{Name} · {Version}";
}

/// <summary>Тестовый план.</summary>
public class TestPlan
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? ParentPlanId { get; set; }
    public string? Parameters { get; set; }
    public bool IsActive { get; set; }
    public bool IsPublic { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatorName { get; set; } = string.Empty;

    public int TotalTests { get; set; }
    public int PassedTests { get; set; }
    public int FailedTests { get; set; }
    public int ProgressPercent { get; set; }

    public string Period =>
        StartDate.HasValue && EndDate.HasValue
            ? $"{StartDate.Value:dd.MM.yyyy} — {EndDate.Value:dd.MM.yyyy}"
            : "не задан";
}

/// <summary>Пользователь системы.</summary>
public class TestUser
{
    public int Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string Role { get; set; } = "Engineer";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    public string FullName =>
        string.IsNullOrWhiteSpace(FirstName) && string.IsNullOrWhiteSpace(LastName)
            ? UserName
            : $"{FirstName} {LastName}".Trim();

    public string RoleDisplay => Role switch
    {
        "Admin" => "Администратор",
        _ => "Пользователь"
    };
}

/// <summary>Участник проекта с ролью доступа.</summary>
public class ProjectMember
{
    public int ProjectId { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string Role { get; set; } = "User";
    public DateTime AddedAt { get; set; }

    /// <summary>Можно ли удалить участника из проекта (владельца удалять нельзя).</summary>
    public bool CanRemove { get; set; }

    public string FullName =>
        string.IsNullOrWhiteSpace(FirstName) && string.IsNullOrWhiteSpace(LastName)
            ? UserName
            : $"{FirstName} {LastName}".Trim();

    public string RoleDisplay => Role switch
    {
        "Admin" => "Администратор",
        _ => "Пользователь"
    };
}

/// <summary>Интеграция проекта с внешним сервисом (например, трекером дефектов).</summary>
public class Integration
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Ссылка сервиса; может содержать плейсхолдеры {{TESTY_PROJECT_ID}} и {{TESTY_PLAN_ID}}.</summary>
    public string ServiceUrl { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    /// <summary>Может ли текущий пользователь изменять интеграцию.</summary>
    public bool CanEdit { get; set; }
}

/// <summary>Статус теста (PASSED, FAILED, ...).</summary>
public class TestStatus
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#9AA5B1";
    public int SortOrder { get; set; }
}

/// <summary>Лейбл тест-кейса.</summary>
public class Label
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#2F80ED";
}

/// <summary>Общее уведомление (видно всем пользователям).</summary>
public class NotificationItem
{
    public int Id { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string InitiatorName { get; set; } = "Система";
}

/// <summary>Файл, прикреплённый к сущности (набор, кейс, шаг, план или тест).</summary>
public class Attachment
{
    public int Id { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StoredPath { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public int? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public string SizeDisplay => FileSize switch
    {
        < 1024 => $"{FileSize} Б",
        < 1024 * 1024 => $"{FileSize / 1024.0:0.#} КБ",
        _ => $"{FileSize / (1024.0 * 1024.0):0.#} МБ"
    };
}
