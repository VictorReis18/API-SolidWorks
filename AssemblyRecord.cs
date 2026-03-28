namespace SWAssemblyManager.Models;

/// <summary>
/// Representa uma montagem raiz carregada do SolidWorks.
/// </summary>
public class AssemblyRecord
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public DateTime LoadedAt { get; set; }
    public int TotalParts { get; set; }
    public int TotalSubAssemblies { get; set; }

    // Filhos (populados em memória para a TreeView)
    public List<ComponentRecord> Components { get; set; } = new();
}

/// <summary>
/// Representa um componente (peça ou sub-montagem) dentro de uma montagem.
/// </summary>
public class ComponentRecord
{
    public int Id { get; set; }
    public int AssemblyId { get; set; }
    public int? ParentId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string InstanceName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public ComponentType Type { get; set; }
    public int Level { get; set; }
    public int Quantity { get; set; } = 1;
    public string Configuration { get; set; } = string.Empty;
    public bool IsSuppressed { get; set; }
    public bool IsSheetMetal { get; set; }
    public double Mass { get; set; }
    public string Material { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    // Filhos (em memória, para a TreeView)
    public List<ComponentRecord> Children { get; set; } = new();

    public string TypeLabel => Type == ComponentType.Assembly ? "Montagem" : (IsSheetMetal ? "Chapa Metálica" : "Peça");
    public string Icon => Type == ComponentType.Assembly ? "📦" : (IsSheetMetal ? "📐" : "🔩");
}

public enum ComponentType
{
    Part = 0,
    Assembly = 1
}

/// <summary>
/// Resultado resumido de uma operação de leitura.
/// </summary>
public class LoadResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int PartsCount { get; set; }
    public int AssembliesCount { get; set; }
    public TimeSpan Elapsed { get; set; }
    public AssemblyRecord? Assembly { get; set; }
}

/// <summary>
/// DTO para os resultados da Busca Global.
/// </summary>
public class ComponentSearchResult
{
    public string Name { get; set; } = string.Empty;
    public string InstanceName { get; set; } = string.Empty;
    public ComponentType Type { get; set; }
    public string AssemblyName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public bool IsSheetMetal { get; set; }
    public double Mass { get; set; }
    public string Material { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string TypeLabel => Type == ComponentType.Assembly ? "Montagem" : (IsSheetMetal ? "Chapa Metálica" : "Peça");
    public string Icon => Type == ComponentType.Assembly ? "📦" : (IsSheetMetal ? "📐" : "🔩");
}

/// <summary>
/// Representa um item consolidado na Lista de Materiais (BOM).
/// </summary>
public class BomItem
{
    public string PartNumber { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Material { get; set; } = string.Empty;
    public double UnitMass { get; set; }
    public double TotalMass => UnitMass * Quantity;
}
