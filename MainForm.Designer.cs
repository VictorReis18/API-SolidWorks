#nullable enable
namespace SWAssemblyManager;

partial class MainForm : Form
{
    private System.ComponentModel.IContainer components = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null) components.Dispose();
        base.Dispose(disposing);
    }

    // Lista de montagens carregadas, usada pelo ListBox.
    private List<Models.AssemblyRecord> _assemblies = new();

    private Panel       pnlHeader = null!;
    private Label       lblTitle = null!;
    private Label       lblSubtitle = null!;
    private Panel       pnlStatus = null!;
    private Label       lblConnectionStatus = null!;
    private Button      btnConnect = null!;
    private Button      btnLoad = null!;
    private ProgressBar progressBar = null!;
    private Panel       pnlStats = null!;
    private Label       lblStatAsm = null!;
    private Label       lblStatComps = null!;
    private Label       lblStatParts = null!;
    private Label       lblStatDb = null!;
    private Button      btnExportBOM = null!;
    private Button      btnExportPDF = null!;
    private SplitContainer splitMain = null!;
    private Panel       pnlLeft = null!;
    private ImageList   imageList = null!;
    private Label       lblAssembliesTitle = null!;
    private Label       lblAssembliesCount = null!;
    private ListBox     lstAssemblies = null!;
    private Button      btnDelete = null!;
    private SplitContainer splitRight = null!;
    private TabControl  tabControl = null!;
    private TabPage     tabTree = null!;
    private TabPage     tabSearch = null!;
    private TreeView    treeComponents = null!;
    private Panel       pnlSearchBar = null!;
    private TextBox     txtSearch = null!;
    private Button      btnSearch = null!;
    private Button      btnClearSearch = null!;
    private DataGridView dgvSearch = null!;
    private Panel       pnlAsmDetail = null!;
    private Label       lblAsmName = null!;
    private Label       lblAsmDate = null!;
    private Label       lblAsmParts = null!;
    private Label       lblAsmSubAsm = null!;
    private Label       lblAsmTotal = null!;
    private Label       lblAsmPath = null!;
    private Panel       pnlCompDetail = null!;
    private Label       lblDetailName = null!;
    private Label       lblDetailDescription = null!;
    private Label       lblDetailInstance = null!;
    private Label       lblDetailType = null!;
    private Label       lblDetailMaterial = null!;
    private Label       lblDetailConfig = null!;
    private Label       lblDetailPath = null!;
    private Label       lblDetailLevel = null!;
    private Label       lblDetailMass = null!;
    private Label       lblDetailSuppressed = null!;
    private Label       lblDetailChildren = null!;
    private Panel       pnlStatusBar = null!;
    private Label       lblStatusBar = null!;
    private ContextMenuStrip ctxMenuTree = null!;
    private ToolStripMenuItem mnuOpenSW = null!;
    private ToolStripMenuItem mnuOpenDXF = null!;

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        this.imageList = new ImageList(this.components);
        SuspendLayout(); 

        // ── Form ──────────────────────────────────────────────────────────
        Text          = "SolidWorks Assembly Manager";
        Size          = new Size(1280, 800);
        MinimumSize   = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor     = Color.FromArgb(248, 250, 252);
        Font          = new Font("Segoe UI", 9.5f);

        // ── HEADER ───────────────────────────────────────────────────────
        pnlHeader = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.FromArgb(15, 23, 42) };
        lblTitle   = new Label { Text = "SolidWorks Assembly Manager", Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, Location = new Point(16, 10) };
        lblSubtitle= new Label { Text = "Gerenciamento de peças e montagens", Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(148, 163, 184), AutoSize = true, Location = new Point(18, 40) };
        pnlHeader.Controls.AddRange(new Control[] { lblTitle, lblSubtitle });

        // ── STATUS SW ────────────────────────────────────────────────────
        pnlStatus = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.FromArgb(239, 68, 68) };
        lblConnectionStatus = new Label { Text = "● Verificando...", Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.White, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0) };

        btnConnect = MakeButton("Conectar SW", Color.FromArgb(37, 99, 235));
        btnConnect.Dock = DockStyle.Right; btnConnect.Width = 110;

        btnLoad = MakeButton("⬇ Ler Montagem", Color.FromArgb(5, 150, 105));
        btnLoad.Dock = DockStyle.Right; btnLoad.Width = 140; btnLoad.Enabled = false;
        btnLoad.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

        progressBar = new ProgressBar { Dock = DockStyle.Right, Width = 110, Style = ProgressBarStyle.Marquee, Visible = false }; 
        pnlStatus.Controls.Add(lblConnectionStatus); // Fill first
        pnlStatus.Controls.Add(btnConnect);           // Rightmost button (added last among Right-docked)
        pnlStatus.Controls.Add(btnLoad);              // Middle button
        pnlStatus.Controls.Add(progressBar);          // Leftmost button

        // ── STATS BAR ────────────────────────────────────────────────────
        pnlStats = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = Color.FromArgb(241, 245, 249), Padding = new Padding(12, 4, 12, 4) };
        lblStatAsm   = MakeStatLabel("0 montagens",    new Point(12,  6));
        lblStatComps = MakeStatLabel("0 componentes",  new Point(160, 6));
        lblStatParts = MakeStatLabel("0 peças",        new Point(310, 6));
        lblStatDb    = MakeStatLabel("BD: 0 KB",       new Point(440, 6));

        btnExportBOM = MakeButton("📋 Exportar BOM", Color.FromArgb(14, 165, 233));
        btnExportBOM.Location = new Point(540, 2);
        btnExportBOM.Size = new Size(130, 25);
        btnExportBOM.Enabled = false; // Habilita quando uma montagem é carregada

        btnExportPDF = MakeButton("📄 Exportar PDF", Color.FromArgb(220, 38, 38));
        btnExportPDF.Location = new Point(680, 2);
        btnExportPDF.Size = new Size(130, 25);
        btnExportPDF.Enabled = false;
        pnlStats.Controls.AddRange(new Control[] { lblStatAsm, lblStatComps, lblStatParts, lblStatDb, btnExportBOM, btnExportPDF });

        // ── STATUS BAR INFERIOR ──────────────────────────────────────────
        pnlStatusBar = new Panel { Dock = DockStyle.Bottom, Height = 26, BackColor = Color.FromArgb(241, 245, 249) };
        lblStatusBar = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0), ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 8.5f) };
        pnlStatusBar.Controls.Add(lblStatusBar);

        // ── SPLIT PRINCIPAL ──────────────────────────────────────────────
        splitMain = new SplitContainer { Size = new Size(1280, 800), Dock = DockStyle.Fill, Orientation = Orientation.Vertical, Panel1MinSize = 200, Panel2MinSize = 500, SplitterDistance = 280, BackColor = Color.FromArgb(226, 232, 240) };

        // ── PAINEL ESQUERDO ──────────────────────────────────────────────
        pnlLeft = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

        var panelLeftHeader = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = Color.FromArgb(30, 41, 59) };
        lblAssembliesTitle = new Label { Text = "Montagens Salvas", Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Color.White, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0) };
        lblAssembliesCount = new Label { Text = "0", ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8f), Dock = DockStyle.Right, Width = 80, TextAlign = ContentAlignment.MiddleRight };
        panelLeftHeader.Controls.AddRange(new Control[] { lblAssembliesTitle, lblAssembliesCount });

        lstAssemblies = new ListBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackColor = Color.White, Font = new Font("Segoe UI", 9.5f), ItemHeight = 34, DrawMode = DrawMode.OwnerDrawFixed, IntegralHeight = false };
        lstAssemblies.DrawItem += LstAssemblies_DrawItem;

        var pnlLF = new Panel { Dock = DockStyle.Bottom, Height = 44, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(8, 7, 8, 7) };
        btnDelete = MakeButton("🗑 Excluir", Color.FromArgb(239, 68, 68));
        btnDelete.Dock = DockStyle.Fill; btnDelete.Enabled = false;
        pnlLF.Controls.Add(btnDelete);

        pnlLeft.Controls.Add(lstAssemblies);    // Fill first
        pnlLeft.Controls.Add(panelLeftHeader);  // Then Top
        pnlLeft.Controls.Add(pnlLF);            // Then Bottom
        splitMain.Panel1.Controls.Add(pnlLeft);

        // ── PAINEL DIREITO ─────────────────────────────────────────────── 
        splitRight = new SplitContainer { Size = new Size(1000, 1000), Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, Panel1MinSize = 200, Panel2MinSize = 180, SplitterDistance = 380 };

        tabControl = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9.5f) };

        // Tab Árvore
        tabTree = new TabPage("🌳  Estrutura") { BackColor = Color.White };
        treeComponents = new TreeView { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.5f), BackColor = Color.White, ShowLines = true, FullRowSelect = true, ItemHeight = 26, Indent = 22 };

        var bmpAsm = new Bitmap(16, 16);
        using (var g = Graphics.FromImage(bmpAsm)) { g.Clear(Color.Transparent); g.FillRectangle(new SolidBrush(Color.FromArgb(37, 99, 235)), 2, 2, 12, 12); }
        var bmpPart = new Bitmap(16, 16);
        using (var g = Graphics.FromImage(bmpPart)) { g.Clear(Color.Transparent); g.FillEllipse(new SolidBrush(Color.FromArgb(100, 116, 139)), 3, 3, 10, 10); }
        var bmpSm = new Bitmap(16, 16);
        using (var g = Graphics.FromImage(bmpSm)) { g.Clear(Color.Transparent); g.FillRectangle(new SolidBrush(Color.FromArgb(234, 179, 8)), 2, 5, 12, 6); }
        this.imageList.Images.Add("asm", bmpAsm);
        this.imageList.Images.Add("part", bmpPart);
        this.imageList.Images.Add("sm", bmpSm);

        treeComponents.ImageList = imageList;
        treeComponents.ImageKey = "part";
        treeComponents.SelectedImageKey = "part";

        ctxMenuTree = new ContextMenuStrip(this.components);
        mnuOpenSW = new ToolStripMenuItem("Abrir no SolidWorks");
        mnuOpenDXF = new ToolStripMenuItem("Abrir DXF da Peça");
        ctxMenuTree.Items.AddRange(new ToolStripItem[] { mnuOpenSW, mnuOpenDXF });
        treeComponents.ContextMenuStrip = ctxMenuTree;


        tabTree.Controls.Add(treeComponents);

        // Tab Busca
        tabSearch = new TabPage("🔍  Busca Global") { BackColor = Color.White };
        pnlSearchBar = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(8, 7, 8, 7) };
        txtSearch = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10f), BorderStyle = BorderStyle.FixedSingle, PlaceholderText = "Buscar por nome de peça ou instância..." };
        btnSearch = MakeButton("Buscar", Color.FromArgb(37, 99, 235));
        btnSearch.Dock = DockStyle.Right; btnSearch.Width = 80;
        btnClearSearch = MakeButton("✕", Color.FromArgb(100, 116, 139));
        btnClearSearch.Dock = DockStyle.Right; btnClearSearch.Width = 36;
        pnlSearchBar.Controls.Add(txtSearch);      // Fill first
        pnlSearchBar.Controls.Add(btnClearSearch); // Rightmost (added first among Right-docked)
        pnlSearchBar.Controls.Add(btnSearch);      // Left of btnClearSearch (added last among Right-docked)

        dgvSearch = new DataGridView
        {
            Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackgroundColor = Color.White,
            RowHeadersVisible = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            ReadOnly = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            Font = new Font("Segoe UI", 9f), ColumnHeadersHeight = 32
        };
        dgvSearch.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 41, 59);
        dgvSearch.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        dgvSearch.EnableHeadersVisualStyles = false;
        dgvSearch.Columns.AddRange(
            new DataGridViewTextBoxColumn { HeaderText = "",          FillWeight = 5  },
            new DataGridViewTextBoxColumn { HeaderText = "Nome",      FillWeight = 15 },
            new DataGridViewTextBoxColumn { HeaderText = "Descrição", FillWeight = 20 },
            new DataGridViewTextBoxColumn { HeaderText = "Instância", FillWeight = 15 },
            new DataGridViewTextBoxColumn { HeaderText = "Tipo",      FillWeight = 10 },
            new DataGridViewTextBoxColumn { HeaderText = "Material",  FillWeight = 12 },
            new DataGridViewTextBoxColumn { HeaderText = "Massa",     FillWeight = 8 },
            new DataGridViewTextBoxColumn { HeaderText = "Montagem",  FillWeight = 15 },
            new DataGridViewTextBoxColumn { HeaderText = "Caminho",   FillWeight = 15 }
        );
        tabSearch.Controls.Add(dgvSearch);      // Fill first
        tabSearch.Controls.Add(pnlSearchBar);   // Then Top

        tabControl.TabPages.AddRange(new TabPage[] { tabTree, tabSearch });
        splitRight.Panel1.Controls.Add(tabControl);

        // ── PAINEL DETALHES (inferior) ───────────────────────────────────
        var splitDet = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 350, Orientation = Orientation.Vertical };

        // Detalhe Montagem
        pnlAsmDetail = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        var hAsm = MakeDetailHeader("Montagem Selecionada", Color.FromArgb(30, 58, 138));
        pnlAsmDetail.Controls.Add(hAsm);
        lblAsmName   = AddRow(pnlAsmDetail, "Nome:",             44);
        lblAsmDate   = AddRow(pnlAsmDetail, "Carregado em:",     68);
        lblAsmParts  = AddRow(pnlAsmDetail, "Peças:",            92);
        lblAsmSubAsm = AddRow(pnlAsmDetail, "Sub-montagens:",   116);
        lblAsmTotal  = AddRow(pnlAsmDetail, "Total:",           140);
        lblAsmPath   = AddRow(pnlAsmDetail, "Arquivo:",         164);
        splitDet.Panel1.Controls.Add(pnlAsmDetail);

        // Detalhe Componente
        pnlCompDetail = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        var hComp = MakeDetailHeader("Componente Selecionado", Color.FromArgb(5, 150, 105));
        pnlCompDetail.Controls.Add(hComp);
        lblDetailName       = AddRow(pnlCompDetail, "Nome:",         44);
        lblDetailDescription= AddRow(pnlCompDetail, "Descrição:",    68);
        lblDetailInstance   = AddRow(pnlCompDetail, "Instância:",    92);
        lblDetailType       = AddRow(pnlCompDetail, "Tipo:",         116);
        lblDetailMaterial   = AddRow(pnlCompDetail, "Material:",     140);
        lblDetailConfig     = AddRow(pnlCompDetail, "Configuração:", 164);
        lblDetailLevel      = AddRow(pnlCompDetail, "Nível:",        188);
        lblDetailChildren   = AddRow(pnlCompDetail, "Filhos:",       212);
        lblDetailSuppressed = AddRow(pnlCompDetail, "Suprimido:",    236); 
        lblDetailMass       = AddRow(pnlCompDetail, "Massa:",        260);
        lblDetailPath       = AddRow(pnlCompDetail, "Caminho:",      284);
        splitDet.Panel2.Controls.Add(pnlCompDetail);

        splitRight.Panel2.Controls.Add(splitDet);
        splitMain.Panel2.Controls.Add(splitRight);

        // ── Monta form ─────────────────────────────────────────────────── 
        Controls.Add(splitMain);    // Fill first
        Controls.Add(pnlStatusBar); // Bottom
        Controls.Add(pnlStats);     // Top (will be below pnlStatus, pnlHeader)
        Controls.Add(pnlStatus);    // Top (will be below pnlHeader)
        Controls.Add(pnlHeader);

        ResumeLayout(false);
    }

    // ── Helpers de layout ─────────────────────────────────────────────────
    private static Button MakeButton(string text, Color back)
    {
        return new Button
        {
            Text = text, BackColor = back, ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f),
            Cursor = Cursors.Hand, FlatAppearance = { BorderSize = 0 }
        };
    }

    private static Label MakeStatLabel(string text, Point loc)
    {
        return new Label { Text = text, AutoSize = true, Location = loc, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(71, 85, 105) };
    }

    private static Panel MakeDetailHeader(string title, Color color)
    {
        var h = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = color };
        h.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Color.White });
        return h;
    } 

    private static Label AddRow(Panel p, string caption, int y)
    {
        p.Controls.Add(new Label { Text = caption, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = Color.FromArgb(71, 85, 105), Location = new Point(12, y), Size = new Size(128, 20) });
        var val = new Label { Text = "—", Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(15, 23, 42), Location = new Point(144, y), Size = new Size(300, 20), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        p.Controls.Add(val);
        return val;
    }

    private void LstAssemblies_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _assemblies.Count) return;
        e.DrawBackground();
        bool sel = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        using var bg = new SolidBrush(sel ? Color.FromArgb(219, 234, 254) : e.Index % 2 == 0 ? Color.White : Color.FromArgb(248, 250, 252));
        e.Graphics.FillRectangle(bg, e.Bounds);
        var asm = _assemblies[e.Index];
        using var fb = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        using var fs = new Font("Segoe UI", 7.5f);
        Color tc = sel ? Color.FromArgb(30, 58, 138) : Color.FromArgb(15, 23, 42);
        e.Graphics.DrawString(asm.Name, fb, new SolidBrush(tc), new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 4, e.Bounds.Width - 10, 18));
        e.Graphics.DrawString($"  {asm.TotalParts} peças  •  {asm.TotalSubAssemblies} sub-mont.  •  {asm.LoadedAt:dd/MM/yy HH:mm}", fs, new SolidBrush(Color.FromArgb(100, 116, 139)), new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 20, e.Bounds.Width - 10, 14));
        e.DrawFocusRectangle();
    }
}