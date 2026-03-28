using SWAssemblyManager.Services;

namespace SWAssemblyManager;

public partial class MainForm : Form
{
    private Models.AssemblyRecord? _currentAssembly;
    private readonly SolidWorksService _solidWorksService;
    private readonly DatabaseService _databaseService;

    public MainForm()
    {
        // Esta chamada é obrigatória para carregar a UI definida no MainForm.Designer.cs
        InitializeComponent();

        _solidWorksService = new SolidWorksService();
        _databaseService = new DatabaseService();

        // Associa os eventos aos seus respectivos métodos
        btnConnect.Click += BtnConnect_Click;
        btnLoad.Click    += BtnLoad_Click;
        lstAssemblies.SelectedIndexChanged += LstAssemblies_SelectedIndexChanged;
        btnSearch.Click  += BtnSearch_Click;
        btnClearSearch.Click += BtnClearSearch_Click;
        txtSearch.KeyDown += TxtSearch_KeyDown;
        treeComponents.AfterSelect += TreeComponents_AfterSelect;
        btnExportBOM.Click += BtnExportBOM_Click;
        btnExportPDF.Click += BtnExportPDF_Click;
        treeComponents.NodeMouseDoubleClick += TreeComponents_NodeMouseDoubleClick;
        treeComponents.NodeMouseClick += TreeComponents_NodeMouseClick;
        mnuOpenSW.Click += MnuOpenSW_Click;
        mnuOpenDXF.Click += MnuOpenDXF_Click;
        btnDelete.Click += BtnDelete_Click;
        this.Load += MainForm_Load;
    }

    private void MainForm_Load(object? sender, EventArgs e)
    {
        // Tenta conectar silenciosamente ao iniciar o aplicativo
        _solidWorksService.Connect(out _);
        UpdateUiForConnectionStatus();
        ClearDetailPanels();
        LoadAssembliesList();
    }

    private void BtnConnect_Click(object? sender, EventArgs e)
    {
        if (!_solidWorksService.Connect(out var error))
        {
            MessageBox.Show(error, "Falha na Conexão", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        UpdateUiForConnectionStatus();
    }

    private void UpdateUiForConnectionStatus()
    {
        pnlStatus.BackColor = _solidWorksService.IsConnected ? Color.FromArgb(34, 197, 94) : Color.FromArgb(239, 68, 68);
        lblConnectionStatus.Text = _solidWorksService.IsConnected ? $"● Conectado: {_solidWorksService.GetActiveDocumentName()}" : "● Desconectado. Abra o SolidWorks e clique em 'Conectar SW'.";
        btnLoad.Enabled = _solidWorksService.IsConnected;
        lblStatusBar.Text = _solidWorksService.IsConnected ? "Pronto. Clique em 'Ler Montagem' para carregar a estrutura." : "Aguardando conexão com o SolidWorks...";
    }

    private async void BtnLoad_Click(object? sender, EventArgs e)
    {
        btnLoad.Enabled = false; // Desabilita para evitar cliques múltiplos
        lblStatusBar.Text = "Lendo montagem...";
        treeComponents.Nodes.Clear(); // Limpa a árvore antes de preencher

        var progress = new Progress<string>(s => lblStatusBar.Text = s); // Reporta o progresso na StatusBar

        await Task.Run(() =>
        {
            var result = _solidWorksService.ReadActiveAssembly(progress);

            if (result.Success && result.Assembly != null)
            {
                _currentAssembly = result.Assembly;

                // Salva toda a estrutura no SQLite
                _databaseService.SaveAssembly(_currentAssembly);

                // Atualiza a lista lateral com a nova montagem
                Invoke(() => LoadAssembliesList());

                // Popula a TreeView (esta parte precisa rodar na thread da UI)
                Invoke(() =>
                {
                    treeComponents.Nodes.Clear();
                    TreeNode rootNode = AssemblyToTreeNode(_currentAssembly);
                    BuildTreeNodes(rootNode, _currentAssembly.Components);
                    treeComponents.Nodes.Add(rootNode);
                    treeComponents.SelectedNode = rootNode;
                    rootNode.Expand(); // Abre o primeiro nível

                    // Atualiza as labels de estatísticas
                    lblStatAsm.Text   = "1 montagem"; // Simplificado: sempre 1 por enquanto
                    lblStatComps.Text = $"{_currentAssembly.TotalParts + _currentAssembly.TotalSubAssemblies} componentes";
                    lblStatParts.Text = $"{_currentAssembly.TotalParts} peças";
                    lblStatusBar.Text  = result.Message;
                    btnExportBOM.Enabled = true;
                    btnExportPDF.Enabled = true;
                });
            }
            else
            {
                var message = result.Success ? "A leitura da montagem retornou um resultado nulo." : result.Message;
                MessageBox.Show(message, "Erro ao Ler Montagem", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Invoke(() => lblStatusBar.Text = "Pronto."); // Garante que a status volte ao normal
            }
        });

        btnLoad.Enabled = true; // Reabilita o botão após a operação
    }

    private TreeNode AssemblyToTreeNode(Models.AssemblyRecord assembly) =>
        new TreeNode { Text = $"{assembly.Name} ({assembly.TotalParts + assembly.TotalSubAssemblies} itens)", Tag = assembly, ImageKey = "asm", SelectedImageKey = "asm" };

    private TreeNode ComponentToTreeNode(Models.ComponentRecord component)
    {
        string key = component.Type == Models.ComponentType.Assembly ? "asm" : (component.IsSheetMetal ? "sm" : "part");
        var node = new TreeNode
        {
            Text         = $"{component.InstanceName} ({component.Name})",
            Tag          = component,
            ImageKey     = key,
            SelectedImageKey = key,
        };

        return node;
    }

    private void BuildTreeNodes(TreeNode parentNode, List<Models.ComponentRecord> components)
    {
        foreach (var comp in components)
        {
            var node = ComponentToTreeNode(comp);
            parentNode.Nodes.Add(node);
            
            if (comp.Children.Count > 0)
                BuildTreeNodes(node, comp.Children);
        }
    }

    private void LoadAssembliesList()
    {
        _assemblies = _databaseService.GetAllAssemblies();
        lstAssemblies.Items.Clear();
        foreach (var asm in _assemblies)
        {
            lstAssemblies.Items.Add(asm);
        }
        lblAssembliesCount.Text = _assemblies.Count.ToString();
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (lstAssemblies.SelectedItem is not Models.AssemblyRecord selectedAsm) return;

        var result = MessageBox.Show($"Tem certeza que deseja excluir a montagem '{selectedAsm.Name}' do histórico?\n\nOs dados sumirão do aplicativo, mas os seus arquivos reais do SolidWorks não serão afetados.", "Confirmar Exclusão", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (result == DialogResult.Yes)
        {
            _databaseService.DeleteAssembly(selectedAsm.Id);
            
            // Se a montagem excluída for a que está aberta no momento na tela, limpamos a visualização
            if (_currentAssembly?.Id == selectedAsm.Id)
            {
                _currentAssembly = null;
                treeComponents.Nodes.Clear();
                ClearDetailPanels();
                lblStatAsm.Text = "0 montagens";
                lblStatComps.Text = "0 componentes";
                lblStatParts.Text = "0 peças";
                btnExportBOM.Enabled = false;
                btnExportPDF.Enabled = false;
            }

            LoadAssembliesList();
            btnDelete.Enabled = false;
            lblStatusBar.Text = $"Montagem '{selectedAsm.Name}' excluída com sucesso.";
        }
    }

    private void LstAssemblies_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (lstAssemblies.SelectedItem is not Models.AssemblyRecord selectedAsm) return;

        // Busca a montagem completa com a hierarquia do banco de dados
        var fullAsm = _databaseService.GetAssemblyWithComponents(selectedAsm.Id);
        if (fullAsm == null) return;

        _currentAssembly = fullAsm;

        // Atualiza a TreeView
        treeComponents.Nodes.Clear();
        TreeNode rootNode = AssemblyToTreeNode(fullAsm);
        BuildTreeNodes(rootNode, fullAsm.Components);
        treeComponents.Nodes.Add(rootNode);
        treeComponents.SelectedNode = rootNode;
        rootNode.Expand(); // Abre o primeiro nível para visualização

        // Atualiza estatísticas e UI
        lblStatAsm.Text   = $"1 montagem";
        lblStatComps.Text = $"{fullAsm.TotalParts + fullAsm.TotalSubAssemblies} componentes";
        lblStatParts.Text = $"{fullAsm.TotalParts} peças";
        lblStatusBar.Text = $"Montagem '{fullAsm.Name}' carregada do histórico.";
        btnDelete.Enabled = true; // Habilita o botão excluir já que tem item selecionado
        btnExportBOM.Enabled = true;
        btnExportPDF.Enabled = true;
    }

    private void BtnSearch_Click(object? sender, EventArgs e) => PerformSearch();

    private void BtnClearSearch_Click(object? sender, EventArgs e)
    {
        txtSearch.Text = string.Empty;
        dgvSearch.Rows.Clear();
        txtSearch.Focus();
    }

    private void TxtSearch_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true; // Evita o som de "ding" do Windows ao apertar Enter
            PerformSearch();
        }
    }

    private void PerformSearch()
    {
        var term = txtSearch.Text.Trim();
        if (string.IsNullOrEmpty(term)) return;

        lblStatusBar.Text = $"Buscando por '{term}'...";
        dgvSearch.Rows.Clear();

        var results = _databaseService.SearchComponents(term);
        foreach (var r in results)
        {
            string massStr = r.Mass > 0 ? $"{r.Mass:F3} kg" : "—";
            string matStr = string.IsNullOrEmpty(r.Material) ? "—" : r.Material;
            string descStr = string.IsNullOrEmpty(r.Description) ? "—" : r.Description;
            dgvSearch.Rows.Add(r.Icon, r.Name, descStr, r.InstanceName, r.TypeLabel, matStr, massStr, r.AssemblyName, r.FilePath);
        }

        lblStatusBar.Text = $"{results.Count} resultado(s) encontrado(s) para '{term}'.";
    }

    private void TreeComponents_AfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (e.Node?.Tag is Models.AssemblyRecord asm)
        {
            UpdateAsmDetailPanel(asm);
        }
        else if (e.Node?.Tag is Models.ComponentRecord comp)
        {
            UpdateCompDetailPanel(comp);
        }
        else
        {
            ClearDetailPanels();
        }
    }

    private void UpdateAsmDetailPanel(Models.AssemblyRecord asm)
    {
        ClearDetailPanels(clearAsm: false);
        lblAsmName.Text = asm.Name;
        lblAsmDate.Text = asm.LoadedAt.ToString("g");
        lblAsmParts.Text = $"{asm.TotalParts} peças";
        lblAsmSubAsm.Text = $"{asm.TotalSubAssemblies} sub-montagens";
        lblAsmTotal.Text = $"{asm.TotalParts + asm.TotalSubAssemblies} componentes";
        lblAsmPath.Text = asm.FilePath;
    }

    private void UpdateCompDetailPanel(Models.ComponentRecord comp)
    {
        ClearDetailPanels(clearComp: false);
        lblDetailName.Text = comp.Name;
        lblDetailDescription.Text = string.IsNullOrEmpty(comp.Description) ? "—" : comp.Description;
        lblDetailInstance.Text = comp.InstanceName;
        lblDetailType.Text = comp.TypeLabel;
        lblDetailMaterial.Text = string.IsNullOrEmpty(comp.Material) ? "—" : comp.Material;
        lblDetailConfig.Text = comp.Configuration;
        lblDetailLevel.Text = comp.Level.ToString();
        lblDetailChildren.Text = comp.Children.Count.ToString();
        lblDetailSuppressed.Text = comp.IsSuppressed ? "Sim" : "Não";
        lblDetailMass.Text = comp.Mass > 0 ? $"{comp.Mass:F3} kg" : "—";
        lblDetailPath.Text = comp.FilePath;
    }

    private void ClearDetailPanels(bool clearAsm = true, bool clearComp = true)
    {
        if (clearAsm)
        {
            lblAsmName.Text = "—"; lblAsmDate.Text = "—"; lblAsmParts.Text = "—";
            lblAsmSubAsm.Text = "—"; lblAsmTotal.Text = "—"; lblAsmPath.Text = "—";
        }

        if (clearComp)
        {
            lblDetailName.Text = "—"; lblDetailInstance.Text = "—"; lblDetailType.Text = "—";
            lblDetailDescription.Text = "—"; lblDetailMaterial.Text = "—";
            lblDetailConfig.Text = "—"; lblDetailLevel.Text = "—"; lblDetailChildren.Text = "—";
            lblDetailSuppressed.Text = "—"; lblDetailMass.Text = "—"; lblDetailPath.Text = "—";
        }
    }

    private async void BtnExportBOM_Click(object? sender, EventArgs e)
    {
        if (_currentAssembly == null)
        {
            MessageBox.Show("Nenhuma montagem carregada para gerar a lista de materiais.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var bomList = GenerateBomList(_currentAssembly);

        if (!bomList.Any())
        {
            MessageBox.Show("A montagem não contém peças para gerar uma lista.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Filter = "Arquivo CSV (*.csv)|*.csv",
            FileName = $"{_currentAssembly.Name}-BOM.csv",
            Title = "Salvar Lista de Materiais"
        };

        if (sfd.ShowDialog() != DialogResult.OK) return;

        btnExportBOM.Enabled = false;
        lblStatusBar.Text = "Gerando arquivo CSV...";

        try
        {
            var sb = new System.Text.StringBuilder();
            // Header
            sb.AppendLine("Part Number;Description;Quantity;Material;Unit Mass (kg);Total Mass (kg)");

            // Rows
            foreach (var item in bomList)
            {
                sb.AppendLine($"\"{item.PartNumber}\";\"{item.Description}\";{item.Quantity};\"{item.Material}\";{item.UnitMass:F3};{item.TotalMass:F3}");
            }

            await File.WriteAllTextAsync(sfd.FileName, sb.ToString(), System.Text.Encoding.UTF8);
            lblStatusBar.Text = $"Lista de materiais exportada com sucesso para {Path.GetFileName(sfd.FileName)}.";
        }
        catch (Exception ex)
        {
            lblStatusBar.Text = "Erro ao exportar a lista de materiais.";
            MessageBox.Show($"Ocorreu um erro ao salvar o arquivo:\n\n{ex.Message}", "Erro de Exportação", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnExportBOM.Enabled = true;
        }
    }

    private List<Models.BomItem> GenerateBomList(Models.AssemblyRecord assembly)
    {
        var bom = new Dictionary<string, Models.BomItem>();
        FlattenBOM(assembly.Components, bom);
        return bom.Values.OrderBy(b => b.PartNumber).ToList();
    }

    private void FlattenBOM(List<Models.ComponentRecord> components, Dictionary<string, Models.BomItem> bom)
    {
        foreach (var comp in components)
        {
            if (comp.Type == Models.ComponentType.Part)
            {
                var key = comp.FilePath;
                if (string.IsNullOrEmpty(key)) key = comp.Name; // Fallback para componentes virtuais

                if (bom.TryGetValue(key, out var bomItem))
                {
                    bomItem.Quantity++;
                }
                else
                {
                    bom.Add(key, new Models.BomItem
                    {
                        PartNumber = comp.Name,
                    Description = comp.Description,
                        Quantity = 1,
                        Material = comp.Material,
                        UnitMass = comp.Mass
                    });
                }
            }

            if (comp.Children.Any())
            {
                FlattenBOM(comp.Children, bom);
            }
        }
    }

    private async void BtnExportPDF_Click(object? sender, EventArgs e)
    {
        if (_currentAssembly == null)
        {
            MessageBox.Show("Nenhuma montagem carregada.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Filter = "Arquivo PDF (*.pdf)|*.pdf",
            FileName = $"{_currentAssembly.Name}-Arvore.pdf",
            Title = "Salvar Árvore em PDF"
        };

        if (sfd.ShowDialog() != DialogResult.OK) return;

        btnExportPDF.Enabled = false;
        lblStatusBar.Text = "Gerando PDF da árvore...";

        try
        {
            var lines = new List<string>();
            BuildTextTree(treeComponents.Nodes, "", lines);

            await Task.Run(() => GeneratePdf(lines, sfd.FileName, _currentAssembly.Name));
            lblStatusBar.Text = $"Árvore exportada com sucesso para {Path.GetFileName(sfd.FileName)}.";
        }
        catch (Exception ex)
        {
            lblStatusBar.Text = "Erro ao exportar a árvore.";
            MessageBox.Show($"Ocorreu um erro ao salvar o PDF:\n\n{ex.Message}", "Erro de Exportação", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnExportPDF.Enabled = true;
        }
    }

    private void BuildTextTree(TreeNodeCollection nodes, string indent, List<string> result)
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            bool isLast = (i == nodes.Count - 1);
            
            string marker = isLast ? "└── " : "├── ";
            string icon = node.ImageKey == "asm" ? "[M]" : (node.ImageKey == "sm" ? "[C]" : "[P]");
            
            if (string.IsNullOrEmpty(indent) && nodes == treeComponents.Nodes)
            {
                // Raiz principal (não tem linha lateral conectando nela mesma)
                result.Add($"{icon} {node.Text}");
                BuildTextTree(node.Nodes, "", result);
            }
            else
            {
                result.Add($"{indent}{marker}{icon} {node.Text}");
                if (node.Nodes.Count > 0)
                {
                    // Adiciona o espaçamento ou a barra vertical para os filhos deste nó
                    string nextIndent = indent + (isLast ? "    " : "│   ");
                    BuildTextTree(node.Nodes, nextIndent, result);
                }
            }
        }
    }

    private void GeneratePdf(List<string> lines, string filePath, string title)
    {
        using var pd = new System.Drawing.Printing.PrintDocument();
        
        // Verifica se o Windows possui a impressora nativa de PDF instalada
        bool hasPdfPrinter = System.Drawing.Printing.PrinterSettings.InstalledPrinters
            .Cast<string>()
            .Any(p => p.Equals("Microsoft Print to PDF", StringComparison.OrdinalIgnoreCase));

        if (!hasPdfPrinter)
            throw new Exception("A impressora 'Microsoft Print to PDF' não foi encontrada no Windows.\nCertifique-se de que o recurso está ativado no seu sistema.");

        pd.PrinterSettings.PrinterName = "Microsoft Print to PDF";
        pd.PrinterSettings.PrintToFile = true;
        pd.PrinterSettings.PrintFileName = filePath;
        pd.PrintController = new System.Drawing.Printing.StandardPrintController(); // Imprime de forma totalmente invisível

        int currentLine = 0;
        using var font = new Font("Consolas", 10);
        using var fontTitle = new Font("Segoe UI", 14, FontStyle.Bold);
        using var brush = Brushes.Black;

        pd.PrintPage += (s, e) =>
        {
            if (e.Graphics == null) return;
            
            float y = e.MarginBounds.Top;
            float left = e.MarginBounds.Left;

            if (currentLine == 0)
            {
                e.Graphics.DrawString($"Árvore do Produto: {title}", fontTitle, brush, left, y);
                y += fontTitle.Height + 15;
                
                e.Graphics.DrawString("Legenda: [M] Montagem   |   [P] Peça   |   [C] Chapa Metálica", font, brush, left, y);
                y += font.Height + 25;
            }

            while (currentLine < lines.Count)
            {
                e.Graphics.DrawString(lines[currentLine], font, brush, left, y);
                y += font.Height + 2; 
                currentLine++;

                // Se chegou ao final da página, quebra a página perfeitamente
                if (y + font.Height > e.MarginBounds.Bottom)
                {
                    e.HasMorePages = true;
                    return;
                }
            }
            e.HasMorePages = false;
        };

        pd.Print();
    }

    private void TreeComponents_NodeMouseClick(object? sender, TreeNodeMouseClickEventArgs e)
    {
        // Garante que o nó seja selecionado ao clicar com o botão direito antes do menu abrir
        if (e.Button == MouseButtons.Right)
        {
            treeComponents.SelectedNode = e.Node;
        }
    }

    private void MnuOpenSW_Click(object? sender, EventArgs e)
    {
        if (treeComponents.SelectedNode?.Tag is Models.ComponentRecord comp)
            OpenFileInSolidWorks(comp.FilePath, comp.Name);
        else if (treeComponents.SelectedNode?.Tag is Models.AssemblyRecord asm)
            OpenFileInSolidWorks(asm.FilePath, asm.Name);
    }

    private void MnuOpenDXF_Click(object? sender, EventArgs e)
    {
        if (treeComponents.SelectedNode?.Tag is Models.ComponentRecord comp)
            OpenDxfFile(comp.FilePath);
    }

    private void TreeComponents_NodeMouseDoubleClick(object? sender, TreeNodeMouseClickEventArgs e)
    {
        if (e.Node?.Tag is Models.ComponentRecord comp)
            OpenFileInSolidWorks(comp.FilePath, comp.Name);
        else if (e.Node?.Tag is Models.AssemblyRecord asm)
            OpenFileInSolidWorks(asm.FilePath, asm.Name);
    }

    private void OpenFileInSolidWorks(string? filePath, string name)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
        {
            lblStatusBar.Text = $"Arquivo não encontrado para '{name}'.";
            System.Media.SystemSounds.Exclamation.Play();
            return;
        }

        lblStatusBar.Text = $"Abrindo '{name}' no SolidWorks...";
        bool success = _solidWorksService.OpenFile(filePath);

        if (success)
            lblStatusBar.Text = $"'{name}' aberto no SolidWorks.";
        else
        {
            lblStatusBar.Text = $"Falha ao abrir '{name}' no SolidWorks.";
            MessageBox.Show($"Não foi possível abrir o arquivo:\n\n{filePath}", "Falha ao Abrir", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenDxfFile(string? filePath)
    {
        if (string.IsNullOrEmpty(filePath)) return;

        // Pega o caminho completo e troca o .sldprt ou .sldasm por .dxf
        string dxfPath = Path.ChangeExtension(filePath, ".dxf");
        if (!File.Exists(dxfPath))
        {
            MessageBox.Show($"Arquivo DXF não encontrado no diretório da peça:\n\n{dxfPath}", "DXF Não Encontrado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = dxfPath, UseShellExecute = true });
            lblStatusBar.Text = $"DXF aberto: '{Path.GetFileName(dxfPath)}'.";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erro ao tentar abrir o DXF:\n\n{ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}