using System.Data;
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
    /// EnsureCreated ei lisa olemasolevasse andmebaasi uusi veerge,
    /// seega lisame hiljem juurde tulnud veerud käsitsi.
    /// </summary>
    private void EnsureSchemaUpToDate()
    {
        var connection = _context.Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;
        if (openedHere) connection.Open();
        try
        {
            using var check = connection.CreateCommand();
            check.CommandText = "PRAGMA table_info('Tasks')";
            using var reader = check.ExecuteReader();
            var hasColumn = false;
            while (reader.Read())
            {
                if (reader.GetString(1) == "AssignedMemberId")
                {
                    hasColumn = true;
                    break;
                }
            }

            if (!hasColumn)
            {
                using var alter = connection.CreateCommand();
                alter.CommandText = "ALTER TABLE \"Tasks\" ADD COLUMN \"AssignedMemberId\" TEXT NULL";
                alter.ExecuteNonQuery();
            }
        }
        finally
        {
            if (openedHere) connection.Close();
        }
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