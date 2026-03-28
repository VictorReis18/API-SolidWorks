# SolidWorks Assembly Manager

**SolidWorks Assembly Manager** é uma aplicação de desktop para Windows que lê, analisa e gerencia estruturas de montagens do SolidWorks. Ele extrai dados detalhados dos componentes, salva em um banco de dados local para acesso rápido e oferece ferramentas para busca, exportação de Listas de Materiais (BOM) e visualização da hierarquia da montagem.

---

## ✨ Funcionalidades

-   **Conexão com SolidWorks**: Conecta-se a uma instância em execução do SolidWorks para interagir com a montagem ativa.
-   **Leitura da Hierarquia da Montagem**: Percorre a estrutura completa de uma montagem ativa, incluindo todas as sub-montagens e peças.
-   **Banco de Dados Local Persistente**: Salva todos os dados da montagem lida em um banco de dados SQLite local, permitindo a consulta histórica e análise sem a necessidade de ter o SolidWorks aberto.
-   **Dados Detalhados dos Componentes**: Extrai um rico conjunto de propriedades para cada componente, como:
    -   Nome do Arquivo, Nome da Instância e Caminho do Arquivo.
    -   Tipo de Componente (Peça, Montagem, Chapa Metálica).
    -   Propriedades Personalizadas (Descrição, Material).
    -   Propriedades Físicas (Massa).
    -   Dados específicos da montagem (Nível na hierarquia, Configuração, Estado de Supressão).
-   **Visualização em Árvore Interativa**: Exibe a estrutura completa da montagem em uma árvore intuitiva, espelhando a árvore de projetos do FeatureManager do SolidWorks.
-   **Busca Global de Componentes**: Uma ferramenta de busca poderosa para encontrar qualquer componente em todas as montagens salvas pelo seu nome, nome da instância ou descrição.
-   **Exportação de Lista de Materiais (BOM)**: Gera uma Lista de Materiais (BOM) consolidada a partir da estrutura da montagem, agrupando peças idênticas e calculando as quantidades totais. A BOM pode ser exportada como um arquivo CSV.
-   **Exportação da Árvore em PDF**: Exporta uma representação visual em texto da hierarquia da montagem para um documento PDF.
-   **Acesso Rápido a Arquivos**:
    -   Dê um duplo-clique ou clique com o botão direito em qualquer componente na árvore para abrir seu arquivo `.sldprt` ou `.sldasm` correspondente diretamente no SolidWorks.
    -   Opção para abrir arquivos `.dxf` associados a peças de chapa metálica.

---

## 📋 Requisitos

| Requisito             | Detalhe                                      |
|-----------------------|----------------------------------------------|
| SolidWorks            | 2020 ou superior (API COM)                   |
| .NET                  | 8.0 ou superior (Windows)                    |
| Visual Studio         | 2022 (ou VS Build Tools)                    |
| NuGet Packages        | `Microsoft.Data.Sqlite`, `Dapper`           |

---

## ⚙️ Configuração do Projeto

### 1. Adicionar Referências COM do SolidWorks

No Visual Studio:
1. Clique com botão direito no projeto → **Add > COM Reference**
2. Busque por **SldWorks** e adicione
3. Busque por **SwConst** e adicione

Ou edite o `.csproj` e ajuste o GUID e versão para sua versão do SolidWorks:

```xml
<!-- SolidWorks 2023 / versão 31 -->
<COMReference Include="SldWorks">
  <Guid>{83A33D31-27C5-11CE-BFD4-00400513BB57}</Guid>
  <VersionMajor>31</VersionMajor>
  ...
</COMReference>
```

### 2. Instalar NuGet Packages

```bash
dotnet add package Microsoft.Data.Sqlite
dotnet add package Dapper
```

### 3. Build

```bash
dotnet build -c Release
```

---

## 🚀 Como Usar

1. **Abra o SolidWorks** com uma montagem (`.sldasm`) ativa
2. **Execute o SWAssemblyManager.exe**
3. Clique em **"Conectar SW"** — o status ficará verde
4. Clique em **"⬇ Ler Montagem"** para ler e salvar toda a estrutura
5. A árvore de componentes aparece à direita
6. Use a aba **"🔍 Busca Global"** para encontrar qualquer peça em qualquer montagem

---

## 🗄️ Banco de Dados

O banco SQLite fica em:
```
%AppData%\SWAssemblyManager\assemblies.db
```

### Schema

```sql
-- Montagens raiz
CREATE TABLE Assemblies (
    Id                 INTEGER PRIMARY KEY AUTOINCREMENT,
    Name               TEXT    NOT NULL,
    FilePath           TEXT    NOT NULL,
    LoadedAt           TEXT    NOT NULL,
    TotalParts         INTEGER NOT NULL,
    TotalSubAssemblies INTEGER NOT NULL
);

-- Componentes (peças e sub-montagens)
CREATE TABLE Components (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    AssemblyId    INTEGER NOT NULL REFERENCES Assemblies(Id) ON DELETE CASCADE,
    ParentId      INTEGER          REFERENCES Components(Id) ON DELETE CASCADE,
    Name          TEXT    NOT NULL,
    InstanceName  TEXT    NOT NULL,
    FilePath      TEXT,
    Type          INTEGER NOT NULL,   -- 0 = Peça, 1 = Montagem
    Level         INTEGER NOT NULL,
    Configuration TEXT,
    IsSuppressed  INTEGER NOT NULL DEFAULT 0,
    IsSheetMetal  INTEGER NOT NULL DEFAULT 0,
    Mass          REAL NOT NULL DEFAULT 0.0,
    Material      TEXT NOT NULL DEFAULT '',
    Description   TEXT NOT NULL DEFAULT ''
);
```

---

## 🏗️ Estrutura do Projeto

```
SWAssemblyManager/
├── Models/
│   └── AssemblyRecord.cs      # Entidades de dados
├── Services/
│   ├── SolidWorksService.cs   # API do SolidWorks + traversal recursivo
│   └── DatabaseService.cs     # SQLite + Dapper
├── MainForm.cs                # Lógica da UI
├── MainForm.Designer.cs       # Layout WinForms
├── Program.cs                 # Entry point
└── SWAssemblyManager.csproj
```

---

## ⚠️ Notas Importantes

- O aplicativo se conecta via **COM** ao SolidWorks já aberto — não abre o SW sozinho
- Montagens em modo **Lightweight** podem não expor todos os filhos; resolva-as antes de ler
- Componentes **suprimidos** são registrados mas marcados como tal
- Re-carregar a mesma montagem **substitui** o registro anterior (evita duplicatas)
- A plataforma deve ser **x64** (mesma que o SolidWorks)

---

## 🔧 Versões do SolidWorks e GUIDs COM

| SW Version | VersionMajor |
|------------|-------------|
| SW 2020    | 28          |
| SW 2021    | 29          |
| SW 2022    | 30          |
| SW 2023    | 31          |
| SW 2024    | 32          |
| SW 2025    | 33          |

Ajuste o `VersionMajor` no `.csproj` conforme sua versão instalada.
