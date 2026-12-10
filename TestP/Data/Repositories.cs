using Microsoft.Data.SqlClient;
using TestP.Models;
using TestP.Services;

namespace TestP.Data;

public static class ProjectsRepository
{
    private const string SelectProjectsSql = @"
            SELECT p.Id, p.Name, p.Description, p.IsArchived, p.IsPrivate, p.IsFavorite,
                   p.IconText, p.IconPath, p.CreatedByUserId, p.CreatedAt,
                   (SELECT COUNT(*) FROM dbo.TestSuites s WHERE s.ProjectId = p.Id) AS SuiteCount,
                   (SELECT COUNT(*) FROM dbo.TestCases c
                      JOIN dbo.TestSuites s2 ON s2.Id = c.SuiteId
                     WHERE s2.ProjectId = p.Id) AS CaseCount,
                   (SELECT COUNT(*) FROM dbo.TestPlans pl WHERE pl.ProjectId = p.Id) AS PlanCount,
                   (SELECT COUNT(*) FROM dbo.Tests t
                      JOIN dbo.TestRuns r ON r.Id = t.TestRunId
                      JOIN dbo.TestPlans pl2 ON pl2.Id = r.TestPlanId
                     WHERE pl2.ProjectId = p.Id) AS TestCount
            FROM dbo.Projects p";

    public static Task<List<Project>> GetAllAsync(bool includeArchived = false, int? ownerUserId = null) =>
        Db.QueryAsync(SelectProjectsSql + @"
            WHERE (@IncludeArchived = 1 OR p.IsArchived = 0)
              AND (@OwnerUserId IS NULL
                   OR p.CreatedByUserId = @OwnerUserId
                   OR EXISTS (SELECT 1 FROM dbo.ProjectMembers pm
                              WHERE pm.ProjectId = p.Id AND pm.UserId = @OwnerUserId))
            ORDER BY p.IsArchived, p.Name",
            MapProject,
            Db.Param("@IncludeArchived", includeArchived ? 1 : 0),
            Db.Param("@OwnerUserId", ownerUserId));

    public static async Task<Project?> GetByIdAsync(int id)
    {
        var items = await Db.QueryAsync(SelectProjectsSql + @"
            WHERE p.Id = @Id",
            MapProject,
            Db.Param("@Id", id));

        return items.FirstOrDefault();
    }

    private static Project MapProject(SqlDataReader r) => new()
    {
        Id = r.Int("Id"),
        Name = r.Str("Name"),
        Description = r.StrNullable("Description"),
        IsArchived = r.Bool("IsArchived"),
        IsPrivate = r.Bool("IsPrivate"),
        IsFavorite = r.Bool("IsFavorite"),
        IconText = r.StrNullable("IconText"),
        IconPath = r.StrNullable("IconPath"),
        CreatedByUserId = r.IntNullable("CreatedByUserId"),
        CreatedAt = r.Date("CreatedAt"),
        SuiteCount = r.Int("SuiteCount"),
        CaseCount = r.Int("CaseCount"),
        PlanCount = r.Int("PlanCount"),
        TestCount = r.Int("TestCount")
    };

    public static async Task<int> InsertAsync(
        string name,
        string? description,
        bool isPrivate,
        bool isFavorite,
        string? iconText,
        string? iconPath,
        int? userId)
    {
        var result = await Db.ScalarAsync(@"
            INSERT dbo.Projects (Name, Description, IsPrivate, IsFavorite, IconText, IconPath, CreatedByUserId)
            OUTPUT INSERTED.Id
            VALUES (@Name, @Description, @IsPrivate, @IsFavorite, @IconText, @IconPath, @UserId)",
            Db.Param("@Name", name),
            Db.Param("@Description", description),
            Db.Param("@IsPrivate", isPrivate ? 1 : 0),
            Db.Param("@IsFavorite", isFavorite ? 1 : 0),
            Db.Param("@IconText", string.IsNullOrWhiteSpace(iconText) ? null : iconText.Trim()),
            Db.Param("@IconPath", string.IsNullOrWhiteSpace(iconPath) ? null : iconPath.Trim()),
            Db.Param("@UserId", userId));

        return Convert.ToInt32(result);
    }

    public static Task<int> UpdateAsync(
        int id,
        string name,
        string? description,
        bool isPrivate,
        bool isFavorite,
        string? iconText,
        string? iconPath) =>
        Db.ExecuteAsync(@"
            UPDATE dbo.Projects
               SET Name = @Name,
                   Description = @Description,
                   IsPrivate = @IsPrivate,
                   IsFavorite = @IsFavorite,
                   IconText = @IconText,
                   IconPath = @IconPath,
                   UpdatedAt = SYSUTCDATETIME()
             WHERE Id = @Id",
            Db.Param("@Id", id),
            Db.Param("@Name", name),
            Db.Param("@Description", description),
            Db.Param("@IsPrivate", isPrivate ? 1 : 0),
            Db.Param("@IsFavorite", isFavorite ? 1 : 0),
            Db.Param("@IconText", string.IsNullOrWhiteSpace(iconText) ? null : iconText.Trim()),
            Db.Param("@IconPath", string.IsNullOrWhiteSpace(iconPath) ? null : iconPath.Trim()));

    public static Task<int> SetFavoriteAsync(int id, bool isFavorite) =>
        Db.ExecuteAsync(@"
            UPDATE dbo.Projects
               SET IsFavorite = @IsFavorite,
                   UpdatedAt = SYSUTCDATETIME()
             WHERE Id = @Id",
            Db.Param("@Id", id),
            Db.Param("@IsFavorite", isFavorite ? 1 : 0));

    /// <summary>Удаляет проект вместе со всеми наборами, кейсами, планами и результатами.</summary>
    public static async Task DeleteAsync(int projectId)
    {
        var iconPaths = await Db.QueryAsync(
            "SELECT IconPath FROM dbo.Projects WHERE Id = @Id",
            r => r.StrNullable("IconPath"),
            Db.Param("@Id", projectId));
        var iconPath = iconPaths.FirstOrDefault();

        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        try
        {
            await ExecuteAsync(connection, transaction, @"
                DELETE tr
                  FROM dbo.TestResults tr
                  JOIN dbo.Tests t ON t.Id = tr.TestId
                 WHERE t.TestCaseId IN (SELECT c.Id FROM dbo.TestCases c
                                          JOIN dbo.TestSuites s ON s.Id = c.SuiteId
                                         WHERE s.ProjectId = @Id)
                    OR t.TestRunId IN (SELECT r.Id FROM dbo.TestRuns r
                                         JOIN dbo.TestPlans pl ON pl.Id = r.TestPlanId
                                        WHERE pl.ProjectId = @Id);

                DELETE t
                  FROM dbo.Tests t
                 WHERE t.TestCaseId IN (SELECT c.Id FROM dbo.TestCases c
                                          JOIN dbo.TestSuites s ON s.Id = c.SuiteId
                                         WHERE s.ProjectId = @Id)
                    OR t.TestRunId IN (SELECT r.Id FROM dbo.TestRuns r
                                         JOIN dbo.TestPlans pl ON pl.Id = r.TestPlanId
                                        WHERE pl.ProjectId = @Id);

                DELETE r
                  FROM dbo.TestRuns r
                  JOIN dbo.TestPlans pl ON pl.Id = r.TestPlanId
                 WHERE pl.ProjectId = @Id;

                UPDATE child
                   SET child.ParentPlanId = NULL
                  FROM dbo.TestPlans child
                  JOIN dbo.TestPlans parent ON parent.Id = child.ParentPlanId
                 WHERE parent.ProjectId = @Id;

                DELETE FROM dbo.TestPlans WHERE ProjectId = @Id;

                DELETE cl
                  FROM dbo.TestCaseLabels cl
                  JOIN dbo.TestCases c ON c.Id = cl.TestCaseId
                  JOIN dbo.TestSuites s ON s.Id = c.SuiteId
                 WHERE s.ProjectId = @Id;

                DELETE c
                  FROM dbo.TestCases c
                  JOIN dbo.TestSuites s ON s.Id = c.SuiteId
                 WHERE s.ProjectId = @Id;

                UPDATE dbo.TestSuites SET ParentSuiteId = NULL WHERE ProjectId = @Id;

                DELETE FROM dbo.TestSuites WHERE ProjectId = @Id;

                DELETE FROM dbo.Projects WHERE Id = @Id;",
                projectId);

            await transaction.CommitAsync();
            ProjectIconStorage.Delete(iconPath);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static async Task ExecuteAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        string sql,
        int projectId)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.Parameters.Add(Db.Param("@Id", projectId));
        await command.ExecuteNonQueryAsync();
    }
}

/// <summary>Участники проекта и их роли доступа (Admin / User).</summary>
public static class ProjectMembersRepository
{
    public static Task<List<ProjectMember>> GetByProjectAsync(int projectId) =>
        Db.QueryAsync(@"
            SELECT pm.ProjectId, pm.UserId, pm.Role, pm.CreatedAt,
                   u.UserName, u.Email, u.FirstName, u.LastName
            FROM dbo.ProjectMembers pm
            JOIN dbo.Users u ON u.Id = pm.UserId
            WHERE pm.ProjectId = @ProjectId
            ORDER BY CASE pm.Role WHEN N'Admin' THEN 1 ELSE 2 END, u.UserName",
            r => new ProjectMember
            {
                ProjectId = r.Int("ProjectId"),
                UserId = r.Int("UserId"),
                Role = r.Str("Role"),
                AddedAt = r.Date("CreatedAt"),
                UserName = r.Str("UserName"),
                Email = r.Str("Email"),
                FirstName = r.StrNullable("FirstName"),
                LastName = r.StrNullable("LastName")
            },
            Db.Param("@ProjectId", projectId));

    public static async Task<string?> GetRoleAsync(int projectId, int userId) =>
        await Db.ScalarAsync(@"
            SELECT Role FROM dbo.ProjectMembers
            WHERE ProjectId = @ProjectId AND UserId = @UserId",
            Db.Param("@ProjectId", projectId),
            Db.Param("@UserId", userId)) as string;

    public static Task AddOrUpdateAsync(int projectId, int userId, string role) =>
        Db.ExecuteAsync(@"
            IF EXISTS (SELECT 1 FROM dbo.ProjectMembers
                       WHERE ProjectId = @ProjectId AND UserId = @UserId)
                UPDATE dbo.ProjectMembers
                   SET Role = @Role
                 WHERE ProjectId = @ProjectId AND UserId = @UserId;
            ELSE
                INSERT dbo.ProjectMembers (ProjectId, UserId, Role)
                VALUES (@ProjectId, @UserId, @Role);",
            Db.Param("@ProjectId", projectId),
            Db.Param("@UserId", userId),
            Db.Param("@Role", role == "Admin" ? "Admin" : "User"));

    public static Task RemoveAsync(int projectId, int userId) =>
        Db.ExecuteAsync(@"
            DELETE FROM dbo.ProjectMembers
            WHERE ProjectId = @ProjectId AND UserId = @UserId",
            Db.Param("@ProjectId", projectId),
            Db.Param("@UserId", userId));
}

public static class IntegrationsRepository
{
    public static Task<List<Integration>> GetByProjectAsync(int projectId) =>
        Db.QueryAsync(@"
            SELECT Id, ProjectId, Name, Description, ServiceUrl, CreatedAt
            FROM dbo.Integrations
            WHERE ProjectId = @ProjectId
            ORDER BY Name, Id",
            r => new Integration
            {
                Id = r.Int("Id"),
                ProjectId = r.Int("ProjectId"),
                Name = r.Str("Name"),
                Description = r.StrNullable("Description"),
                ServiceUrl = r.Str("ServiceUrl"),
                CreatedAt = r.Date("CreatedAt")
            },
            Db.Param("@ProjectId", projectId));

    public static Task InsertAsync(int projectId, string name, string? description, string serviceUrl) =>
        Db.ExecuteAsync(@"
            INSERT dbo.Integrations (ProjectId, Name, Description, ServiceUrl)
            VALUES (@ProjectId, @Name, @Description, @ServiceUrl)",
            Db.Param("@ProjectId", projectId),
            Db.Param("@Name", name),
            Db.Param("@Description", description),
            Db.Param("@ServiceUrl", serviceUrl));

    public static Task UpdateAsync(int id, string name, string? description, string serviceUrl) =>
        Db.ExecuteAsync(@"
            UPDATE dbo.Integrations
               SET Name = @Name,
                   Description = @Description,
                   ServiceUrl = @ServiceUrl
             WHERE Id = @Id",
            Db.Param("@Id", id),
            Db.Param("@Name", name),
            Db.Param("@Description", description),
            Db.Param("@ServiceUrl", serviceUrl));

    public static Task DeleteAsync(int id) =>
        Db.ExecuteAsync("DELETE FROM dbo.Integrations WHERE Id = @Id",
            Db.Param("@Id", id));
}

public static class SuitesRepository
{
    public static Task<List<TestSuite>> GetAllAsync(int? projectId = null, string? search = null) =>
        Db.QueryAsync(@"
            SELECT s.Id, s.ProjectId, s.ParentSuiteId, p.Name AS ProjectName, s.Name, s.Description,
                   s.IsArchived, s.CreatedAt,
                   (SELECT COUNT(*) FROM dbo.TestCases c WHERE c.SuiteId = s.Id AND c.IsArchived = 0) AS CaseCount
            FROM dbo.TestSuites s
            JOIN dbo.Projects p ON p.Id = s.ProjectId
            WHERE (@ProjectId IS NULL OR s.ProjectId = @ProjectId)
              AND (@Search IS NULL OR @Search = N'' OR s.Name LIKE N'%' + @Search + N'%' OR p.Name LIKE N'%' + @Search + N'%')
            ORDER BY p.Name, s.Name",
            r => new TestSuite
            {
                Id = r.Int("Id"),
                ProjectId = r.Int("ProjectId"),
                ParentSuiteId = r.Int("ParentSuiteId") == 0 ? null : r.Int("ParentSuiteId"),
                ProjectName = r.Str("ProjectName"),
                Name = r.Str("Name"),
                Description = r.StrNullable("Description"),
                IsArchived = r.Bool("IsArchived"),
                CreatedAt = r.Date("CreatedAt"),
                CaseCount = r.Int("CaseCount")
            },
            Db.Param("@ProjectId", projectId),
            Db.Param("@Search", string.IsNullOrWhiteSpace(search) ? null : search.Trim()));

    public static async Task<int> InsertAsync(int projectId, int? parentSuiteId, string name, string? description, int? userId)
    {
        var result = await Db.ScalarAsync(@"
            INSERT dbo.TestSuites (ProjectId, ParentSuiteId, Name, Description, CreatedByUserId)
            OUTPUT INSERTED.Id
            VALUES (@ProjectId, @ParentSuiteId, @Name, @Description, @UserId)",
            Db.Param("@ProjectId", projectId),
            Db.Param("@ParentSuiteId", parentSuiteId),
            Db.Param("@Name", name),
            Db.Param("@Description", description),
            Db.Param("@UserId", userId));

        return Convert.ToInt32(result);
    }

    public static Task<int> UpdateAsync(int id, int? parentSuiteId, string name, string? description) =>
        Db.ExecuteAsync(@"
            UPDATE dbo.TestSuites
               SET ParentSuiteId = @ParentSuiteId,
                   Name = @Name,
                   Description = @Description
             WHERE Id = @Id",
            Db.Param("@Id", id),
            Db.Param("@ParentSuiteId", parentSuiteId),
            Db.Param("@Name", name),
            Db.Param("@Description", description));

    /// <summary>Удаляет набор вместе со вложенными наборами, кейсами и связанными тестами.</summary>
    public static async Task DeleteAsync(int suiteId)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"
                CREATE TABLE #Tree (Id INT PRIMARY KEY);

                ;WITH Tree AS (
                    SELECT Id FROM dbo.TestSuites WHERE Id = @Id
                    UNION ALL
                    SELECT s.Id FROM dbo.TestSuites s
                    JOIN Tree t ON s.ParentSuiteId = t.Id
                )
                INSERT INTO #Tree (Id) SELECT Id FROM Tree;

                DELETE tr
                  FROM dbo.TestResults tr
                  JOIN dbo.Tests t ON t.Id = tr.TestId
                 WHERE t.TestCaseId IN (SELECT c.Id FROM dbo.TestCases c
                                         WHERE c.SuiteId IN (SELECT Id FROM #Tree));

                DELETE t
                  FROM dbo.Tests t
                 WHERE t.TestCaseId IN (SELECT c.Id FROM dbo.TestCases c
                                         WHERE c.SuiteId IN (SELECT Id FROM #Tree));

                DELETE cl
                  FROM dbo.TestCaseLabels cl
                 WHERE cl.TestCaseId IN (SELECT c.Id FROM dbo.TestCases c
                                          WHERE c.SuiteId IN (SELECT Id FROM #Tree));

                DELETE c
                  FROM dbo.TestCases c
                 WHERE c.SuiteId IN (SELECT Id FROM #Tree);

                UPDATE dbo.TestSuites SET ParentSuiteId = NULL
                 WHERE ParentSuiteId IN (SELECT Id FROM #Tree);

                DELETE FROM dbo.TestSuites WHERE Id IN (SELECT Id FROM #Tree);";
            command.Parameters.Add(Db.Param("@Id", suiteId));
            await command.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}

public static class CasesRepository
{
    public static Task<List<TestCase>> GetAllAsync(int? suiteId = null, string? search = null, string? priority = null) =>
        Db.QueryAsync(@"
            SELECT c.Id, c.SuiteId, p.Id AS ProjectId, s.Name AS SuiteName, p.Name AS ProjectName,
                   c.Title, c.Description, c.Preconditions, c.Steps, c.ExpectedResult,
                   c.Postconditions, c.Estimate,
                   c.Priority, c.IsArchived, c.CreatedAt,
                   STUFF((SELECT N', ' + l.Name
                            FROM dbo.TestCaseLabels cl
                            JOIN dbo.Labels l ON l.Id = cl.LabelId
                           WHERE cl.TestCaseId = c.Id
                             FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 2, N'') AS Labels,
                   ISNULL(STUFF((SELECT N',' + CAST(cl2.LabelId AS NVARCHAR(10))
                                   FROM dbo.TestCaseLabels cl2
                                  WHERE cl2.TestCaseId = c.Id
                                    FOR XML PATH('')), 1, 1, N''), N'') AS LabelIds,
                   ISNULL(lastRun.StatusName, N'') AS LastStatus,
                   ISNULL(lastRun.StatusColor, N'#E5E7EB') AS LastStatusColor
            FROM dbo.TestCases c
            JOIN dbo.TestSuites s ON s.Id = c.SuiteId
            JOIN dbo.Projects p ON p.Id = s.ProjectId
            OUTER APPLY (
                SELECT TOP 1 st.Name AS StatusName, st.Color AS StatusColor
                FROM dbo.Tests t
                JOIN dbo.TestRuns r ON r.Id = t.TestRunId
                JOIN dbo.Statuses st ON st.Id = t.StatusId
                WHERE t.TestCaseId = c.Id
                ORDER BY t.UpdatedAt DESC, t.Id DESC
            ) lastRun
            WHERE (@SuiteId IS NULL OR c.SuiteId = @SuiteId)
              AND (@Search IS NULL OR @Search = N'' OR c.Title LIKE N'%' + @Search + N'%' OR c.Description LIKE N'%' + @Search + N'%')
              AND (@Priority IS NULL OR @Priority = N'' OR c.Priority = @Priority)
            ORDER BY c.CreatedAt DESC, c.Id DESC",
            r => new TestCase
            {
                Id = r.Int("Id"),
                SuiteId = r.Int("SuiteId"),
                ProjectId = r.Int("ProjectId"),
                SuiteName = r.Str("SuiteName"),
                ProjectName = r.Str("ProjectName"),
                Title = r.Str("Title"),
                Description = r.StrNullable("Description"),
                Preconditions = r.StrNullable("Preconditions"),
                Steps = r.StrNullable("Steps"),
                ExpectedResult = r.StrNullable("ExpectedResult"),
                Postconditions = r.StrNullable("Postconditions"),
                Estimate = r.StrNullable("Estimate"),
                Priority = r.Str("Priority"),
                IsArchived = r.Bool("IsArchived"),
                CreatedAt = r.Date("CreatedAt"),
                Labels = r.Str("Labels"),
                LabelIds = r.Str("LabelIds"),
                LastStatus = r.Str("LastStatus"),
                LastStatusColor = r.Str("LastStatusColor")
            },
            Db.Param("@SuiteId", suiteId),
            Db.Param("@Search", string.IsNullOrWhiteSpace(search) ? null : search.Trim()),
            Db.Param("@Priority", string.IsNullOrWhiteSpace(priority) ? null : priority));

    public static async Task<int> InsertAsync(
        int suiteId,
        string title,
        string? description,
        string? preconditions,
        string? steps,
        string? expectedResult,
        string? postconditions,
        string? estimate,
        string? priority,
        IEnumerable<int> labelIds,
        int? userId)
    {
        var result = await Db.ScalarAsync(@"
            INSERT dbo.TestCases
                (SuiteId, Title, Description, Preconditions, Steps, ExpectedResult,
                 Postconditions, Estimate, Priority, CreatedByUserId)
            OUTPUT INSERTED.Id
            VALUES (@SuiteId, @Title, @Description, @Preconditions, @Steps, @ExpectedResult,
                    @Postconditions, @Estimate, @Priority, @UserId)",
            Db.Param("@SuiteId", suiteId),
            Db.Param("@Title", title),
            Db.Param("@Description", description),
            Db.Param("@Preconditions", preconditions),
            Db.Param("@Steps", steps),
            Db.Param("@ExpectedResult", expectedResult),
            Db.Param("@Postconditions", postconditions),
            Db.Param("@Estimate", estimate),
            Db.Param("@Priority", priority),
            Db.Param("@UserId", userId));

        var id = Convert.ToInt32(result);
        await ReplaceLabelsAsync(id, labelIds);
        return id;
    }

    public static async Task UpdateAsync(
        int id,
        int suiteId,
        string title,
        string? description,
        string? preconditions,
        string? steps,
        string? expectedResult,
        string? postconditions,
        string? estimate,
        string? priority,
        IEnumerable<int> labelIds)
    {
        await Db.ExecuteAsync(@"
            UPDATE dbo.TestCases
               SET SuiteId = @SuiteId,
                   Title = @Title,
                   Description = @Description,
                   Preconditions = @Preconditions,
                   Steps = @Steps,
                   ExpectedResult = @ExpectedResult,
                   Postconditions = @Postconditions,
                   Estimate = @Estimate,
                   Priority = @Priority,
                   UpdatedAt = SYSUTCDATETIME()
             WHERE Id = @Id",
            Db.Param("@Id", id),
            Db.Param("@SuiteId", suiteId),
            Db.Param("@Title", title),
            Db.Param("@Description", description),
            Db.Param("@Preconditions", preconditions),
            Db.Param("@Steps", steps),
            Db.Param("@ExpectedResult", expectedResult),
            Db.Param("@Postconditions", postconditions),
            Db.Param("@Estimate", estimate),
            Db.Param("@Priority", priority));

        await ReplaceLabelsAsync(id, labelIds);
    }

    private static async Task ReplaceLabelsAsync(int caseId, IEnumerable<int> labelIds)
    {
        await Db.ExecuteAsync("DELETE FROM dbo.TestCaseLabels WHERE TestCaseId = @CaseId",
            Db.Param("@CaseId", caseId));

        foreach (var labelId in labelIds.Distinct())
        {
            await Db.ExecuteAsync(@"
                INSERT dbo.TestCaseLabels (TestCaseId, LabelId)
                VALUES (@CaseId, @LabelId)",
                Db.Param("@CaseId", caseId),
                Db.Param("@LabelId", labelId));
        }
    }

    /// <summary>Удаляет кейс вместе со связанными тестами и результатами.</summary>
    public static async Task DeleteAsync(int caseId)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"
                DELETE tr
                  FROM dbo.TestResults tr
                  JOIN dbo.Tests t ON t.Id = tr.TestId
                 WHERE t.TestCaseId = @Id;

                DELETE FROM dbo.Tests WHERE TestCaseId = @Id;
                DELETE FROM dbo.TestCaseLabels WHERE TestCaseId = @Id;
                DELETE FROM dbo.TestCases WHERE Id = @Id;";
            command.Parameters.Add(Db.Param("@Id", caseId));
            await command.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}

public static class PlansRepository
{
    public static Task<List<TestPlan>> GetAllAsync(int? projectId = null, string? search = null, bool? onlyActive = null) =>
        Db.QueryAsync(@"
            SELECT pl.Id, pl.ProjectId, p.Name AS ProjectName, pl.Name, pl.Description,
                   pl.ParentPlanId, pl.Parameters,
                   pl.IsActive, pl.IsPublic, pl.StartDate, pl.EndDate, pl.CreatedAt,
                   ISNULL(u.UserName, N'') AS CreatorName,
                   COUNT(t.Id) AS TotalTests,
                   ISNULL(SUM(CASE WHEN st.Name = N'PASSED' THEN 1 ELSE 0 END), 0) AS PassedTests,
                   ISNULL(SUM(CASE WHEN st.Name = N'FAILED' THEN 1 ELSE 0 END), 0) AS FailedTests,
                   CASE WHEN COUNT(t.Id) = 0 THEN 0
                        ELSE CAST(ISNULL(SUM(CASE WHEN res.TestId IS NOT NULL THEN 1 ELSE 0 END), 0)
                                  * 100 / COUNT(t.Id) AS INT)
                   END AS ProgressPercent
            FROM dbo.TestPlans pl
            JOIN dbo.Projects p ON p.Id = pl.ProjectId
            LEFT JOIN dbo.Users u ON u.Id = pl.CreatedByUserId
            LEFT JOIN dbo.TestRuns r ON r.TestPlanId = pl.Id
            LEFT JOIN dbo.Tests t ON t.TestRunId = r.Id
            LEFT JOIN dbo.Statuses st ON st.Id = t.StatusId
            LEFT JOIN (SELECT DISTINCT TestId FROM dbo.TestResults) res ON res.TestId = t.Id
            WHERE (@ProjectId IS NULL OR pl.ProjectId = @ProjectId)
              AND (@Search IS NULL OR @Search = N'' OR pl.Name LIKE N'%' + @Search + N'%' OR p.Name LIKE N'%' + @Search + N'%')
              AND (@OnlyActive IS NULL OR pl.IsActive = @OnlyActive)
            GROUP BY pl.Id, pl.ProjectId, p.Name, pl.Name, pl.Description,
                     pl.ParentPlanId, pl.Parameters,
                     pl.IsActive, pl.IsPublic, pl.StartDate, pl.EndDate, pl.CreatedAt, u.UserName
            ORDER BY pl.IsActive DESC, pl.CreatedAt DESC",
            r => new TestPlan
            {
                Id = r.Int("Id"),
                ProjectId = r.Int("ProjectId"),
                ProjectName = r.Str("ProjectName"),
                Name = r.Str("Name"),
                Description = r.StrNullable("Description"),
                ParentPlanId = r.Int("ParentPlanId") == 0 ? null : r.Int("ParentPlanId"),
                Parameters = r.StrNullable("Parameters"),
                IsActive = r.Bool("IsActive"),
                IsPublic = r.Bool("IsPublic"),
                StartDate = r.DateNullable("StartDate"),
                EndDate = r.DateNullable("EndDate"),
                CreatedAt = r.Date("CreatedAt"),
                CreatorName = r.Str("CreatorName"),
                TotalTests = r.Int("TotalTests"),
                PassedTests = r.Int("PassedTests"),
                FailedTests = r.Int("FailedTests"),
                ProgressPercent = r.Int("ProgressPercent")
            },
            Db.Param("@ProjectId", projectId),
            Db.Param("@Search", string.IsNullOrWhiteSpace(search) ? null : search.Trim()),
            Db.Param("@OnlyActive", onlyActive.HasValue ? (object)(onlyActive.Value ? 1 : 0) : null));

    public static async Task<List<int>> GetCaseIdsAsync(int planId)
    {
        var ids = new List<int>();

        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT DISTINCT t.TestCaseId
            FROM dbo.Tests t
            JOIN dbo.TestRuns r ON r.Id = t.TestRunId
            WHERE r.TestPlanId = @PlanId";
        command.Parameters.Add(Db.Param("@PlanId", planId));

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            ids.Add(reader.GetInt32(0));

        return ids;
    }

    public static async Task<int> InsertAsync(
        int projectId,
        string name,
        string? description,
        int? parentPlanId,
        string? parameters,
        DateTime? startDate,
        DateTime? endDate,
        IReadOnlyCollection<int> caseIds,
        int? userId)
    {
        var result = await Db.ScalarAsync(@"
            INSERT dbo.TestPlans
                (ProjectId, Name, Description, ParentPlanId, Parameters,
                 StartDate, EndDate, IsActive, IsPublic, CreatedByUserId)
            OUTPUT INSERTED.Id
            VALUES (@ProjectId, @Name, @Description, @ParentPlanId, @Parameters,
                    @StartDate, @EndDate, 1, 0, @UserId)",
            Db.Param("@ProjectId", projectId),
            Db.Param("@Name", name),
            Db.Param("@Description", description),
            Db.Param("@ParentPlanId", parentPlanId),
            Db.Param("@Parameters", parameters),
            Db.Param("@StartDate", startDate?.Date),
            Db.Param("@EndDate", endDate?.Date),
            Db.Param("@UserId", userId));

        var planId = Convert.ToInt32(result);
        var runId = await EnsureRunAsync(planId, userId);
        await SyncTestsAsync(runId, caseIds, userId);
        return planId;
    }

    public static async Task UpdateAsync(
        int planId,
        string name,
        string? description,
        int? parentPlanId,
        string? parameters,
        DateTime? startDate,
        DateTime? endDate,
        IReadOnlyCollection<int> caseIds,
        int? userId)
    {
        await Db.ExecuteAsync(@"
            UPDATE dbo.TestPlans
               SET Name = @Name,
                   Description = @Description,
                   ParentPlanId = @ParentPlanId,
                   Parameters = @Parameters,
                   StartDate = @StartDate,
                   EndDate = @EndDate
             WHERE Id = @Id",
            Db.Param("@Id", planId),
            Db.Param("@Name", name),
            Db.Param("@Description", description),
            Db.Param("@ParentPlanId", parentPlanId),
            Db.Param("@Parameters", parameters),
            Db.Param("@StartDate", startDate?.Date),
            Db.Param("@EndDate", endDate?.Date));

        var runId = await EnsureRunAsync(planId, userId);
        await SyncTestsAsync(runId, caseIds, userId);
    }

    private static async Task<int> EnsureRunAsync(int planId, int? userId)
    {
        var existing = await Db.ScalarAsync(
            "SELECT TOP 1 Id FROM dbo.TestRuns WHERE TestPlanId = @PlanId ORDER BY Id",
            Db.Param("@PlanId", planId));

        if (existing is not null && existing != DBNull.Value)
            return Convert.ToInt32(existing);

        var created = await Db.ScalarAsync(@"
            INSERT dbo.TestRuns (TestPlanId, Name, Version, StartedAt, CreatedByUserId)
            OUTPUT INSERTED.Id
            VALUES (@PlanId, N'Прогон 1', N'1.0', SYSUTCDATETIME(), @UserId)",
            Db.Param("@PlanId", planId),
            Db.Param("@UserId", userId));

        return Convert.ToInt32(created);
    }

    private static async Task SyncTestsAsync(int runId, IReadOnlyCollection<int> caseIds, int? userId)
    {
        var existing = new HashSet<int>();
        await using (var connection = Db.CreateConnection())
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT TestCaseId FROM dbo.Tests WHERE TestRunId = @RunId";
            command.Parameters.Add(Db.Param("@RunId", runId));
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                existing.Add(reader.GetInt32(0));
        }

        var statusId = Convert.ToInt32(await Db.ScalarAsync(
            "SELECT TOP 1 Id FROM dbo.Statuses WHERE Name = N'UNTESTED'"));

        foreach (var caseId in caseIds.Distinct())
        {
            if (existing.Contains(caseId))
                continue;

            await Db.ExecuteAsync(@"
                INSERT dbo.Tests (TestRunId, TestCaseId, StatusId, AssignedToUserId, UpdatedAt)
                VALUES (@RunId, @CaseId, @StatusId, @UserId, SYSUTCDATETIME())",
                Db.Param("@RunId", runId),
                Db.Param("@CaseId", caseId),
                Db.Param("@StatusId", statusId),
                Db.Param("@UserId", userId));
        }

        foreach (var caseId in existing.Except(caseIds.Distinct()))
        {
            await Db.ExecuteAsync(
                "DELETE FROM dbo.Tests WHERE TestRunId = @RunId AND TestCaseId = @CaseId",
                Db.Param("@RunId", runId),
                Db.Param("@CaseId", caseId));
        }
    }

    /// <summary>Удаляет план вместе с прогонами, тестами и результатами.</summary>
    public static async Task DeleteAsync(int planId)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"
                DELETE tr
                  FROM dbo.TestResults tr
                  JOIN dbo.Tests t ON t.Id = tr.TestId
                 WHERE t.TestRunId IN (SELECT Id FROM dbo.TestRuns WHERE TestPlanId = @Id);

                DELETE FROM dbo.Tests
                 WHERE TestRunId IN (SELECT Id FROM dbo.TestRuns WHERE TestPlanId = @Id);

                DELETE FROM dbo.TestRuns WHERE TestPlanId = @Id;

                UPDATE dbo.TestPlans SET ParentPlanId = NULL WHERE ParentPlanId = @Id;
                DELETE FROM dbo.TestPlans WHERE Id = @Id;";
            command.Parameters.Add(Db.Param("@Id", planId));
            await command.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}

public static class UsersRepository
{
    public static Task<List<TestUser>> GetAllAsync() =>
        Db.QueryAsync(@"
            SELECT Id, UserName, Email, FirstName, LastName, Role, IsActive, CreatedAt
            FROM dbo.Users
            ORDER BY CASE Role WHEN N'Admin' THEN 1 WHEN N'TeamLeader' THEN 2 ELSE 3 END, UserName",
            r => new TestUser
            {
                Id = r.Int("Id"),
                UserName = r.Str("UserName"),
                Email = r.Str("Email"),
                FirstName = r.StrNullable("FirstName"),
                LastName = r.StrNullable("LastName"),
                Role = r.Str("Role"),
                IsActive = r.Bool("IsActive"),
                CreatedAt = r.Date("CreatedAt")
            });

    public static async Task<TestUser?> AuthenticateAsync(string userName, string password)
    {
        var rows = await Db.QueryAsync(@"
            SELECT Id, UserName, Email, FirstName, LastName, Role, IsActive, CreatedAt, PasswordHash
            FROM dbo.Users
            WHERE UserName = @UserName",
            r => new
            {
                User = new TestUser
                {
                    Id = r.Int("Id"),
                    UserName = r.Str("UserName"),
                    Email = r.Str("Email"),
                    FirstName = r.StrNullable("FirstName"),
                    LastName = r.StrNullable("LastName"),
                    Role = r.Str("Role"),
                    IsActive = r.Bool("IsActive"),
                    CreatedAt = r.Date("CreatedAt")
                },
                Hash = r.StrNullable("PasswordHash")
            },
            Db.Param("@UserName", userName));

        var row = rows.FirstOrDefault();
        if (row is null || !row.User.IsActive || string.IsNullOrWhiteSpace(row.Hash))
            return null;

        return PasswordHasher.Verify(password, row.Hash) ? row.User : null;
    }

    public static async Task<bool> UserNameExistsAsync(string userName, int? excludeId = null)
    {
        var result = await Db.ScalarAsync(@"
            SELECT COUNT(*) FROM dbo.Users
             WHERE UserName = @UserName
               AND (@ExcludeId IS NULL OR Id <> @ExcludeId)",
            Db.Param("@UserName", userName),
            Db.Param("@ExcludeId", excludeId));

        return Convert.ToInt32(result) > 0;
    }

    public static async Task<int> InsertAsync(
        string userName,
        string email,
        string? firstName,
        string? lastName,
        string? passwordHash,
        bool isActive,
        bool isAdmin)
    {
        var result = await Db.ScalarAsync(@"
            INSERT dbo.Users (UserName, Email, FirstName, LastName, Role, IsActive, PasswordHash)
            OUTPUT INSERTED.Id
            VALUES (@UserName, @Email, @FirstName, @LastName, @Role, @IsActive, @PasswordHash)",
            Db.Param("@UserName", userName),
            Db.Param("@Email", email),
            Db.Param("@FirstName", firstName),
            Db.Param("@LastName", lastName),
            Db.Param("@Role", isAdmin ? "Admin" : "Engineer"),
            Db.Param("@IsActive", isActive ? 1 : 0),
            Db.Param("@PasswordHash", passwordHash));

        return Convert.ToInt32(result);
    }

    public static Task<int> UpdateAsync(
        int id,
        string userName,
        string email,
        string? firstName,
        string? lastName,
        string? passwordHash,
        bool isActive,
        bool isAdmin) =>
        Db.ExecuteAsync(@"
            UPDATE dbo.Users
               SET UserName = @UserName,
                   Email = @Email,
                   FirstName = @FirstName,
                   LastName = @LastName,
                   Role = @Role,
                   IsActive = @IsActive,
                   PasswordHash = COALESCE(@PasswordHash, PasswordHash)
             WHERE Id = @Id",
            Db.Param("@Id", id),
            Db.Param("@UserName", userName),
            Db.Param("@Email", email),
            Db.Param("@FirstName", firstName),
            Db.Param("@LastName", lastName),
            Db.Param("@Role", isAdmin ? "Admin" : "Engineer"),
            Db.Param("@IsActive", isActive ? 1 : 0),
            Db.Param("@PasswordHash", passwordHash));

    public static Task<int> DeleteAsync(int id) =>
        Db.ExecuteAsync("DELETE FROM dbo.Users WHERE Id = @Id", Db.Param("@Id", id));
}

public static class StatusesRepository
{
    public static Task<List<TestStatus>> GetAllAsync() =>
        Db.QueryAsync(@"SELECT Id, Name, Color, SortOrder FROM dbo.Statuses ORDER BY SortOrder",
            r => new TestStatus
            {
                Id = r.Int("Id"),
                Name = r.Str("Name"),
                Color = r.Str("Color"),
                SortOrder = r.Int("SortOrder")
            });
}

public static class LabelsRepository
{
    public static Task<List<Label>> GetAllAsync() =>
        Db.QueryAsync(@"SELECT Id, Name, Color FROM dbo.Labels ORDER BY Name",
            r => new Label
            {
                Id = r.Int("Id"),
                Name = r.Str("Name"),
                Color = r.Str("Color")
            });
}

public static class NotificationsRepository
{
    public static Task<List<NotificationItem>> GetAllAsync() =>
        Db.QueryAsync(@"
            SELECT n.Id, n.Message, n.CreatedAt,
                   ISNULL(i.UserName, N'Система') AS InitiatorName
            FROM dbo.Notifications n
            LEFT JOIN dbo.Users i ON i.Id = n.InitiatorUserId
            ORDER BY n.CreatedAt DESC",
            r => new NotificationItem
            {
                Id = r.Int("Id"),
                Message = r.Str("Message"),
                CreatedAt = r.Date("CreatedAt"),
                InitiatorName = r.Str("InitiatorName")
            });

    public static async Task<int> InsertAsync(string message, int? initiatorUserId)
    {
        var result = await Db.ScalarAsync(@"
            INSERT dbo.Notifications (UserId, InitiatorUserId, Message)
            OUTPUT INSERTED.Id
            VALUES (NULL, @InitiatorUserId, @Message)",
            Db.Param("@InitiatorUserId", initiatorUserId),
            Db.Param("@Message", message));

        return Convert.ToInt32(result);
    }

    public static Task<int> DeleteAsync(int id) =>
        Db.ExecuteAsync("DELETE FROM dbo.Notifications WHERE Id = @Id",
            Db.Param("@Id", id));
}

public static class StepsRepository
{
    public static Task<List<TestCaseStep>> GetByCaseAsync(int caseId) =>
        Db.QueryAsync(@"
            SELECT Id, TestCaseId, SortOrder, Title, Scenario, ExpectedResult, AttachmentName, AttachmentPath
            FROM dbo.TestCaseSteps
            WHERE TestCaseId = @CaseId
            ORDER BY SortOrder, Id",
            r => new TestCaseStep
            {
                Id = r.Int("Id"),
                TestCaseId = r.Int("TestCaseId"),
                SortOrder = r.Int("SortOrder"),
                Title = r.StrNullable("Title"),
                Scenario = r.StrNullable("Scenario"),
                ExpectedResult = r.StrNullable("ExpectedResult"),
                AttachmentName = r.StrNullable("AttachmentName"),
                AttachmentPath = r.StrNullable("AttachmentPath")
            },
            Db.Param("@CaseId", caseId));

    public static async Task ReplaceAsync(int caseId, IReadOnlyCollection<TestCaseStep> steps)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        try
        {
            await using (var delete = connection.CreateCommand())
            {
                delete.Transaction = transaction;
                delete.CommandText = "DELETE FROM dbo.TestCaseSteps WHERE TestCaseId = @CaseId";
                delete.Parameters.Add(Db.Param("@CaseId", caseId));
                await delete.ExecuteNonQueryAsync();
            }

            var order = 0;
            foreach (var step in steps)
            {
                await using var insert = connection.CreateCommand();
                insert.Transaction = transaction;
                insert.CommandText = @"
                    INSERT dbo.TestCaseSteps
                        (TestCaseId, SortOrder, Title, Scenario, ExpectedResult, AttachmentName, AttachmentPath)
                    VALUES (@CaseId, @Order, @Title, @Scenario, @ExpectedResult, @AttachmentName, @AttachmentPath)";
                insert.Parameters.Add(Db.Param("@CaseId", caseId));
                insert.Parameters.Add(Db.Param("@Order", order++));
                insert.Parameters.Add(Db.Param("@Title", string.IsNullOrWhiteSpace(step.Title) ? null : step.Title.Trim()));
                insert.Parameters.Add(Db.Param("@Scenario", string.IsNullOrWhiteSpace(step.Scenario) ? null : step.Scenario.Trim()));
                insert.Parameters.Add(Db.Param("@ExpectedResult", string.IsNullOrWhiteSpace(step.ExpectedResult) ? null : step.ExpectedResult.Trim()));
                insert.Parameters.Add(Db.Param("@AttachmentName", string.IsNullOrWhiteSpace(step.AttachmentName) ? null : step.AttachmentName.Trim()));
                insert.Parameters.Add(Db.Param("@AttachmentPath", string.IsNullOrWhiteSpace(step.AttachmentPath) ? null : step.AttachmentPath.Trim()));
                await insert.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}

public static class TestRunsRepository
{
    public static Task<List<TestRunInfo>> GetByPlanAsync(int planId) =>
        Db.QueryAsync(@"
            SELECT Id, TestPlanId, Name, Version
            FROM dbo.TestRuns
            WHERE TestPlanId = @PlanId
            ORDER BY Id",
            r => new TestRunInfo
            {
                Id = r.Int("Id"),
                TestPlanId = r.Int("TestPlanId"),
                Name = r.Str("Name"),
                Version = r.StrNullable("Version")
            },
            Db.Param("@PlanId", planId));
}

public static class TestsRepository
{
    public static Task<List<PlanTestItem>> GetByPlanAsync(int planId) =>
        Db.QueryAsync(@"
            SELECT t.Id AS TestId, t.TestRunId, t.TestCaseId,
                   c.Title AS CaseTitle, c.Description AS CaseDescription,
                   c.Preconditions, c.Postconditions, c.Steps, c.ExpectedResult,
                   t.StatusId, st.Name AS StatusName, st.Color AS StatusColor,
                   t.AssignedToUserId,
                   r.Name AS RunName, t.Comment, t.UpdatedAt
            FROM dbo.Tests t
            JOIN dbo.TestRuns r ON r.Id = t.TestRunId
            JOIN dbo.TestCases c ON c.Id = t.TestCaseId
            JOIN dbo.Statuses st ON st.Id = t.StatusId
            WHERE r.TestPlanId = @PlanId
            ORDER BY c.Title",
            r => new PlanTestItem
            {
                TestId = r.Int("TestId"),
                TestRunId = r.Int("TestRunId"),
                TestCaseId = r.Int("TestCaseId"),
                CaseTitle = r.Str("CaseTitle"),
                CaseDescription = r.StrNullable("CaseDescription"),
                Preconditions = r.StrNullable("Preconditions"),
                Postconditions = r.StrNullable("Postconditions"),
                Steps = r.StrNullable("Steps"),
                ExpectedResult = r.StrNullable("ExpectedResult"),
                StatusId = r.Int("StatusId"),
                StatusName = r.Str("StatusName"),
                StatusColor = r.Str("StatusColor"),
                AssignedToUserId = r.Int("AssignedToUserId") == 0 ? null : r.Int("AssignedToUserId"),
                RunName = r.Str("RunName"),
                Comment = r.StrNullable("Comment"),
                UpdatedAt = r.DateNullable("UpdatedAt")
            },
            Db.Param("@PlanId", planId));
}

public static class TestResultsRepository
{
    public static async Task SaveAsync(
        int testId,
        int statusId,
        string? comment,
        string? stepResultsJson,
        int? userId,
        int? assignedToUserId)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        try
        {
            await using (var update = connection.CreateCommand())
            {
                update.Transaction = transaction;
                update.CommandText = @"
                    UPDATE dbo.Tests
                       SET StatusId = @StatusId,
                           Comment = @Comment,
                           AssignedToUserId = @AssignedTo,
                           UpdatedAt = SYSUTCDATETIME()
                     WHERE Id = @TestId";
                update.Parameters.Add(Db.Param("@TestId", testId));
                update.Parameters.Add(Db.Param("@StatusId", statusId));
                update.Parameters.Add(Db.Param("@Comment", string.IsNullOrWhiteSpace(comment) ? null : comment.Trim()));
                update.Parameters.Add(Db.Param("@AssignedTo", assignedToUserId));
                await update.ExecuteNonQueryAsync();
            }

            await using (var insert = connection.CreateCommand())
            {
                insert.Transaction = transaction;
                insert.CommandText = @"
                    INSERT dbo.TestResults (TestId, StatusId, Comment, StepResults, CreatedByUserId)
                    VALUES (@TestId, @StatusId, @Comment, @StepResults, @UserId)";
                insert.Parameters.Add(Db.Param("@TestId", testId));
                insert.Parameters.Add(Db.Param("@StatusId", statusId));
                insert.Parameters.Add(Db.Param("@Comment", string.IsNullOrWhiteSpace(comment) ? null : comment.Trim()));
                insert.Parameters.Add(Db.Param("@StepResults", stepResultsJson));
                insert.Parameters.Add(Db.Param("@UserId", userId));
                await insert.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public static async Task<string?> GetLatestStepResultsAsync(int testId)
    {
        var value = await Db.ScalarAsync(
            "SELECT TOP 1 StepResults FROM dbo.TestResults WHERE TestId = @TestId ORDER BY Id DESC",
            Db.Param("@TestId", testId));

        return value is null || value == DBNull.Value ? null : Convert.ToString(value);
    }
}

public static class CustomAttributesRepository
{
    public static Task<List<CustomAttribute>> GetAsync(string entityType, int entityId) =>
        Db.QueryAsync(@"
            SELECT Id, EntityType, EntityId, [Name], [Value], SortOrder
            FROM dbo.CustomAttributes
            WHERE EntityType = @EntityType AND EntityId = @EntityId
            ORDER BY SortOrder, Id",
            r => new CustomAttribute
            {
                Id = r.Int("Id"),
                EntityType = r.Str("EntityType"),
                EntityId = r.Int("EntityId"),
                Name = r.Str("Name"),
                Value = r.StrNullable("Value"),
                SortOrder = r.Int("SortOrder")
            },
            Db.Param("@EntityType", entityType),
            Db.Param("@EntityId", entityId));

    /// <summary>Полностью заменяет набор пользовательских атрибутов сущности.</summary>
    public static async Task SaveAsync(
        string entityType,
        int entityId,
        IReadOnlyList<CustomAttribute> attributes)
    {
        await using var connection = Db.CreateConnection();
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        try
        {
            await using (var delete = connection.CreateCommand())
            {
                delete.Transaction = transaction;
                delete.CommandText =
                    "DELETE FROM dbo.CustomAttributes WHERE EntityType = @EntityType AND EntityId = @EntityId";
                delete.Parameters.Add(Db.Param("@EntityType", entityType));
                delete.Parameters.Add(Db.Param("@EntityId", entityId));
                await delete.ExecuteNonQueryAsync();
            }

            var order = 0;
            foreach (var attribute in attributes)
            {
                await using var insert = connection.CreateCommand();
                insert.Transaction = transaction;
                insert.CommandText = @"
                    INSERT dbo.CustomAttributes (EntityType, EntityId, [Name], [Value], SortOrder)
                    VALUES (@EntityType, @EntityId, @Name, @Value, @SortOrder)";
                insert.Parameters.Add(Db.Param("@EntityType", entityType));
                insert.Parameters.Add(Db.Param("@EntityId", entityId));
                insert.Parameters.Add(Db.Param("@Name", attribute.Name));
                insert.Parameters.Add(Db.Param("@Value", attribute.Value));
                insert.Parameters.Add(Db.Param("@SortOrder", order++));
                await insert.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}

public static class AttachmentsRepository
{
    private const string SelectSql = @"
        SELECT Id, EntityType, EntityId, FileName, StoredPath, FileSize, CreatedByUserId, CreatedAt
        FROM dbo.Attachments";

    public static Task<List<Attachment>> GetAsync(string entityType, int entityId) =>
        Db.QueryAsync(SelectSql + @"
            WHERE EntityType = @EntityType AND EntityId = @EntityId
            ORDER BY CreatedAt, Id",
            Map,
            Db.Param("@EntityType", entityType),
            Db.Param("@EntityId", entityId));

    public static async Task<Attachment> InsertAsync(
        string entityType,
        int entityId,
        string sourcePath,
        int? userId)
    {
        var stored = AttachmentStorage.CopyToStorage(entityType, entityId, sourcePath);

        try
        {
            var id = Convert.ToInt32(await Db.ScalarAsync(@"
                INSERT dbo.Attachments (EntityType, EntityId, FileName, StoredPath, FileSize, CreatedByUserId)
                VALUES (@EntityType, @EntityId, @FileName, @StoredPath, @FileSize, @UserId);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                Db.Param("@EntityType", entityType),
                Db.Param("@EntityId", entityId),
                Db.Param("@FileName", stored.FileName),
                Db.Param("@StoredPath", stored.RelativePath),
                Db.Param("@FileSize", stored.FileSize),
                Db.Param("@UserId", userId)));

            return new Attachment
            {
                Id = id,
                EntityType = entityType,
                EntityId = entityId,
                FileName = stored.FileName,
                StoredPath = stored.RelativePath,
                FileSize = stored.FileSize,
                CreatedByUserId = userId,
                CreatedAt = DateTime.Now
            };
        }
        catch
        {
            AttachmentStorage.Delete(stored.RelativePath);
            throw;
        }
    }

    public static async Task DeleteAsync(int attachmentId)
    {
        var rows = await Db.QueryAsync(SelectSql + " WHERE Id = @Id",
            Map,
            Db.Param("@Id", attachmentId));

        var attachment = rows.FirstOrDefault();
        if (attachment is null)
            return;

        await Db.ExecuteAsync("DELETE FROM dbo.Attachments WHERE Id = @Id",
            Db.Param("@Id", attachmentId));

        AttachmentStorage.Delete(attachment.StoredPath);
    }

    public static async Task DeleteByEntityAsync(string entityType, int entityId)
    {
        var attachments = await GetAsync(entityType, entityId);

        await Db.ExecuteAsync(
            "DELETE FROM dbo.Attachments WHERE EntityType = @EntityType AND EntityId = @EntityId",
            Db.Param("@EntityType", entityType),
            Db.Param("@EntityId", entityId));

        foreach (var attachment in attachments)
            AttachmentStorage.Delete(attachment.StoredPath);
    }

    private static Attachment Map(SqlDataReader r) => new()
    {
        Id = r.Int("Id"),
        EntityType = r.Str("EntityType"),
        EntityId = r.Int("EntityId"),
        FileName = r.Str("FileName"),
        StoredPath = r.Str("StoredPath"),
        FileSize = r.Long("FileSize"),
        CreatedByUserId = r.IntNullable("CreatedByUserId"),
        CreatedAt = r.Date("CreatedAt")
    };
}
