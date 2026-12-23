using System.Data;
using System.Data.Common;
using FairTask.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace FairTask.Core.Data;

/// <summary>
/// Laeb ja salvestab kogu rühmade oleku. Andma maht on väike, seega
/// kirjutame salvestamisel kõik read üle tervikuna — see tagab
/// kasutajaliidese andmete ja andmebaasi kooskonna ilma
/// keeruka muudatuste jälgimiseta.
/// </summary>
public sealed class FairTaskRepository : IDisposable
{
    private readonly FairTaskDbContext _context;

    public FairTaskRepository(string? databasePath = null)
    {
        var path = databasePath ?? Path.Combine(AppContext.BaseDirectory, "fairtask.db");
        var options = new DbContextOptionsBuilder<FairTaskDbContext>()
            .UseSqlite($"Data Source={path}")
            .Options;
        _context = new FairTaskDbContext(options);
        _context.Database.EnsureCreated();
        EnsureSchemaUpToDate();
    }

    /// <summary>
    /// EnsureCreated ei lisa olemasolevasse andmebaasi uusi tabeleid
    /// ega veerge, seega loome/viime hiljem juurde tulnud osad käsitsi.
    /// </summary>
    private void EnsureSchemaUpToDate()
    {
        var connection = _context.Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;
        if (openedHere) connection.Open();
        try
        {
            EnsureTasksAssignedMemberColumn(connection);
            EnsureTasksIsDraftColumn(connection);
            EnsureSettingsTable(connection);
        }
        finally
        {
            if (openedHere) connection.Close();
        }
    }

    private static void EnsureTasksAssignedMemberColumn(DbConnection connection)
    {
        if (TasksColumnExists(connection, "AssignedMemberId")) return;

        using var alter = connection.CreateCommand();
        alter.CommandText = "ALTER TABLE \"Tasks\" ADD COLUMN \"AssignedMemberId\" TEXT NULL";
        alter.ExecuteNonQuery();
    }

    private static void EnsureTasksIsDraftColumn(DbConnection connection)
    {
        if (TasksColumnExists(connection, "IsDraft")) return;

        using var alter = connection.CreateCommand();
        alter.CommandText = "ALTER TABLE \"Tasks\" ADD COLUMN \"IsDraft\" INTEGER NOT NULL DEFAULT 0";
        alter.ExecuteNonQuery();
    }

    private static bool TasksColumnExists(DbConnection connection, string columnName)
    {
        using var check = connection.CreateCommand();
        check.CommandText = "PRAGMA table_info('Tasks')";
        using var reader = check.ExecuteReader();
        while (reader.Read())
        {
            if (reader.GetString(1) == columnName) return true;
        }
        return false;
    }

    private static void EnsureSettingsTable(DbConnection connection)
    {
        using var check = connection.CreateCommand();
        check.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Settings'";
        var exists = Convert.ToInt64(check.ExecuteScalar()) > 0;
        if (exists) return;

        using var create = connection.CreateCommand();
        create.CommandText = """
            CREATE TABLE "Settings" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_Settings" PRIMARY KEY,
                "GeminiApiKey" TEXT NOT NULL,
                "DefaultDarkTheme" INTEGER NOT NULL DEFAULT 0
            )
            """;
        create.ExecuteNonQuery();
    }

    /// <summary>
    /// Laeb rakenduse seadistused. Kui tabel on tühi, tagastame
    /// vaikeväärtustega eksemplari, mis salvestatakse esimesel
    /// SaveSettings kutsumisel.
    /// </summary>
    public UserSettings LoadSettings() => _context.Settings.FirstOrDefault() ?? new UserSettings();

    /// <summary>
    /// Salvestab seadistused: uuendame olemasolevat rida või lisame
    /// uue. Meetod talub ka olukorda, kus instants on EF trackingust
    /// lahkunud (nt pärast SaveAll Clear-kutsumist).
    /// </summary>
    public void SaveSettings(UserSettings settings)
    {
        var existing = _context.Settings.FirstOrDefault(s => s.Id == settings.Id);
        if (existing is not null)
        {
            existing.GeminiApiKey = settings.GeminiApiKey;
            existing.DefaultDarkTheme = settings.DefaultDarkTheme;
        }
        else
        {
            _context.Settings.Add(settings);
        }
        _context.SaveChanges();
    }

    /// <summary>
    /// Laeb kõik rühmad koos liikmete, ülesannetega ja peakirjeldusega.
    /// </summary>
    public IReadOnlyList<ProjectGroup> LoadGroups()
    {
        _context.ChangeTracker.Clear();
        _context.Groups
            .Include(g => g.Members)
            .Include(g => g.Tasks)
            .Include(g => g.ParentTask)
            .Load();
        return _context.Groups.Local.ToList();
    }

    /// <summary>
    /// Salvestab praeguse liidese oleku: eemaldab kõigepealt kõik read
    /// ja kirjutab seejärel andmebaasi praegused andmed.
    /// </summary>
    public void SaveAll(IReadOnlyList<ProjectGroup> groups)
    {
        _context.ChangeTracker.Clear();
        _context.Members.ExecuteDelete();
        _context.Tasks.ExecuteDelete();
        _context.ParentTasks.ExecuteDelete();
        _context.Groups.ExecuteDelete();
        _context.Groups.AddRange(groups);
        _context.SaveChanges();
    }

    public void Dispose() => _context.Dispose();
}