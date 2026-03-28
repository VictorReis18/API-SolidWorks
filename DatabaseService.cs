using System.Data;
using Dapper;
using Microsoft.Data.Sqlite;
using SWAssemblyManager.Models;

namespace SWAssemblyManager.Services;

public class DatabaseService
{
    private readonly string _connectionString;

    public DatabaseService()
    {
        // Cria o banco de dados na pasta AppData do usuário
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var appFolder = Path.Combine(appData, "SWAssemblyManager");
        Directory.CreateDirectory(appFolder);
        
        var dbPath = Path.Combine(appFolder, "assemblies.db");
        _connectionString = $"Data Source={dbPath}";
        
        InitDb();
    }

    private void InitDb()
    {
        using var conn = new SqliteConnection(_connectionString);
        
        // Cria as tabelas caso seja a primeira vez abrindo o programa
        conn.Execute(@"
            CREATE TABLE IF NOT EXISTS Assemblies (
                Id                 INTEGER PRIMARY KEY AUTOINCREMENT,
                Name               TEXT    NOT NULL,
                FilePath           TEXT    NOT NULL,
                LoadedAt           TEXT    NOT NULL,
                TotalParts         INTEGER NOT NULL,
                TotalSubAssemblies INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Components (
                Id            INTEGER PRIMARY KEY AUTOINCREMENT,
                AssemblyId    INTEGER NOT NULL REFERENCES Assemblies(Id) ON DELETE CASCADE,
                ParentId      INTEGER          REFERENCES Components(Id) ON DELETE CASCADE,
                Name          TEXT    NOT NULL,
                InstanceName  TEXT    NOT NULL,
                FilePath      TEXT,
                Type          INTEGER NOT NULL,
                Level         INTEGER NOT NULL,
                Configuration TEXT,
                IsSuppressed  INTEGER NOT NULL DEFAULT 0
            );
        ");

        // Adiciona a coluna silenciosamente caso o banco antigo já exista
        try { conn.Execute("ALTER TABLE Components ADD COLUMN IsSheetMetal INTEGER NOT NULL DEFAULT 0;"); } catch { }
        try { conn.Execute("ALTER TABLE Components ADD COLUMN Mass REAL NOT NULL DEFAULT 0.0;"); } catch { }
        try { conn.Execute("ALTER TABLE Components ADD COLUMN Material TEXT NOT NULL DEFAULT '';"); } catch { }
        try { conn.Execute("ALTER TABLE Components ADD COLUMN Description TEXT NOT NULL DEFAULT '';"); } catch { }
    }

    public void SaveAssembly(AssemblyRecord assembly)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var tx = conn.BeginTransaction();

        try
        {
            // Deleta a montagem se ela já existir (evita duplicatas ao re-ler)
            conn.Execute("DELETE FROM Assemblies WHERE FilePath = @FilePath", new { assembly.FilePath }, tx);

            var asmSql = @"INSERT INTO Assemblies (Name, FilePath, LoadedAt, TotalParts, TotalSubAssemblies) 
                           VALUES (@Name, @FilePath, @LoadedAt, @TotalParts, @TotalSubAssemblies);
                           SELECT last_insert_rowid();";
            
            assembly.Id = conn.QuerySingle<int>(asmSql, assembly, tx);
            SaveComponents(conn, tx, assembly.Id, null, assembly.Components);

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private void SaveComponents(SqliteConnection conn, SqliteTransaction tx, int assemblyId, int? parentId, List<ComponentRecord> components)
    {
        var compSql = @"INSERT INTO Components (AssemblyId, ParentId, Name, InstanceName, FilePath, Type, Level, Configuration, IsSuppressed, IsSheetMetal, Mass, Material, Description)
                        VALUES (@AssemblyId, @ParentId, @Name, @InstanceName, @FilePath, @Type, @Level, @Configuration, @IsSuppressed, @IsSheetMetal, @Mass, @Material, @Description);
                        SELECT last_insert_rowid();";

        foreach (var comp in components)
        {
            comp.AssemblyId = assemblyId;
            comp.ParentId = parentId;
            comp.Id = conn.QuerySingle<int>(compSql, comp, tx);

            // Se tiver sub-componentes, salva recursivamente linkando o ParentId
            if (comp.Children.Count > 0)
                SaveComponents(conn, tx, assemblyId, comp.Id, comp.Children);
        }
    }

    public void DeleteAssembly(int assemblyId)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Execute("DELETE FROM Components WHERE AssemblyId = @Id", new { Id = assemblyId });
        conn.Execute("DELETE FROM Assemblies WHERE Id = @Id", new { Id = assemblyId });
    }

    public List<AssemblyRecord> GetAllAssemblies()
    {
        using var conn = new SqliteConnection(_connectionString);
        return conn.Query<AssemblyRecord>("SELECT * FROM Assemblies ORDER BY LoadedAt DESC").ToList();
    }

    public AssemblyRecord? GetAssemblyWithComponents(int assemblyId)
    {
        using var conn = new SqliteConnection(_connectionString);
        
        // Busca a montagem principal
        var asm = conn.QuerySingleOrDefault<AssemblyRecord>("SELECT * FROM Assemblies WHERE Id = @Id", new { Id = assemblyId });
        if (asm == null) return null;

        // Busca todos os componentes dessa montagem de uma só vez (muito mais rápido que buscar um por um)
        var allComps = conn.Query<ComponentRecord>("SELECT * FROM Components WHERE AssemblyId = @AssemblyId", new { AssemblyId = assemblyId }).ToList();

        // Reconstrói a hierarquia de pai/filho na memória usando um dicionário
        var lookup = allComps.ToDictionary(c => c.Id);
        var rootComps = new List<ComponentRecord>();

        foreach (var comp in allComps)
        {
            if (comp.ParentId.HasValue && lookup.TryGetValue(comp.ParentId.Value, out var parent))
            {
                parent.Children.Add(comp); // É um sub-componente
            }
            else
            {
                rootComps.Add(comp); // É um componente raiz (direto na montagem principal)
            }
        }

        asm.Components = rootComps;
        return asm;
    }

    public List<ComponentSearchResult> SearchComponents(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return new List<ComponentSearchResult>();

        using var conn = new SqliteConnection(_connectionString);
        var sql = @"
            SELECT 
                c.Name, 
                c.InstanceName, 
                c.Type, 
                c.IsSheetMetal,
                c.Mass,
                c.Material,
                c.Description,
                a.Name AS AssemblyName, 
                c.FilePath
            FROM Components c
            INNER JOIN Assemblies a ON c.AssemblyId = a.Id
            WHERE c.Name LIKE @SearchTerm 
               OR c.InstanceName LIKE @SearchTerm
               OR c.Description LIKE @SearchTerm
            ORDER BY a.Name, c.Name";
            
        return conn.Query<ComponentSearchResult>(sql, new { SearchTerm = $"%{searchTerm}%" }).ToList();
    }
}