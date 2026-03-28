using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;
using SWAssemblyManager.Models;

namespace SWAssemblyManager.Services;

public class SolidWorksService
{
    private ISldWorks? _swApp;
    public bool IsConnected => _swApp != null;

    // GetActiveObject foi removido do .NET Core — usamos P/Invoke direto
    [DllImport("oleaut32.dll", PreserveSig = false)]
    private static extern void GetActiveObject(
        ref Guid rclsid, IntPtr pvReserved,
        [MarshalAs(UnmanagedType.IUnknown)] out object ppunk);

    public bool Connect(out string error)
    {
        error = string.Empty;
        try
        {
            // Obtém o tipo COM dinamicamente, garantindo o GUID correto para a versão instalada
            var swType = Type.GetTypeFromProgID("SldWorks.Application");
            if (swType == null)
            {
                error = "SolidWorks não está instalado ou não foi encontrado no registro do Windows.";
                return false;
            }

            var guid = swType.GUID;
            GetActiveObject(ref guid, IntPtr.Zero, out object comObj);
            _swApp = (ISldWorks)comObj;
            return true;
        }
        catch (Exception ex)
        {
            error = $"Não foi possível conectar ao SolidWorks.\n\n" +
                    $"DICA: Se o SolidWorks já estiver aberto, verifique se ele NÃO está rodando como Administrador " +
                    $"enquanto o seu aplicativo roda normal (ou vice-versa). Os privilégios de execução precisam ser iguais!\n\n" +
                    $"Detalhe técnico: {ex.Message}";
            _swApp = null;
            return false;
        }
    }

    public string GetActiveDocumentName()
    {
        if (_swApp == null) return string.Empty;
        var doc = _swApp.ActiveDoc as IModelDoc2;
        return doc?.GetTitle() ?? string.Empty;
    }

    public LoadResult ReadActiveAssembly(IProgress<string>? progress = null)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        if (_swApp == null)
            return Fail("Não conectado ao SolidWorks.");

        if (_swApp.ActiveDoc is not IModelDoc2 modelDoc)
            return Fail("Nenhum documento aberto no SolidWorks.");

        if ((swDocumentTypes_e)modelDoc.GetType() != swDocumentTypes_e.swDocASSEMBLY)
            return Fail("O documento ativo não é uma montagem (.sldasm).");

        var swAsm = (IAssemblyDoc)modelDoc;
        progress?.Report("Lendo estrutura da montagem...");

        var record = new AssemblyRecord
        {
            Name     = Path.GetFileNameWithoutExtension(modelDoc.GetPathName()),
            FilePath = modelDoc.GetPathName(),
            LoadedAt = DateTime.Now
        };

        progress?.Report("Carregando componentes...");
        record.Components = BuildHierarchy(swAsm, 0, progress);
        CountComponents(record);
        sw.Stop();

        return new LoadResult
        {
            Success         = true,
            Message         = "Leitura concluída com sucesso.",
            PartsCount      = record.TotalParts,
            AssembliesCount = record.TotalSubAssemblies,
            Elapsed         = sw.Elapsed,
            Assembly        = record
        };
    }

    public bool OpenFile(string filePath)
    {
        if (_swApp == null || string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
        {
            return false;
        }

        int errors = 0;
        int warnings = 0;
        swDocumentTypes_e docType;
        string extension = Path.GetExtension(filePath).ToLower();

        if (extension == ".sldprt")
            docType = swDocumentTypes_e.swDocPART;
        else if (extension == ".sldasm")
            docType = swDocumentTypes_e.swDocASSEMBLY;
        else
            return false; // Não é um tipo de arquivo que podemos abrir com este método

        try
        {
            IModelDoc2? modelDoc = _swApp.OpenDoc6(
                filePath, (int)docType, (int)swOpenDocOptions_e.swOpenDocOptions_Silent,
                "", ref errors, ref warnings);

            return modelDoc != null;
        }
        catch
        {
            return false;
        }
    }

    private List<ComponentRecord> BuildHierarchy(
        IAssemblyDoc parentAsm, int level, IProgress<string>? progress)
    {
        var result = new List<ComponentRecord>();
        var topComponents = parentAsm.GetComponents(true) as object[];
        if (topComponents == null) return result;

        foreach (var obj in topComponents)
        {
            if (obj is not IComponent2 swComp) continue;

            bool suppressed = swComp.IsSuppressed();
            var modelDoc = swComp.GetModelDoc2() as IModelDoc2;
            if (modelDoc == null && !suppressed) continue;

            int docType = modelDoc?.GetType() ?? -1;
            var compType = (swDocumentTypes_e)docType == swDocumentTypes_e.swDocASSEMBLY
                ? ComponentType.Assembly
                : ComponentType.Part;

            string pathName = swComp.GetPathName() ?? string.Empty;
            string refConfig = swComp.ReferencedConfiguration ?? string.Empty;
            var comp = new ComponentRecord
            {
                Name          = Path.GetFileNameWithoutExtension(pathName) ?? swComp.Name2 ?? "Virtual",
                InstanceName  = swComp.Name2 ?? string.Empty,
                FilePath      = pathName,
                Type          = compType,
                Level         = level,
                Configuration = refConfig,
                IsSuppressed  = suppressed,
                IsSheetMetal  = CheckSheetMetal(modelDoc),
                Mass          = GetMass(modelDoc),
                Material      = GetMaterial(modelDoc, refConfig),
                Description   = GetDescription(modelDoc, refConfig)
            };

            if (compType == ComponentType.Assembly && modelDoc != null && !suppressed)
            {
                try
                {
                    comp.Children = BuildHierarchy(
                        (IAssemblyDoc)modelDoc, level + 1, progress);
                }
                catch (Exception ex)
                {
                    // Log da exceção ou tratamento de erro apropriado
                    Console.WriteLine($"Erro ao processar sub-montagem leve: {ex.Message}");
                }
            }

            progress?.Report($"[Nível {level}] {comp.InstanceName}");
            result.Add(comp);
        }
        return result;
    }

    private static double GetMass(IModelDoc2? model)
    {
        try
        {
            if (model?.Extension == null) return 0.0;

            int vRetError = 0;
            // O parâmetro '1' indica alta precisão
            var massProps = model.Extension.GetMassProperties(1, ref vRetError) as double[];
            
            // vRetError: 0 = sucesso, 1 = densidade não definida, 2 = outro erro
            if (vRetError != (int)swMassPropertiesStatus_e.swMassPropertiesStatus_OK || massProps == null || massProps.Length < 4) return 0.0;

            return massProps[5];
        }
        catch
        {
            return 0.0;
        }
    }

    private static string GetMaterial(IModelDoc2? model, string configName)
    {
        try
        {
            if (model == null || model.GetType() != (int)swDocumentTypes_e.swDocPART) return string.Empty;
            if (model is not IPartDoc partDoc) return string.Empty;

            string material = partDoc.GetMaterialPropertyName2(configName ?? "", out string dbName);
            if (string.IsNullOrEmpty(material))
            {
                // Tenta buscar o material padrão da peça caso o específico da configuração falhe
                material = partDoc.GetMaterialPropertyName2("", out dbName);
            }
            return string.IsNullOrEmpty(material) ? string.Empty : material;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string GetDescription(IModelDoc2? model, string configName)
    {
        try
        {
            if (model == null) return string.Empty;
            string val = TryGetProp(model, configName, "Description");
            if (string.IsNullOrEmpty(val)) val = TryGetProp(model, configName, "Descrição");
            if (string.IsNullOrEmpty(val)) val = TryGetProp(model, "", "Description");
            if (string.IsNullOrEmpty(val)) val = TryGetProp(model, "", "Descrição");
            return val;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string TryGetProp(IModelDoc2 model, string config, string propName)
    {
        try
        {
            var pm = model.Extension?.get_CustomPropertyManager(config ?? "");
            if (pm == null) return string.Empty;
            pm.Get4(propName, false, out string valOut, out string resValOut);
            return !string.IsNullOrEmpty(resValOut) ? resValOut : (valOut ?? string.Empty);
        }
        catch
        {
            return string.Empty;
        }
    }

    private static bool CheckSheetMetal(IModelDoc2? model)
    {
        try
        {
            if (model == null) return false;
            if (model.GetType() != (int)swDocumentTypes_e.swDocPART) return false;

            // Percorre as 'Features' da peça buscando o identificador de chapa
            var feat = model.FirstFeature() as IFeature;
            while (feat != null)
            {
                var typeName = feat.GetTypeName2();
                if (typeName == "SheetMetal" || typeName == "FlatPattern")
                    return true;
                feat = feat.GetNextFeature() as IFeature;
            }
            return false;
        }
        catch
        {
            return false;
        }
    }

    private static void CountComponents(AssemblyRecord root)
    {
        int parts = 0, assemblies = 0;
        CountRecursive(root.Components, ref parts, ref assemblies);
        root.TotalParts         = parts;
        root.TotalSubAssemblies = assemblies;
    }

    private static void CountRecursive(
        List<ComponentRecord> comps, ref int parts, ref int assemblies)
    {
        foreach (var c in comps)
        {
            if (c.Type == ComponentType.Assembly) assemblies++;
            else parts++;
            CountRecursive(c.Children, ref parts, ref assemblies);
        }
    }

    private static LoadResult Fail(string msg) =>
        new() { Success = false, Message = msg };
}