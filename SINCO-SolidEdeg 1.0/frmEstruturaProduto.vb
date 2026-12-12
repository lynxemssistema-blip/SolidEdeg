Imports System.Data
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Globalization
Imports System.IO
Imports System.Net
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Windows.Forms
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq
Imports Npgsql

''' <summary>
''' SINCO - Solid Edge | Formulário de Engenharia e Estrutura de Produtos
''' Réplica fiel com 4 Pilares (SG1010, SZ1010, SG2010, SZ0010) e Árvore Completa Multinível
''' </summary>
Public Class frmEstruturaProduto
    Inherits Form

    ' =========================================================================
    ' 1. CONTROLES DA TOP BAR
    ' =========================================================================
    Private pnlTopBar As Panel
    Private lblLogo As Label
    Private lblBadgeUI As Label
    Private lblSep1 As Label
    Private lblArquivoCorrenteTitle As Label
    Private lblBadgeArquivoStatus As Label
    Private lblArquivoCorrenteValor As Label
    Private btnRefresh As Button
    Private txtBuscaERP As TextBox
    Private btnBuscarERP As Button
    Private btnGerarPDF As Button
    Private btnSalvarProtheus As Button

    ' =========================================================================
    ' 2. CONTROLES DA TABS BAR
    ' =========================================================================
    Private pnlTabsBar As Panel
    Private btnTabFormulario As Button
    Private btnSincronizarBOM As Button
    Private btnTabArvore As Button
    Private lblSubtituloVisao As Label
    Private lblBadgePecaTop As Label

    ' =========================================================================
    ' 3. CONTEÚDO PRINCIPAL (TABS)
    ' =========================================================================
    Private pnlTabContent As Panel
    Private pnlContentFormulario As Panel
    Private pnlContentArvore As Panel
    Private pnlSecaoPilares As SplitContainer

    ' =========================================================================
    ' 4. DADOS GERAIS DO PRODUTO (CABEÇALHO)
    ' =========================================================================
    Private pnlDadosGerais As Panel
    Private lblTituloDados As Label
    Private lblBadgeModo As Label
    Private btnEditarCabecalho As Button

    ' Linha 1 de campos
    Private txtTipo As TextBox
    Private txtUnidade As TextBox
    Private txtGrupo As TextBox
    Private txtNumDoc As TextBox
    Private txtRev As TextBox
    Private txtRevCliente As TextBox
    Private txtNCM As TextBox
    Private txtTituloProd As TextBox

    ' Linha 2 de campos
    Private txtDensidade As TextBox
    Private txtEspessura As TextBox
    Private txtLargura As TextBox
    Private txtComprimento As TextBox
    Private txtArea As TextBox
    Private txtPeso As TextBox
    Private txtComentarios As TextBox

    ' =========================================================================
    ' 5. PILAR 1: ÁRVORE DO PRODUTO / MATERIAIS (SG1010)
    ' =========================================================================
    Private pnlColMateriais As Panel
    Private lblBadgeQtdMateriais As Label
    Private btnEditarMateriais As Button
    Private btnInserirMateriais As Button
    Private btnExcluirMateriais As Button
    Private lblBadgePecaMateriais As Label
    Private dgvMateriais As DataGridView

    ' =========================================================================
    ' 6. PILAR 2: PRODUTO METALFISA / CLIENTE (SZ1010)
    ' =========================================================================
    Private pnlColCliente As Panel
    Private lblBadgeQtdCliente As Label
    Private btnEditarCliente As Button
    Private btnInserirCliente As Button
    Private btnExcluirCliente As Button
    Private lblBadgePecaCliente As Label
    Private dgvCliente As DataGridView

    ' =========================================================================
    ' 7. PILAR 3: OPERAÇÕES / ROTEIRO (SG2010 + SH1010)
    ' =========================================================================
    Private pnlColRoteiro As Panel
    Private lblBadgeQtdRoteiro As Label
    Private btnEditarRoteiro As Button
    Private btnInserirRoteiro As Button
    Private btnExcluirRoteiro As Button
    Private lblBadgePecaRoteiro As Label
    Private dgvRoteiro As DataGridView

    ' =========================================================================
    ' 8. PILAR 4: RESTRIÇÕES DE ENGENHARIA (SZ0010)
    ' =========================================================================
    Private pnlSecaoRestricoes As Panel
    Private lblBadgeQtdRestricoes As Label
    Private btnNovaRestricao As Button
    Private lblBadgePecaRestricao As Label
    Private dgvRestricoes As DataGridView
    Private lblSemRestricoes As Label

    ' =========================================================================
    ' 9. TAB 2: ESTRUTURA EM ÁRVORE COMPLETA (MULTINÍVEL)
    ' =========================================================================
    Private splitArvore As SplitContainer
    Private tvwArvoreBOM As TreeView
    Private dgvArvoreCompleta As DataGridView
    Private btnExpandirArvore As Button
    Private btnRecolherArvore As Button
    Private btnExportarExcelArvore As Button
    Private lblTotalNosArvore As Label

    ' =========================================================================
    ' 10. STATUS BAR
    ' =========================================================================
    Private pnlStatusBar As Panel
    Private lblStatus As Label
    Private progressBar As ProgressBar

    ' =========================================================================
    ' PROPRIEDADES E CONFIGURAÇÕES DE BANCO / API
    ' =========================================================================
    Public Property CodigoProduto As String = "MT6-5351"
    Public Property DescricaoProduto As String = ""
    Public Property DocumentoAtivoCAD As Object = Nothing
    Public Property TabelaBOMCAD As DataTable = Nothing
    Public Property IniciarSincronizacaoAutomatica As Boolean = False
    Public Property NivelAtualEstrutura As String = "01"
    Public Property AncestraisAbertos As HashSet(Of String) = Nothing
    Public Property TrilhaNavegacao As String = ""
    Private _nivelForcado As String = ""

    Private ReadOnly connStringProtheus As String = "Host=192.168.1.61;Port=5432;Username=sinco2;Password=sinco25;Database=p12prd;"
    Private ReadOnly apiProtheusBase As String = "https://192.168.1.60:47500"

    ' Cores Oficiais do Design System da Tela
    Private ReadOnly corSlate900 As Color = Color.FromArgb(15, 23, 42)
    Private ReadOnly corSlate800 As Color = Color.FromArgb(30, 41, 59)
    Private ReadOnly corSlate700 As Color = Color.FromArgb(51, 65, 85)
    Private ReadOnly corSlate600 As Color = Color.FromArgb(71, 85, 105)
    Private ReadOnly corSlate200 As Color = Color.FromArgb(226, 232, 240)
    Private ReadOnly corSlate100 As Color = Color.FromArgb(241, 245, 249)
    Private ReadOnly corSlate50 As Color = Color.FromArgb(248, 250, 252)

    Private ReadOnly corVerdeBOM As Color = Color.FromArgb(5, 150, 105)
    Private ReadOnly corVerdeFundo As Color = Color.FromArgb(236, 253, 245)

    Private ReadOnly corAmbarCliente As Color = Color.FromArgb(217, 119, 6)
    Private ReadOnly corAmbarFundo As Color = Color.FromArgb(254, 243, 199)

    Private ReadOnly corAzulRoteiro As Color = Color.FromArgb(30, 58, 138)
    Private ReadOnly corAzulFundo As Color = Color.FromArgb(239, 246, 255)

    Private ReadOnly corVermelhoRestricao As Color = Color.FromArgb(220, 38, 38)
    Private ReadOnly corVermelhoFundo As Color = Color.FromArgb(254, 242, 242)

    Public Sub New(Optional codProd As String = "MT6-5351", Optional descProd As String = "", Optional docCAD As Object = Nothing, Optional dtBom As DataTable = Nothing, Optional iniciarSincronizacaoBOM As Boolean = False, Optional nivelForcado As String = "")
        CodigoProduto = ObterCodigoProtheusLimpo(codProd)
        DescricaoProduto = If(descProd, "").Trim()
        DocumentoAtivoCAD = docCAD
        TabelaBOMCAD = dtBom
        IniciarSincronizacaoAutomatica = iniciarSincronizacaoBOM

        If Not String.IsNullOrWhiteSpace(nivelForcado) Then
            _nivelForcado = FormatarNivelSG1(nivelForcado, "01")
            NivelAtualEstrutura = _nivelForcado
        End If

        InicializarComponentes()
        ConfigurarEstilos()

        ' Extrai dados do arquivo CAD diretamente se fornecido
        TratarArquivoCADAtivo()

        If String.IsNullOrWhiteSpace(CodigoProduto) Then
            CodigoProduto = "MT6-5351"
        End If

        AncestraisAbertos = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        AncestraisAbertos.Add(CodigoProduto)

        txtBuscaERP.Text = CodigoProduto
        txtNumDoc.Text = CodigoProduto
        If Not String.IsNullOrEmpty(DescricaoProduto) Then
            txtTituloProd.Text = DescricaoProduto
        End If

        ' Carregamento automático e imediato ao exibir a janela
        AddHandler Me.Shown, Sub(s, e)
                                Application.DoEvents()
                                CarregarTodosModulos(CodigoProduto)
                            End Sub
    End Sub

    Public Shared Function FormatarNivelSG1(valor As String, Optional fallback As String = "01") As String
        Dim fb As String = If(String.IsNullOrWhiteSpace(fallback), "01", fallback.Trim())
        Dim numFb As Integer = 1
        If Integer.TryParse(fb, numFb) AndAlso numFb > 0 Then
            fb = numFb.ToString("D2")
        Else
            fb = "01"
        End If

        If String.IsNullOrWhiteSpace(valor) Then Return fb
        Dim numVal As Integer = 0
        If Integer.TryParse(valor.Trim(), numVal) AndAlso numVal > 0 Then
            Return numVal.ToString("D2")
        End If
        Return fb
    End Function

    Public Shared Function CalcularNivelInversoSG1(nivel As String) As String
        Dim s As String = FormatarNivelSG1(nivel, "01")
        Dim n As Integer = 1
        Integer.TryParse(s, n)
        Dim inv As Integer = Math.Max(0, Math.Min(99, 100 - n))
        Return inv.ToString("D2")
    End Function

    ''' <summary>
    ''' Trata o documento ativo do Solid Edge extraindo código limpo do arquivo e propriedades físicas/blank
    ''' </summary>
    Private Sub TratarArquivoCADAtivo()
        Try
            If DocumentoAtivoCAD IsNot Nothing Then
                Dim caminhoCAD As String = ""
                Try
                    caminhoCAD = DocumentoAtivoCAD.FullName
                Catch
                End Try

                If Not String.IsNullOrEmpty(caminhoCAD) Then
                    Dim nomeArquivo As String = IO.Path.GetFileName(caminhoCAD)
                    Dim codCAD As String = ObterCodigoProtheusLimpo(nomeArquivo)
                    lblArquivoCorrenteValor.Text = If(Not String.IsNullOrEmpty(codCAD), codCAD, IO.Path.GetFileNameWithoutExtension(nomeArquivo))
                    lblArquivoCorrenteValor.ForeColor = Color.FromArgb(5, 150, 105)
                    lblBadgeArquivoStatus.Text = "CAD ATIVO"
                    lblBadgeArquivoStatus.ForeColor = Color.FromArgb(5, 150, 105)
                    lblBadgeArquivoStatus.BackColor = Color.FromArgb(236, 253, 245)

                    ' Se o código fornecido estiver vazio, genérico ou marcado como (NOVO...), usa o código limpo do CAD
                    If String.IsNullOrEmpty(CodigoProduto) OrElse CodigoProduto = "MT6-5351" OrElse CodigoProduto.StartsWith("(NOVO", StringComparison.OrdinalIgnoreCase) Then
                        If Not String.IsNullOrEmpty(codCAD) Then
                            CodigoProduto = codCAD
                        End If
                    End If

                    ' Tenta extrair propriedades físicas do CAD
                    Try
                        Dim dados As New clDadosArquivoCorrente()
                        Dim reader As New SolidEdgeReaderService()
                        reader.ExtrairPropriedades(DocumentoAtivoCAD, dados)

                        If Not String.IsNullOrEmpty(dados.Titulo) AndAlso String.IsNullOrEmpty(DescricaoProduto) Then
                            DescricaoProduto = dados.Titulo
                        End If
                        If Not String.IsNullOrEmpty(dados.material) Then
                            txtDensidade.Text = dados.material
                        End If
                        If Not String.IsNullOrEmpty(dados.Espessura) Then
                            txtEspessura.Text = dados.Espessura
                        End If
                        If Not String.IsNullOrEmpty(dados.LarguraBlank) Then
                            txtLargura.Text = dados.LarguraBlank
                        End If
                        If Not String.IsNullOrEmpty(dados.ComprimentoBlank) Then
                            txtComprimento.Text = dados.ComprimentoBlank
                        End If
                        If dados.AreaPintura IsNot Nothing AndAlso IsNumeric(dados.AreaPintura) Then
                            txtArea.Text = Convert.ToDouble(dados.AreaPintura).ToString("N4")
                        End If
                        If Not String.IsNullOrEmpty(dados.Massa) Then
                            txtPeso.Text = dados.Massa
                        End If
                    Catch
                    End Try
                End If
            Else
                lblArquivoCorrenteValor.Text = "Busca Protheus Direta"
                lblArquivoCorrenteValor.ForeColor = Color.FromArgb(37, 99, 235)
                lblBadgeArquivoStatus.Text = "CONSULTA ERP"
                lblBadgeArquivoStatus.ForeColor = Color.FromArgb(71, 85, 105)
                lblBadgeArquivoStatus.BackColor = Color.FromArgb(241, 245, 249)
            End If
        Catch
        End Try
    End Sub

    ''' <summary>
    ''' Extrai o código puro do Protheus sem diretórios, sem extensões (.asm, .par, .psm, inclusive repetidas) e sem concatenações de descrição no nome do arquivo
    ''' </summary>
    Public Shared Function ObterCodigoProtheusLimpo(input As String) As String
        If String.IsNullOrWhiteSpace(input) Then Return ""
        Dim s As String = input.Trim()
        If s.StartsWith("(NOVO", StringComparison.OrdinalIgnoreCase) Then Return ""

        If s.Contains("\"c) OrElse s.Contains("/"c) Then
            s = IO.Path.GetFileName(s)
        End If

        ' Remove extensões e sufixos CAD repetidos (ex.: .asm.asm, .par, .psm, " asm")
        Dim anterior As String
        Do
            anterior = s
            s = Regex.Replace(s, "(\.(par|psm|asm|prt|dft|dwg|dxf|pdf))+$", "", RegexOptions.IgnoreCase).Trim()
            s = Regex.Replace(s, "(\s+(par|psm|asm|prt|dft))+$", "", RegexOptions.IgnoreCase).Trim()
        Loop While s <> anterior

        ' Remove sufixo concatenado após separadores padrão (ex.: MT2-2414_-_MONTAGEM_COMPLETA -> MT2-2414)
        If s.Contains("_-_") OrElse s.Contains(" - ") Then
            Dim partes = s.Split(New String() {"_-_", " - "}, StringSplitOptions.RemoveEmptyEntries)
            If partes.Length > 0 Then s = partes(0).Trim()
        End If

        ' Caso o código Protheus venha seguido de "_" ou espaço (ex.: MT2-2414_MONTAGEM)
        Dim mCod = Regex.Match(s, "^([A-Z]{2,6}[0-9A-Z]*-[0-9A-Z]+)(?:[_\s]+.*)$", RegexOptions.IgnoreCase)
        If mCod.Success Then
            s = mCod.Groups(1).Value.Trim()
        ElseIf s.Contains("_") Then
            Dim partesUnder = s.Split("_"c)
            If partesUnder.Length > 0 AndAlso Not String.IsNullOrWhiteSpace(partesUnder(0)) Then
                s = partesUnder(0).Trim()
            End If
        End If

        Return s.Trim(" "c, """"c, "'"c).ToUpper()
    End Function

    ''' <summary>
    ''' Converte texto numérico de forma ultra segura para Double, suportando tanto formato brasileiro quanto americano
    ''' </summary>
    Public Shared Function ConverterParaDecimalSeguro(valorTexto As String) As Double
        If String.IsNullOrWhiteSpace(valorTexto) Then Return 0.0
        Dim s As String = valorTexto.Trim()
        s = System.Text.RegularExpressions.Regex.Replace(s, "(?i)[^\d,\.\-]", "")
        If String.IsNullOrEmpty(s) Then Return 0.0

        If s.Contains("."c) AndAlso s.Contains(","c) Then
            Dim lastDot = s.LastIndexOf("."c)
            Dim lastComma = s.LastIndexOf(","c)
            If lastComma > lastDot Then
                s = s.Replace(".", "").Replace(",", ".")
            Else
                s = s.Replace(",", "")
            End If
        ElseIf s.Contains(","c) Then
            s = s.Replace(",", ".")
        End If

        Dim res As Double = 0.0
        Double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, res)
        Return res
    End Function

    ' =========================================================================
    ' INICIALIZAÇÃO DE COMPONENTES
    ' =========================================================================
    Private Sub InicializarComponentes()
        Me.Text = "SINCO - Solid Edge | Engenharia Protheus (SG1, SZ1, SG2, SZ0)"
        Me.Size = New Size(1340, 850)
        Me.MinimumSize = New Size(1100, 720)
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.Font = New Font("Segoe UI", 9.0!, FontStyle.Regular)
        Me.BackColor = Color.FromArgb(248, 250, 252)

        ' 1. TOP BAR
        CriarTopBar()

        ' 2. TABS BAR
        CriarTabsBar()

        ' 3. STATUS BAR
        CriarStatusBar()

        ' 4. TAB CONTENT CONTAINER
        pnlTabContent = New Panel() With {
            .Dock = DockStyle.Fill,
            .BackColor = Color.FromArgb(248, 250, 252)
        }

        ' Tab 1: Formulário Solid Edge
        CriarTabFormulario()

        ' Tab 2: Estrutura em Árvore Completa (instanciada em memória para compatibilidade, oculta da tela)
        CriarTabArvore()
        If pnlContentArvore IsNot Nothing Then
            pnlContentArvore.Visible = False
        End If

        pnlTabContent.Controls.Add(pnlContentFormulario)
        If pnlContentArvore IsNot Nothing Then
            pnlTabContent.Controls.Add(pnlContentArvore)
        End If

        Me.Controls.Add(pnlTabContent)
        Me.Controls.Add(pnlTabsBar)
        Me.Controls.Add(pnlTopBar)
        Me.Controls.Add(pnlStatusBar)
    End Sub

    ' -------------------------------------------------------------------------
    ' 1. TOP BAR
    ' -------------------------------------------------------------------------
    Private Sub CriarTopBar()
        pnlTopBar = New Panel() With {
            .Dock = DockStyle.Top,
            .Height = 52,
            .BackColor = Color.White,
            .Padding = New Padding(14, 8, 14, 8)
        }

        lblLogo = New Label() With {
            .Text = "SINCO | Engenharia Protheus",
            .Font = New Font("Segoe UI", 11.0!, FontStyle.Bold),
            .ForeColor = corSlate900,
            .Location = New Point(12, 14),
            .AutoSize = True
        }

        lblBadgeUI = New Label() With {
            .Text = "v5.2",
            .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold),
            .ForeColor = corSlate600,
            .BackColor = corSlate200,
            .Location = New Point(235, 16),
            .Size = New Size(36, 18),
            .TextAlign = ContentAlignment.MiddleCenter
        }

        lblSep1 = New Label() With {
            .Text = "|",
            .Font = New Font("Segoe UI", 11.0!),
            .ForeColor = Color.FromArgb(203, 213, 225),
            .Location = New Point(280, 14),
            .AutoSize = True
        }

        lblBadgeArquivoStatus = New Label() With {
            .Text = "CAD ATIVO",
            .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold),
            .ForeColor = Color.FromArgb(5, 150, 105),
            .BackColor = Color.FromArgb(236, 253, 245),
            .Location = New Point(296, 16),
            .Size = New Size(95, 20),
            .TextAlign = ContentAlignment.MiddleCenter
        }

        lblArquivoCorrenteValor = New Label() With {
            .Text = "MT6-5351.asm",
            .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold),
            .ForeColor = Color.FromArgb(15, 23, 42),
            .Location = New Point(400, 16),
            .AutoSize = True,
            .Cursor = Cursors.Hand
        }

        ' Botões e Busca da Direita (Adicionados na ordem da direita para esquerda)
        btnSalvarProtheus = New Button() With {
            .Text = "💾  Salvar no Protheus",
            .Dock = DockStyle.Right,
            .Width = 170,
            .BackColor = Color.FromArgb(5, 150, 105),
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnSalvarProtheus.FlatAppearance.BorderSize = 0
        AddHandler btnSalvarProtheus.Click, AddressOf btnSalvarProtheus_Click

        btnGerarPDF = New Button() With {
            .Text = "📄  Relatório PDF",
            .Dock = DockStyle.Right,
            .Width = 125,
            .BackColor = Color.White,
            .ForeColor = Color.FromArgb(220, 38, 38),
            .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnGerarPDF.FlatAppearance.BorderColor = Color.FromArgb(254, 202, 202)
        AddHandler btnGerarPDF.Click, AddressOf btnGerarPDF_Click

        btnBuscarERP = New Button() With {
            .Text = "🔍 Buscar",
            .Dock = DockStyle.Right,
            .Width = 90,
            .BackColor = Color.FromArgb(30, 41, 59),
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnBuscarERP.FlatAppearance.BorderSize = 0
        AddHandler btnBuscarERP.Click, Sub(s, e) BuscarProdutoNaTopBar()

        Dim pnlInputWrapper As New Panel() With {
            .Dock = DockStyle.Right,
            .Width = 180,
            .Padding = New Padding(6, 4, 6, 4)
        }

        txtBuscaERP = New TextBox() With {
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 9.5!, FontStyle.Bold),
            .ForeColor = Color.FromArgb(30, 41, 59),
            .CharacterCasing = CharacterCasing.Upper
        }
        AddHandler txtBuscaERP.KeyDown, Sub(s, e)
                                            If e.KeyCode = Keys.Enter Then
                                                BuscarProdutoNaTopBar()
                                                e.SuppressKeyPress = True
                                            End If
                                        End Sub

        btnRefresh = New Button() With {
            .Text = "🔄",
            .Dock = DockStyle.Right,
            .Width = 32,
            .BackColor = Color.White,
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand,
            .Font = New Font("Segoe UI", 9.0!)
        }
        btnRefresh.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225)
        AddHandler btnRefresh.Click, Sub(s, e) BuscarProdutoNaTopBar()

        pnlInputWrapper.Controls.Add(txtBuscaERP)
        pnlInputWrapper.Controls.Add(btnRefresh)

        pnlTopBar.Controls.AddRange({lblLogo, lblBadgeUI, lblSep1, lblBadgeArquivoStatus, lblArquivoCorrenteValor, pnlInputWrapper, btnBuscarERP, btnGerarPDF, btnSalvarProtheus})
    End Sub

    ' -------------------------------------------------------------------------
    ' 2. TABS BAR
    ' -------------------------------------------------------------------------
    Private Sub CriarTabsBar()
        pnlTabsBar = New Panel() With {
            .Dock = DockStyle.Top,
            .Height = 44,
            .BackColor = Color.White,
            .Padding = New Padding(12, 5, 12, 5)
        }

        btnTabFormulario = New Button() With {
            .Text = "📋  Formulário Solid Edge",
            .Location = New Point(12, 6),
            .Size = New Size(200, 32),
            .BackColor = corSlate900,
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnTabFormulario.FlatAppearance.BorderSize = 0
        AddHandler btnTabFormulario.Click, Sub(s, e) AlternarAba(True)

        btnSincronizarBOM = New Button() With {
            .Text = "🌲  Sincronizar Estrutura da BOM (CAD)",
            .Location = New Point(218, 6),
            .Size = New Size(265, 32),
            .BackColor = corVerdeBOM,
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnSincronizarBOM.FlatAppearance.BorderSize = 0
        AddHandler btnSincronizarBOM.Click, AddressOf btnSincronizarBOM_Click

        ' Instanciado internamente para evitar NullReferenceException, mantido invisível (removido da barra de abas)
        btnTabArvore = New Button() With {
            .Visible = False
        }

        lblBadgePecaTop = New Label() With {
            .Text = "MT6-5351",
            .Font = New Font("Segoe UI", 8.0!, FontStyle.Bold),
            .ForeColor = corSlate700,
            .BackColor = corSlate200,
            .Dock = DockStyle.Right,
            .Width = 85,
            .TextAlign = ContentAlignment.MiddleCenter
        }

        lblSubtituloVisao = New Label() With {
            .Text = "Duplo clique em um item da árvore abre o subnível",
            .Font = New Font("Segoe UI", 8.5!, FontStyle.Regular),
            .ForeColor = Color.FromArgb(100, 116, 139),
            .Dock = DockStyle.Right,
            .Width = 400,
            .Padding = New Padding(0, 0, 10, 0),
            .TextAlign = ContentAlignment.MiddleRight
        }

        pnlTabsBar.Controls.AddRange({btnTabFormulario, btnSincronizarBOM, lblBadgePecaTop, lblSubtituloVisao})
    End Sub

    Private Sub AlternarAba(mostrarFormulario As Boolean)
        pnlContentFormulario.Visible = True
        If pnlContentArvore IsNot Nothing Then pnlContentArvore.Visible = False

        btnTabFormulario.BackColor = corSlate900
        btnTabFormulario.ForeColor = Color.White
    End Sub

    ' -------------------------------------------------------------------------
    ' 3. TAB 1: FORMULÁRIO SOLID EDGE COM OS 4 PILARES
    ' -------------------------------------------------------------------------
    Private Sub CriarTabFormulario()
        pnlContentFormulario = New Panel() With {
            .Dock = DockStyle.Fill,
            .BackColor = Color.FromArgb(248, 250, 252),
            .Padding = New Padding(12, 10, 12, 10)
        }

        ' 1. Card Superior: DADOS GERAIS DO PRODUTO (Dock = Top, Height = 175)
        CriarCardDadosGerais()

        ' 2. SplitContainer Central para os 4 Pilares (Dock = Fill)
        pnlSecaoPilares = New SplitContainer() With {
            .Dock = DockStyle.Fill,
            .Orientation = Orientation.Horizontal,
            .SplitterWidth = 6,
            .BackColor = Color.FromArgb(226, 232, 240)
        }

        Dim tblPilares As New TableLayoutPanel() With {
            .Dock = DockStyle.Fill,
            .ColumnCount = 3,
            .RowCount = 1,
            .Margin = New Padding(0),
            .Padding = New Padding(0)
        }
        tblPilares.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 36.0!))
        tblPilares.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 32.0!))
        tblPilares.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 32.0!))

        CriarPilarMateriais()
        CriarPilarCliente()
        CriarPilarRoteiro()

        tblPilares.Controls.Add(pnlColMateriais, 0, 0)
        tblPilares.Controls.Add(pnlColCliente, 1, 0)
        tblPilares.Controls.Add(pnlColRoteiro, 2, 0)

        pnlSecaoPilares.Panel1.Controls.Add(tblPilares)
        pnlSecaoPilares.Panel1.Padding = New Padding(0, 4, 0, 4)

        ' Pilar 4: Restrições
        CriarSecaoRestricoes()
        pnlSecaoPilares.Panel2.Controls.Add(pnlSecaoRestricoes)
        pnlSecaoPilares.Panel2.Padding = New Padding(0, 4, 0, 0)

        pnlSecaoPilares.SplitterDistance = 330

        ' Adiciona primeiro o SplitContainer e depois o Header para Dock = Top ficar no topo
        pnlContentFormulario.Controls.Add(pnlSecaoPilares)
        pnlContentFormulario.Controls.Add(pnlDadosGerais)
    End Sub

    ' -------------------------------------------------------------------------
    ' CARD SUPERIOR: DADOS GERAIS DO PRODUTO
    ' -------------------------------------------------------------------------
    Private Sub CriarCardDadosGerais()
        pnlDadosGerais = New Panel() With {
            .Dock = DockStyle.Top,
            .Height = 175,
            .BackColor = Color.White,
            .Margin = New Padding(0, 0, 0, 8),
            .Padding = New Padding(12, 8, 12, 8)
        }

        Dim pnlHeaderDados As New Panel() With {.Dock = DockStyle.Top, .Height = 28}
        lblTituloDados = New Label() With {
            .Text = "📋 DADOS CADASTRAIS DO PRODUTO (PROTHEUS SB1010 & GEOMETRIA SOLID EDGE)",
            .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold),
            .ForeColor = corSlate900,
            .Location = New Point(0, 4),
            .AutoSize = True
        }

        lblBadgeModo = New Label() With {
            .Text = "CAD INTEGRADO",
            .Font = New Font("Segoe UI", 7.0!, FontStyle.Bold),
            .ForeColor = Color.FromArgb(5, 150, 105),
            .BackColor = Color.FromArgb(236, 253, 245),
            .Location = New Point(520, 4),
            .Size = New Size(125, 20),
            .TextAlign = ContentAlignment.MiddleCenter
        }

        btnEditarCabecalho = New Button() With {
            .Text = "✏️  EDITAR",
            .Dock = DockStyle.Right,
            .Width = 90,
            .BackColor = Color.White,
            .ForeColor = corSlate700,
            .Font = New Font("Segoe UI", 8.0!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnEditarCabecalho.FlatAppearance.BorderColor = corSlate200
        AddHandler btnEditarCabecalho.Click, AddressOf btnEditarCabecalho_Click

        pnlHeaderDados.Controls.AddRange({lblTituloDados, lblBadgeModo, btnEditarCabecalho})

        ' Tabela com 2 Colunas para os Grupos de Campos
        Dim tblGrupos As New TableLayoutPanel() With {
            .Dock = DockStyle.Fill,
            .ColumnCount = 2,
            .RowCount = 1,
            .Margin = New Padding(0),
            .Padding = New Padding(0)
        }
        tblGrupos.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 55.0!))
        tblGrupos.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 45.0!))

        ' GRUPO 1: Classificação Protheus (SB1010)
        Dim grpProtheusCab As New GroupBox() With {
            .Text = " Classificação Protheus (SB1010) ",
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 8.0!, FontStyle.Bold),
            .ForeColor = corSlate700,
            .Margin = New Padding(0, 2, 4, 2)
        }

        Dim lblTipo As New Label() With {.Text = "TIPO:", .Font = New Font("Segoe UI", 7.5!), .ForeColor = corSlate600, .Location = New Point(10, 18), .AutoSize = True}
        txtTipo = New TextBox() With {.Location = New Point(10, 34), .Size = New Size(48, 22), .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold), .TextAlign = HorizontalAlignment.Center, .Text = "PI"}

        Dim lblGrupo As New Label() With {.Text = "GRUPO:", .Font = New Font("Segoe UI", 7.5!), .ForeColor = corSlate600, .Location = New Point(64, 18), .AutoSize = True}
        txtGrupo = New TextBox() With {.Location = New Point(64, 34), .Size = New Size(75, 22), .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold), .TextAlign = HorizontalAlignment.Center, .Text = "MT6"}

        Dim lblUM As New Label() With {.Text = "UM:", .Font = New Font("Segoe UI", 7.5!), .ForeColor = corSlate600, .Location = New Point(145, 18), .AutoSize = True}
        txtUnidade = New TextBox() With {.Location = New Point(145, 34), .Size = New Size(48, 22), .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold), .TextAlign = HorizontalAlignment.Center, .Text = "CJ"}

        Dim lblNumDoc As New Label() With {.Text = "CÓD. PROTHEUS:", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = Color.FromArgb(3, 105, 161), .Location = New Point(199, 18), .AutoSize = True}
        txtNumDoc = New TextBox() With {.Location = New Point(199, 34), .Size = New Size(130, 22), .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold), .ForeColor = Color.FromArgb(3, 105, 161), .BackColor = Color.FromArgb(241, 245, 249), .TextAlign = HorizontalAlignment.Center, .ReadOnly = True, .Text = "MT6-5351"}

        Dim lblRev As New Label() With {.Text = "REV. MF:", .Font = New Font("Segoe UI", 7.5!), .ForeColor = corSlate600, .Location = New Point(335, 18), .AutoSize = True}
        txtRev = New TextBox() With {.Location = New Point(335, 34), .Size = New Size(52, 22), .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold), .TextAlign = HorizontalAlignment.Center, .Text = "02"}

        Dim lblRevCli As New Label() With {.Text = "REV. CLI:", .Font = New Font("Segoe UI", 7.5!), .ForeColor = corSlate600, .Location = New Point(393, 18), .AutoSize = True}
        txtRevCliente = New TextBox() With {.Location = New Point(393, 34), .Size = New Size(55, 22), .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold), .TextAlign = HorizontalAlignment.Center, .Text = "02"}

        Dim lblNCM As New Label() With {.Text = "NCM:", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corSlate600, .Location = New Point(454, 18), .AutoSize = True}
        txtNCM = New TextBox() With {.Location = New Point(454, 34), .Size = New Size(110, 22), .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold), .TextAlign = HorizontalAlignment.Center, .ReadOnly = True, .BackColor = Color.FromArgb(241, 245, 249), .ForeColor = Color.FromArgb(51, 65, 85), .Text = "00000000"}

        Dim lblTitulo As New Label() With {.Text = "TÍTULO / DESCRIÇÃO PROTHEUS:", .Font = New Font("Segoe UI", 7.5!), .ForeColor = corSlate600, .Location = New Point(10, 62), .AutoSize = True}
        txtTituloProd = New TextBox() With {.Location = New Point(10, 78), .Size = New Size(554, 22), .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold), .ForeColor = corSlate900, .Text = "TORRADOR - 02KG GOLD PLUS TESTE01", .Anchor = AnchorStyles.Left Or AnchorStyles.Right}

        grpProtheusCab.Controls.AddRange({lblTipo, txtTipo, lblGrupo, txtGrupo, lblUM, txtUnidade, lblNumDoc, txtNumDoc, lblRev, txtRev, lblRevCli, txtRevCliente, lblNCM, txtNCM, lblTitulo, txtTituloProd})

        ' GRUPO 2: Propriedades Físicas CAD & Blank
        Dim grpCadCab As New GroupBox() With {
            .Text = " Propriedades Físicas CAD & Blank (Solid Edge) ",
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 8.0!, FontStyle.Bold),
            .ForeColor = corSlate700,
            .Margin = New Padding(4, 2, 0, 2)
        }

        Dim lblDens As New Label() With {.Text = "MATERIAL:", .Font = New Font("Segoe UI", 7.5!), .ForeColor = corSlate600, .Location = New Point(10, 18), .AutoSize = True}
        txtDensidade = New TextBox() With {.Location = New Point(10, 34), .Size = New Size(100, 22), .Font = New Font("Segoe UI", 8.5!), .Text = "AÇO INOX"}

        Dim lblEsp As New Label() With {.Text = "ESPESSURA:", .Font = New Font("Segoe UI", 7.5!), .ForeColor = corSlate600, .Location = New Point(116, 18), .AutoSize = True}
        txtEspessura = New TextBox() With {.Location = New Point(116, 34), .Size = New Size(65, 22), .Font = New Font("Segoe UI", 8.5!), .TextAlign = HorizontalAlignment.Right, .Text = "0"}

        Dim lblLarg As New Label() With {.Text = "LARG. (MM):", .Font = New Font("Segoe UI", 7.5!), .ForeColor = corSlate600, .Location = New Point(187, 18), .AutoSize = True}
        txtLargura = New TextBox() With {.Location = New Point(187, 34), .Size = New Size(65, 22), .Font = New Font("Segoe UI", 8.5!), .TextAlign = HorizontalAlignment.Right, .Text = "0"}

        Dim lblComp As New Label() With {.Text = "COMPR. (MM):", .Font = New Font("Segoe UI", 7.5!), .ForeColor = corSlate600, .Location = New Point(258, 18), .AutoSize = True}
        txtComprimento = New TextBox() With {.Location = New Point(258, 34), .Size = New Size(65, 22), .Font = New Font("Segoe UI", 8.5!), .TextAlign = HorizontalAlignment.Right, .Text = "0"}

        Dim lblArea As New Label() With {.Text = "ÁREA (M²):", .Font = New Font("Segoe UI", 7.5!), .ForeColor = corSlate600, .Location = New Point(329, 18), .AutoSize = True}
        txtArea = New TextBox() With {.Location = New Point(329, 34), .Size = New Size(65, 22), .Font = New Font("Segoe UI", 8.5!), .TextAlign = HorizontalAlignment.Right, .Text = "0"}

        Dim lblPeso As New Label() With {.Text = "PESO (KG):", .Font = New Font("Segoe UI", 7.5!), .ForeColor = corSlate600, .Location = New Point(400, 18), .AutoSize = True}
        txtPeso = New TextBox() With {.Location = New Point(400, 34), .Size = New Size(70, 22), .Font = New Font("Segoe UI", 8.5!), .TextAlign = HorizontalAlignment.Right, .Text = "0"}

        Dim lblComent As New Label() With {.Text = "ACABAMENTO / COMENTÁRIOS:", .Font = New Font("Segoe UI", 7.5!), .ForeColor = corSlate600, .Location = New Point(10, 62), .AutoSize = True}
        txtComentarios = New TextBox() With {.Location = New Point(10, 78), .Size = New Size(460, 22), .Font = New Font("Segoe UI", 8.5!), .Text = "CINZA N6,5 TEXTURIZADO", .Anchor = AnchorStyles.Left Or AnchorStyles.Right}

        grpCadCab.Controls.AddRange({lblDens, txtDensidade, lblEsp, txtEspessura, lblLarg, txtLargura, lblComp, txtComprimento, lblArea, txtArea, lblPeso, txtPeso, lblComent, txtComentarios})

        tblGrupos.Controls.Add(grpProtheusCab, 0, 0)
        tblGrupos.Controls.Add(grpCadCab, 1, 0)

        pnlDadosGerais.Controls.Add(tblGrupos)
        pnlDadosGerais.Controls.Add(pnlHeaderDados)
    End Sub

    ' -------------------------------------------------------------------------
    ' PILAR 1: ÁRVORE DO PRODUTO (MATERIAIS) - SG1010
    ' -------------------------------------------------------------------------
    Private Sub CriarPilarMateriais()
        pnlColMateriais = New Panel() With {
            .Dock = DockStyle.Fill,
            .BackColor = Color.White,
            .Margin = New Padding(0, 0, 4, 0),
            .Padding = New Padding(8)
        }

        Dim pnlHeader As New Panel() With {.Dock = DockStyle.Top, .Height = 32}
        Dim lblTitulo As New Label() With {
            .Text = "ÁRVORE DO PRODUTO (MATERIAIS)",
            .Font = New Font("Segoe UI", 8.0!, FontStyle.Bold),
            .ForeColor = corVerdeBOM,
            .Location = New Point(0, 6),
            .AutoSize = True
        }

        lblBadgeQtdMateriais = New Label() With {
            .Text = "4",
            .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold),
            .ForeColor = corVerdeBOM,
            .BackColor = corVerdeFundo,
            .Location = New Point(195, 6),
            .Size = New Size(22, 18),
            .TextAlign = ContentAlignment.MiddleCenter
        }

        btnEditarMateriais = New Button() With {
            .Text = "✏️ Editar",
            .Dock = DockStyle.Right,
            .Width = 56,
            .BackColor = Color.White,
            .ForeColor = corVerdeBOM,
            .Font = New Font("Segoe UI", 7.25!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnEditarMateriais.FlatAppearance.BorderColor = Color.FromArgb(167, 243, 208)
        AddHandler btnEditarMateriais.Click, AddressOf btnEditarMateriais_Click

        btnInserirMateriais = New Button() With {
            .Text = "+ Novo",
            .Dock = DockStyle.Right,
            .Width = 58,
            .BackColor = corVerdeBOM,
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 7.25!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnInserirMateriais.FlatAppearance.BorderSize = 0
        AddHandler btnInserirMateriais.Click, AddressOf btnInserirMateriais_Click

        btnExcluirMateriais = New Button() With {
            .Text = "🗑️ Excluir",
            .Dock = DockStyle.Right,
            .Width = 64,
            .BackColor = corVermelhoFundo,
            .ForeColor = corVermelhoRestricao,
            .Font = New Font("Segoe UI", 7.25!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnExcluirMateriais.FlatAppearance.BorderColor = Color.FromArgb(254, 202, 202)
        AddHandler btnExcluirMateriais.Click, Sub(s, e) ExcluirLinhaSelecionadaMateriais()

        lblBadgePecaMateriais = New Label() With {
            .Text = "MT6-5351",
            .Dock = DockStyle.Right,
            .Width = 60,
            .Font = New Font("Segoe UI", 7.0!, FontStyle.Bold),
            .ForeColor = corVerdeBOM,
            .BackColor = corVerdeFundo,
            .TextAlign = ContentAlignment.MiddleCenter
        }

        pnlHeader.Controls.AddRange({lblTitulo, lblBadgeQtdMateriais, btnEditarMateriais, btnInserirMateriais, btnExcluirMateriais, lblBadgePecaMateriais})

        dgvMateriais = New DataGridView() With {
            .Dock = DockStyle.Fill,
            .BackgroundColor = Color.White,
            .BorderStyle = BorderStyle.None,
            .ReadOnly = True,
            .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .RowHeadersVisible = False,
            .EnableHeadersVisualStyles = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        }
        AddHandler dgvMateriais.KeyDown, Sub(s, e)
                                             If e.KeyCode = Keys.Delete Then
                                                 e.Handled = True
                                                 ExcluirLinhaSelecionadaMateriais()
                                             End If
                                         End Sub
        AddHandler dgvMateriais.CellDoubleClick, AddressOf dgvMateriais_CellDoubleClick

        Dim colNiv As New DataGridViewTextBoxColumn() With {.Name = "Nivel", .HeaderText = "NÍV.", .FillWeight = 12, .ReadOnly = True}
        colNiv.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

        Dim colCod As New DataGridViewTextBoxColumn() With {.Name = "Codigo", .HeaderText = "CÓDIGO", .FillWeight = 26}
        colCod.DefaultCellStyle.Font = New Font("Segoe UI", 8.5!, FontStyle.Bold)

        Dim colDesc As New DataGridViewTextBoxColumn() With {.Name = "Descricao", .HeaderText = "DESCRIÇÃO", .FillWeight = 42}

        Dim colQtd As New DataGridViewTextBoxColumn() With {.Name = "Qtd", .HeaderText = "QTDE", .FillWeight = 16}
        colQtd.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colQtd.DefaultCellStyle.Format = "N4"

        Dim colUM As New DataGridViewTextBoxColumn() With {.Name = "UM", .HeaderText = "UN", .FillWeight = 10}
        colUM.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

        dgvMateriais.Columns.AddRange({colNiv, colCod, colDesc, colQtd, colUM})

        pnlColMateriais.Controls.Add(dgvMateriais)
        pnlColMateriais.Controls.Add(pnlHeader)
    End Sub

    ' -------------------------------------------------------------------------
    ' PILAR 2: PRODUTO METALFISA / CLIENTE - SZ1010
    ' -------------------------------------------------------------------------
    Private Sub CriarPilarCliente()
        pnlColCliente = New Panel() With {
            .Dock = DockStyle.Fill,
            .BackColor = Color.White,
            .Margin = New Padding(4, 0, 4, 0),
            .Padding = New Padding(8)
        }

        Dim pnlHeader As New Panel() With {.Dock = DockStyle.Top, .Height = 32}
        Dim lblTitulo As New Label() With {
            .Text = "CLIENTE / METALFISA (SZ1)",
            .Font = New Font("Segoe UI", 8.0!, FontStyle.Bold),
            .ForeColor = corAmbarCliente,
            .Location = New Point(0, 6),
            .AutoSize = True
        }

        lblBadgeQtdCliente = New Label() With {
            .Text = "1",
            .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold),
            .ForeColor = corAmbarCliente,
            .BackColor = corAmbarFundo,
            .Location = New Point(155, 6),
            .Size = New Size(20, 18),
            .TextAlign = ContentAlignment.MiddleCenter
        }

        btnEditarCliente = New Button() With {
            .Text = "✏️ Editar",
            .Dock = DockStyle.Right,
            .Width = 56,
            .BackColor = Color.White,
            .ForeColor = corAmbarCliente,
            .Font = New Font("Segoe UI", 7.25!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnEditarCliente.FlatAppearance.BorderColor = Color.FromArgb(253, 230, 138)
        AddHandler btnEditarCliente.Click, AddressOf btnEditarCliente_Click

        btnInserirCliente = New Button() With {
            .Text = "+ Novo",
            .Dock = DockStyle.Right,
            .Width = 58,
            .BackColor = corAmbarCliente,
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 7.25!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnInserirCliente.FlatAppearance.BorderSize = 0
        AddHandler btnInserirCliente.Click, AddressOf btnInserirCliente_Click

        btnExcluirCliente = New Button() With {
            .Text = "🗑️ Excluir",
            .Dock = DockStyle.Right,
            .Width = 64,
            .BackColor = corVermelhoFundo,
            .ForeColor = corVermelhoRestricao,
            .Font = New Font("Segoe UI", 7.25!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnExcluirCliente.FlatAppearance.BorderColor = Color.FromArgb(254, 202, 202)
        AddHandler btnExcluirCliente.Click, Sub(s, e) ExcluirLinhaSelecionadaCliente()

        lblBadgePecaCliente = New Label() With {
            .Text = "MT6-5351",
            .Dock = DockStyle.Right,
            .Width = 58,
            .Font = New Font("Segoe UI", 7.0!, FontStyle.Bold),
            .ForeColor = corAmbarCliente,
            .BackColor = corAmbarFundo,
            .TextAlign = ContentAlignment.MiddleCenter
        }

        pnlHeader.Controls.AddRange({lblTitulo, lblBadgeQtdCliente, btnEditarCliente, btnInserirCliente, btnExcluirCliente, lblBadgePecaCliente})

        dgvCliente = New DataGridView() With {
            .Dock = DockStyle.Fill,
            .BackgroundColor = Color.White,
            .BorderStyle = BorderStyle.None,
            .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .RowHeadersVisible = False,
            .EnableHeadersVisualStyles = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        }
        AddHandler dgvCliente.KeyDown, Sub(s, e)
                                           If e.KeyCode = Keys.Delete Then
                                               e.Handled = True
                                               ExcluirLinhaSelecionadaCliente()
                                           End If
                                       End Sub

        Dim colCli As New DataGridViewTextBoxColumn() With {.Name = "Cliente", .HeaderText = "CLIENTE", .FillWeight = 24}
        Dim colNome As New DataGridViewTextBoxColumn() With {.Name = "Nome", .HeaderText = "NOME", .FillWeight = 42}
        Dim colCodCl As New DataGridViewTextBoxColumn() With {.Name = "CodCl", .HeaderText = "CÓD CL.", .FillWeight = 22}
        Dim colRev As New DataGridViewTextBoxColumn() With {.Name = "Rev", .HeaderText = "REV", .FillWeight = 12}
        colRev.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

        dgvCliente.Columns.AddRange({colCli, colNome, colCodCl, colRev})

        pnlColCliente.Controls.Add(dgvCliente)
        pnlColCliente.Controls.Add(pnlHeader)
    End Sub

    ' -------------------------------------------------------------------------
    ' PILAR 3: OPERAÇÕES / ROTEIRO - SG2010 + SH1010
    ' -------------------------------------------------------------------------
    Private Sub CriarPilarRoteiro()
        pnlColRoteiro = New Panel() With {
            .Dock = DockStyle.Fill,
            .BackColor = Color.White,
            .Margin = New Padding(4, 0, 0, 0),
            .Padding = New Padding(8)
        }

        Dim pnlHeader As New Panel() With {.Dock = DockStyle.Top, .Height = 32}
        Dim lblTitulo As New Label() With {
            .Text = "OPERAÇÕES (ROTEIRO)",
            .Font = New Font("Segoe UI", 8.0!, FontStyle.Bold),
            .ForeColor = corAzulRoteiro,
            .Location = New Point(0, 6),
            .AutoSize = True
        }

        lblBadgeQtdRoteiro = New Label() With {
            .Text = "2",
            .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold),
            .ForeColor = corAzulRoteiro,
            .BackColor = corAzulFundo,
            .Location = New Point(138, 6),
            .Size = New Size(20, 18),
            .TextAlign = ContentAlignment.MiddleCenter
        }

        btnEditarRoteiro = New Button() With {
            .Text = "✏️ Editar",
            .Dock = DockStyle.Right,
            .Width = 56,
            .BackColor = Color.White,
            .ForeColor = corAzulRoteiro,
            .Font = New Font("Segoe UI", 7.25!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnEditarRoteiro.FlatAppearance.BorderColor = Color.FromArgb(191, 219, 254)
        AddHandler btnEditarRoteiro.Click, AddressOf btnEditarRoteiro_Click

        btnInserirRoteiro = New Button() With {
            .Text = "+ Novo",
            .Dock = DockStyle.Right,
            .Width = 58,
            .BackColor = corAzulRoteiro,
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 7.25!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnInserirRoteiro.FlatAppearance.BorderSize = 0
        AddHandler btnInserirRoteiro.Click, AddressOf btnInserirRoteiro_Click

        btnExcluirRoteiro = New Button() With {
            .Text = "🗑️ Excluir",
            .Dock = DockStyle.Right,
            .Width = 64,
            .BackColor = corVermelhoFundo,
            .ForeColor = corVermelhoRestricao,
            .Font = New Font("Segoe UI", 7.25!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnExcluirRoteiro.FlatAppearance.BorderColor = Color.FromArgb(254, 202, 202)
        AddHandler btnExcluirRoteiro.Click, Sub(s, e) ExcluirLinhaSelecionadaRoteiro()

        lblBadgePecaRoteiro = New Label() With {
            .Text = "MT6-5351",
            .Dock = DockStyle.Right,
            .Width = 58,
            .Font = New Font("Segoe UI", 7.0!, FontStyle.Bold),
            .ForeColor = corAzulRoteiro,
            .BackColor = corAzulFundo,
            .TextAlign = ContentAlignment.MiddleCenter
        }

        pnlHeader.Controls.AddRange({lblTitulo, lblBadgeQtdRoteiro, btnEditarRoteiro, btnInserirRoteiro, btnExcluirRoteiro, lblBadgePecaRoteiro})

        dgvRoteiro = New DataGridView() With {
            .Dock = DockStyle.Fill,
            .BackgroundColor = Color.White,
            .BorderStyle = BorderStyle.None,
            .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .RowHeadersVisible = False,
            .EnableHeadersVisualStyles = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        }
        AddHandler dgvRoteiro.KeyDown, Sub(s, e)
                                           If e.KeyCode = Keys.Delete Then
                                               e.Handled = True
                                               ExcluirLinhaSelecionadaRoteiro()
                                           End If
                                       End Sub

        Dim colOp As New DataGridViewTextBoxColumn() With {.Name = "Operacao", .HeaderText = "OPERAÇÃO", .FillWeight = 16}
        colOp.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

        Dim colDesc As New DataGridViewTextBoxColumn() With {.Name = "Descricao", .HeaderText = "DESCRIÇÃO", .FillWeight = 42}
        Dim colRec As New DataGridViewTextBoxColumn() With {.Name = "Recurso", .HeaderText = "RECURSO", .FillWeight = 18}

        Dim colSetup As New DataGridViewTextBoxColumn() With {.Name = "Setup", .HeaderText = "SETUP (MIN)", .FillWeight = 18}
        colSetup.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colPadrao As New DataGridViewTextBoxColumn() With {.Name = "TempoPadrao", .HeaderText = "TEMPO PADRÃO", .FillWeight = 20}
        colPadrao.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvRoteiro.Columns.AddRange({colOp, colDesc, colRec, colSetup, colPadrao})

        pnlColRoteiro.Controls.Add(dgvRoteiro)
        pnlColRoteiro.Controls.Add(pnlHeader)
    End Sub

    ' -------------------------------------------------------------------------
    ' PILAR 4: RESTRIÇÕES DE ENGENHARIA - SZ0010
    ' -------------------------------------------------------------------------
    Private Sub CriarSecaoRestricoes()
        pnlSecaoRestricoes = New Panel() With {
            .Dock = DockStyle.Fill,
            .BackColor = Color.White,
            .Margin = New Padding(0),
            .Padding = New Padding(8)
        }

        Dim pnlHeader As New Panel() With {.Dock = DockStyle.Top, .Height = 32}
        Dim lblTitulo As New Label() With {
            .Text = "RESTRIÇÕES DE ENGENHARIA (SZ0)",
            .Font = New Font("Segoe UI", 8.25!, FontStyle.Bold),
            .ForeColor = corVermelhoRestricao,
            .Location = New Point(0, 6),
            .AutoSize = True
        }

        lblBadgeQtdRestricoes = New Label() With {
            .Text = "0",
            .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold),
            .ForeColor = corVermelhoRestricao,
            .BackColor = corVermelhoFundo,
            .Location = New Point(210, 6),
            .Size = New Size(22, 18),
            .TextAlign = ContentAlignment.MiddleCenter
        }

        btnNovaRestricao = New Button() With {
            .Text = "+ Nova",
            .Location = New Point(240, 4),
            .Size = New Size(65, 24),
            .BackColor = corVermelhoRestricao,
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnNovaRestricao.FlatAppearance.BorderSize = 0
        AddHandler btnNovaRestricao.Click, AddressOf btnNovaRestricao_Click

        lblBadgePecaRestricao = New Label() With {
            .Text = "MT6-5351",
            .Dock = DockStyle.Right,
            .Width = 60,
            .Font = New Font("Segoe UI", 7.0!, FontStyle.Bold),
            .ForeColor = corVermelhoRestricao,
            .BackColor = corVermelhoFundo,
            .TextAlign = ContentAlignment.MiddleCenter
        }

        pnlHeader.Controls.AddRange({lblTitulo, lblBadgeQtdRestricoes, btnNovaRestricao, lblBadgePecaRestricao})

        dgvRestricoes = New DataGridView() With {
            .Dock = DockStyle.Fill,
            .BackgroundColor = Color.White,
            .BorderStyle = BorderStyle.None,
            .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .RowHeadersVisible = False,
            .EnableHeadersVisualStyles = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        }

        Dim colItem As New DataGridViewTextBoxColumn() With {.Name = "Item", .HeaderText = "ITEM", .FillWeight = 8}
        colItem.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

        Dim colStatus As New DataGridViewTextBoxColumn() With {.Name = "Status", .HeaderText = "STATUS", .FillWeight = 10}
        colStatus.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

        Dim colResumo As New DataGridViewTextBoxColumn() With {.Name = "Resumo", .HeaderText = "RESUMO", .FillWeight = 24}
        Dim colDescRestric As New DataGridViewTextBoxColumn() With {.Name = "Descricao", .HeaderText = "DESCRIÇÃO DA RESTRIÇÃO *", .FillWeight = 32}

        Dim colRev As New DataGridViewTextBoxColumn() With {.Name = "Revisao", .HeaderText = "REVISÃO", .FillWeight = 10}
        colRev.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

        Dim colResp As New DataGridViewTextBoxColumn() With {.Name = "Responsavel", .HeaderText = "RESPONSÁVEL", .FillWeight = 14}
        Dim colDtHr As New DataGridViewTextBoxColumn() With {.Name = "UltAlteracao", .HeaderText = "ÚLT. ALTERAÇÃO", .FillWeight = 16}
        colDtHr.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

        dgvRestricoes.Columns.AddRange({colItem, colStatus, colResumo, colDescRestric, colRev, colResp, colDtHr})

        lblSemRestricoes = New Label() With {
            .Text = "Nenhuma restrição SZ0 encontrada para este produto",
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 9.5!, FontStyle.Italic),
            .ForeColor = Color.FromArgb(148, 163, 184),
            .TextAlign = ContentAlignment.MiddleCenter,
            .BackColor = Color.White,
            .Visible = False
        }

        pnlSecaoRestricoes.Controls.Add(lblSemRestricoes)
        pnlSecaoRestricoes.Controls.Add(dgvRestricoes)
        pnlSecaoRestricoes.Controls.Add(pnlHeader)
    End Sub

    ' -------------------------------------------------------------------------
    ' TAB 2: ESTRUTURA EM ÁRVORE COMPLETA (MULTINÍVEL - RECURSIVA CTE)
    ' -------------------------------------------------------------------------
    Private Sub CriarTabArvore()
        pnlContentArvore = New Panel() With {
            .Dock = DockStyle.Fill,
            .Visible = False,
            .BackColor = Color.FromArgb(248, 250, 252),
            .Padding = New Padding(12, 10, 12, 10)
        }

        Dim pnlBarraArvore As New Panel() With {.Dock = DockStyle.Top, .Height = 40, .BackColor = Color.White, .Padding = New Padding(10, 6, 10, 6)}
        Dim lblTituloArvore As New Label() With {
            .Text = "🌲  Árvore Completa Multinível (Explosão SG1010 até Nível 12)",
            .Font = New Font("Segoe UI", 9.5!, FontStyle.Bold),
            .ForeColor = corSlate900,
            .Location = New Point(10, 10),
            .AutoSize = True
        }

        lblTotalNosArvore = New Label() With {
            .Text = "41 nós no total",
            .Font = New Font("Segoe UI", 8.0!, FontStyle.Bold),
            .ForeColor = corVerdeBOM,
            .BackColor = corVerdeFundo,
            .Location = New Point(420, 10),
            .Size = New Size(110, 20),
            .TextAlign = ContentAlignment.MiddleCenter
        }

        btnExportarExcelArvore = New Button() With {
            .Text = "📊  Exportar Excel",
            .Dock = DockStyle.Right,
            .Width = 130,
            .BackColor = Color.White,
            .ForeColor = corSlate700,
            .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnExportarExcelArvore.FlatAppearance.BorderColor = corSlate200
        AddHandler btnExportarExcelArvore.Click, AddressOf btnExportarExcelArvore_Click

        btnRecolherArvore = New Button() With {
            .Text = "➖  Recolher",
            .Dock = DockStyle.Right,
            .Width = 95,
            .BackColor = Color.White,
            .ForeColor = corSlate700,
            .Font = New Font("Segoe UI", 8.5!, FontStyle.Regular),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnRecolherArvore.FlatAppearance.BorderColor = corSlate200
        AddHandler btnRecolherArvore.Click, Sub(s, e) tvwArvoreBOM.CollapseAll()

        btnExpandirArvore = New Button() With {
            .Text = "➕  Expandir Tudo",
            .Dock = DockStyle.Right,
            .Width = 120,
            .BackColor = Color.White,
            .ForeColor = corSlate700,
            .Font = New Font("Segoe UI", 8.5!, FontStyle.Regular),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        btnExpandirArvore.FlatAppearance.BorderColor = corSlate200
        AddHandler btnExpandirArvore.Click, Sub(s, e) tvwArvoreBOM.ExpandAll()

        pnlBarraArvore.Controls.AddRange({lblTituloArvore, lblTotalNosArvore, btnExpandirArvore, btnRecolherArvore, btnExportarExcelArvore})

        splitArvore = New SplitContainer() With {
            .Dock = DockStyle.Fill,
            .Orientation = Orientation.Vertical,
            .SplitterDistance = 420,
            .BackColor = corSlate200,
            .Padding = New Padding(0, 8, 0, 0)
        }

        ' TreeView à Esquerda
        tvwArvoreBOM = New TreeView() With {
            .Dock = DockStyle.Fill,
            .BorderStyle = BorderStyle.None,
            .Font = New Font("Segoe UI", 9.0!, FontStyle.Regular),
            .FullRowSelect = True,
            .ShowLines = True,
            .ShowPlusMinus = True,
            .ShowRootLines = True
        }

        ' Grid à Direita
        dgvArvoreCompleta = New DataGridView() With {
            .Dock = DockStyle.Fill,
            .BackgroundColor = Color.White,
            .BorderStyle = BorderStyle.None,
            .ReadOnly = True,
            .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .RowHeadersVisible = False,
            .EnableHeadersVisualStyles = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        }
        AddHandler dgvArvoreCompleta.CellDoubleClick, AddressOf dgvArvoreCompleta_CellDoubleClick

        Dim colLvl As New DataGridViewTextBoxColumn() With {.Name = "Level", .HeaderText = "NÍVEL", .FillWeight = 8}
        colLvl.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

        Dim colCompPai As New DataGridViewTextBoxColumn() With {.Name = "Pai", .HeaderText = "PAI", .FillWeight = 16}
        Dim colCompFilho As New DataGridViewTextBoxColumn() With {.Name = "Componente", .HeaderText = "COMPONENTE", .FillWeight = 18}
        colCompFilho.DefaultCellStyle.Font = New Font("Segoe UI", 8.5!, FontStyle.Bold)

        Dim colDescFull As New DataGridViewTextBoxColumn() With {.Name = "Descricao", .HeaderText = "DESCRIÇÃO OFICIAL", .FillWeight = 34}
        Dim colTipoFull As New DataGridViewTextBoxColumn() With {.Name = "Tipo", .HeaderText = "TIPO", .FillWeight = 8}
        colTipoFull.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

        Dim colUMFull As New DataGridViewTextBoxColumn() With {.Name = "UM", .HeaderText = "UN", .FillWeight = 7}
        colUMFull.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

        Dim colQtdFull As New DataGridViewTextBoxColumn() With {.Name = "Quantidade", .HeaderText = "QTDE ACUMULADA", .FillWeight = 15}
        colQtdFull.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colQtdFull.DefaultCellStyle.Format = "N4"

        Dim colPath As New DataGridViewTextBoxColumn() With {.Name = "Caminho", .HeaderText = "CAMINHO NA ÁRVORE", .FillWeight = 40}

        dgvArvoreCompleta.Columns.AddRange({colLvl, colCompPai, colCompFilho, colDescFull, colTipoFull, colUMFull, colQtdFull, colPath})

        splitArvore.Panel1.Controls.Add(tvwArvoreBOM)
        splitArvore.Panel2.Controls.Add(dgvArvoreCompleta)

        pnlContentArvore.Controls.Add(splitArvore)
        pnlContentArvore.Controls.Add(pnlBarraArvore)
    End Sub

    ' -------------------------------------------------------------------------
    ' STATUS BAR
    ' -------------------------------------------------------------------------
    Private Sub CriarStatusBar()
        pnlStatusBar = New Panel() With {
            .Dock = DockStyle.Bottom,
            .Height = 28,
            .BackColor = Color.White,
            .Padding = New Padding(12, 4, 12, 4)
        }

        lblStatus = New Label() With {
            .Dock = DockStyle.Fill,
            .Text = "Pronto.",
            .ForeColor = corSlate600,
            .Font = New Font("Segoe UI", 8.5!, FontStyle.Regular),
            .TextAlign = ContentAlignment.MiddleLeft
        }

        progressBar = New ProgressBar() With {
            .Dock = DockStyle.Right,
            .Width = 180,
            .Visible = False
        }

        pnlStatusBar.Controls.Add(lblStatus)
        pnlStatusBar.Controls.Add(progressBar)
    End Sub

    ' -------------------------------------------------------------------------
    ' CONFIGURAÇÃO VISUAL DE TABELAS
    ' -------------------------------------------------------------------------
    Private Sub ConfigurarEstilos()
        ' Materiais
        dgvMateriais.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249)
        dgvMateriais.ColumnHeadersDefaultCellStyle.ForeColor = corSlate700
        dgvMateriais.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 8.25!, FontStyle.Bold)
        dgvMateriais.ColumnHeadersHeight = 28
        dgvMateriais.RowTemplate.Height = 26
        dgvMateriais.GridColor = corSlate200
        dgvMateriais.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 242, 254)
        dgvMateriais.DefaultCellStyle.SelectionForeColor = corSlate900
        dgvMateriais.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252)

        ' Cliente
        dgvCliente.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249)
        dgvCliente.ColumnHeadersDefaultCellStyle.ForeColor = corSlate700
        dgvCliente.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 8.25!, FontStyle.Bold)
        dgvCliente.ColumnHeadersHeight = 28
        dgvCliente.RowTemplate.Height = 26
        dgvCliente.GridColor = corSlate200
        dgvCliente.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 242, 254)
        dgvCliente.DefaultCellStyle.SelectionForeColor = corSlate900
        dgvCliente.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252)

        ' Roteiro
        dgvRoteiro.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249)
        dgvRoteiro.ColumnHeadersDefaultCellStyle.ForeColor = corSlate700
        dgvRoteiro.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 8.25!, FontStyle.Bold)
        dgvRoteiro.ColumnHeadersHeight = 28
        dgvRoteiro.RowTemplate.Height = 26
        dgvRoteiro.GridColor = corSlate200
        dgvRoteiro.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 242, 254)
        dgvRoteiro.DefaultCellStyle.SelectionForeColor = corSlate900
        dgvRoteiro.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252)

        ' Restrições
        dgvRestricoes.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249)
        dgvRestricoes.ColumnHeadersDefaultCellStyle.ForeColor = corSlate700
        dgvRestricoes.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 8.25!, FontStyle.Bold)
        dgvRestricoes.ColumnHeadersHeight = 28
        dgvRestricoes.RowTemplate.Height = 26
        dgvRestricoes.GridColor = corSlate200
        dgvRestricoes.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 242, 254)
        dgvRestricoes.DefaultCellStyle.SelectionForeColor = corSlate900
        dgvRestricoes.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252)

        ' Árvore Completa
        If dgvArvoreCompleta IsNot Nothing Then
            dgvArvoreCompleta.ColumnHeadersDefaultCellStyle.BackColor = corSlate100
            dgvArvoreCompleta.ColumnHeadersDefaultCellStyle.ForeColor = corSlate800
            dgvArvoreCompleta.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 8.5!, FontStyle.Bold)
            dgvArvoreCompleta.ColumnHeadersHeight = 30
            dgvArvoreCompleta.RowTemplate.Height = 26
            dgvArvoreCompleta.GridColor = corSlate200
        End If
    End Sub

    ' =========================================================================
    ' CARREGAMENTO COMPLETO DE TODOS OS MÓDULOS (ESTUDO MT6-5351)
    ' =========================================================================
    Private Sub BuscarProdutoNaTopBar()
        Dim codDigitado As String = ObterCodigoProtheusLimpo(txtBuscaERP.Text)
        If String.IsNullOrWhiteSpace(codDigitado) Then Exit Sub

        ' Se o usuário buscou um novo produto manualmente na barra superior, reinicia a trilha e o nível forçado
        If Not codDigitado.Equals(CodigoProduto, StringComparison.OrdinalIgnoreCase) Then
            _nivelForcado = ""
            NivelAtualEstrutura = "01"
            TrilhaNavegacao = ""
            AncestraisAbertos = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {codDigitado}
            Me.Text = "SINCO - Solid Edge | Engenharia Protheus (SG1, SZ1, SG2, SZ0)"
            If lblSubtituloVisao IsNot Nothing Then
                lblSubtituloVisao.Text = "Duplo clique em um item da árvore abre o subnível"
            End If
        End If

        CarregarTodosModulos(codDigitado)
    End Sub

    Public Sub CarregarTodosModulos(codigo As String)
        codigo = ObterCodigoProtheusLimpo(codigo)
        If String.IsNullOrWhiteSpace(codigo) Then Exit Sub

        CodigoProduto = codigo
        txtBuscaERP.Text = codigo
        txtNumDoc.Text = codigo
        lblBadgePecaTop.Text = codigo
        lblBadgePecaMateriais.Text = codigo
        lblBadgePecaCliente.Text = codigo
        lblBadgePecaRoteiro.Text = codigo
        lblBadgePecaRestricao.Text = codigo

        Me.Cursor = Cursors.WaitCursor
        lblStatus.Text = $"Consultando Protheus para {codigo}..."
        progressBar.Visible = True
        progressBar.Value = 15
        Application.DoEvents()

        Try
            Using conn As New NpgsqlConnection(connStringProtheus)
                conn.Open()

                ' 1. SB1010 - Dados Gerais do Produto
                CarregarDadosGerais(codigo, conn)
                progressBar.Value = 35

                ' 2. SG1010 - Árvore de Materiais (Nível 1)
                CarregarMateriais(codigo, conn)
                progressBar.Value = 55

                ' 3. SZ1010 - Produto x Cliente
                CarregarProdutoCliente(codigo, conn)
                progressBar.Value = 75

                ' 4. SG2010 - Roteiro de Operações
                CarregarRoteiroOperacoes(codigo, conn)
                progressBar.Value = 85

                ' 5. SZ0010 - Restrições de Engenharia
                CarregarRestricoes(codigo, conn)
                progressBar.Value = 95

                ' 6. Total de Nós na Árvore Completa (CTE)
                AtualizarBadgeArvore(codigo, conn)
                progressBar.Value = 100
            End Using

            lblStatus.Text = $"Produto {codigo} carregado com sucesso no padrão SINCO/Protheus."

        Catch ex As Exception
            MessageBox.Show("Erro ao carregar dados do produto do Protheus: " & ex.Message, "Erro Protheus", MessageBoxButtons.OK, MessageBoxIcon.Error)
            lblStatus.Text = "Erro ao consultar Protheus."
        Finally
            Me.Cursor = Cursors.Default
            progressBar.Visible = False
            progressBar.Value = 0
        End Try
    End Sub

    ' -------------------------------------------------------------------------
    ' 1. CONSULTA SB1010 (DADOS GERAIS DO PRODUTO)
    ' -------------------------------------------------------------------------
    Private Sub CarregarDadosGerais(codigo As String, conn As NpgsqlConnection)
        Dim sql As String = "SELECT b1_cod, b1_desc, b1_tipo, b1_um, b1_grupo, b1_posipi, b1_xrevm, b1_xrevc, b1_xcoddes, b1_peso, b1_locpad " &
                            "FROM public.sb1010 " &
                            "WHERE (TRIM(b1_cod) = @Cod OR TRIM(b1_cod) = @CodPadded) " &
                            "  AND COALESCE(d_e_l_e_t_, '') NOT IN ('*', '  *') LIMIT 1;"

        Using cmd As New NpgsqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@Cod", codigo)
            cmd.Parameters.AddWithValue("@CodPadded", codigo.PadRight(15, " "c))

            Using rdr = cmd.ExecuteReader()
                If rdr.Read() Then
                    txtTipo.Text = If(IsDBNull(rdr("b1_tipo")), "PI", rdr("b1_tipo").ToString().Trim())
                    txtUnidade.Text = If(IsDBNull(rdr("b1_um")), "CJ", rdr("b1_um").ToString().Trim())
                    txtGrupo.Text = If(IsDBNull(rdr("b1_grupo")), "MT6", rdr("b1_grupo").ToString().Trim())
                    txtTituloProd.Text = If(IsDBNull(rdr("b1_desc")), "", rdr("b1_desc").ToString().Trim())

                    ' ═══════════════════════════════════════════════════════════
                    ' REGRA INVIOLÁVEL: SEMPRE prioriza os dados existentes do banco!
                    ' ═══════════════════════════════════════════════════════════
                    ' 1. Revisão MetalFisa (B1_XREVM)
                    Dim revMFBanco As String = If(IsDBNull(rdr("b1_xrevm")), "", rdr("b1_xrevm").ToString().Trim())
                    txtRev.Text = If(Not String.IsNullOrEmpty(revMFBanco), revMFBanco, "00")

                    ' 2. Revisão Cliente (B1_XREVC)
                    Dim revCliBanco As String = If(IsDBNull(rdr("b1_xrevc")), "", rdr("b1_xrevc").ToString().Trim())
                    txtRevCliente.Text = revCliBanco

                    ' 3. NCM (B1_POSIPI) - Bloqueia para edição apenas se já existe código fiscal real e válido no banco Protheus
                    Dim ncmBanco As String = If(IsDBNull(rdr("b1_posipi")), "", rdr("b1_posipi").ToString().Trim())
                    Dim ncmBancoLimpo As String = ncmBanco.Replace("."c, "").Replace("-"c, "").Trim()
                    Dim temNCMValidoNoBanco As Boolean = Not String.IsNullOrEmpty(ncmBancoLimpo) AndAlso 
                                                         ncmBancoLimpo <> "00000000" AndAlso 
                                                         ncmBancoLimpo.Replace("0"c, "").Length > 0 AndAlso 
                                                         ncmBancoLimpo.Length >= 8

                    If temNCMValidoNoBanco Then
                        txtNCM.Text = ncmBanco
                        txtNCM.ReadOnly = True
                        txtNCM.BackColor = Color.FromArgb(241, 245, 249)
                        txtNCM.ForeColor = Color.FromArgb(51, 65, 85)
                    Else
                        txtNCM.Text = If(Not String.IsNullOrEmpty(ncmBanco) AndAlso ncmBanco <> "00000000", ncmBanco, "")
                        txtNCM.ReadOnly = False
                        txtNCM.BackColor = Color.White
                        txtNCM.ForeColor = Color.FromArgb(15, 23, 42)
                    End If

                    Dim pesoVal As Double = If(IsDBNull(rdr("b1_peso")), 0, Convert.ToDouble(rdr("b1_peso")))
                    If pesoVal > 0 Then
                        txtPeso.Text = pesoVal.ToString("N3")
                    End If
                Else
                    txtNCM.Text = ""
                    txtNCM.ReadOnly = False
                    txtNCM.BackColor = Color.White
                    txtNCM.ForeColor = Color.FromArgb(15, 23, 42)
                End If
            End Using
        End Using

        ' Se a Revisão do Cliente veio vazia da SB1010, busca na amarração SZ1010
        If String.IsNullOrEmpty(txtRevCliente.Text) Then
            Try
                Dim sqlRevCli As String = "SELECT z1_revisao FROM public.sz1010 WHERE TRIM(z1_produto) = @Cod AND COALESCE(d_e_l_e_t_, '') = ' ' LIMIT 1;"
                Using cmdCli As New NpgsqlCommand(sqlRevCli, conn)
                    cmdCli.Parameters.AddWithValue("@Cod", codigo)
                    Dim cliRevObj = cmdCli.ExecuteScalar()
                    If cliRevObj IsNot Nothing AndAlso Not IsDBNull(cliRevObj) Then
                        txtRevCliente.Text = cliRevObj.ToString().Trim()
                    End If
                End Using
            Catch
            End Try
        End If
    End Sub

    ' -------------------------------------------------------------------------
    ' 2. CONSULTA SG1010 (ÁRVORE DE MATERIAIS - NÍVEL 1)
    ' -------------------------------------------------------------------------
    Private Sub CarregarMateriais(codigo As String, conn As NpgsqlConnection)
        Dim sql As String = "SELECT " &
                            "    TRIM(g.g1_niv)    AS nivel, " &
                            "    TRIM(g.g1_comp)   AS componente, " &
                            "    g.g1_quant        AS quantidade, " &
                            "    TRIM(g.g1_trt)    AS trt, " &
                            "    TRIM(b.b1_desc)   AS descricao, " &
                            "    TRIM(b.b1_um)     AS unidade, " &
                            "    TRIM(b.b1_tipo)   AS tipo " &
                            "FROM public.sg1010 g " &
                            "LEFT JOIN public.sb1010 b " &
                            "    ON TRIM(b.b1_cod) = TRIM(g.g1_comp) " &
                            "    AND COALESCE(b.d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                            "WHERE TRIM(g.g1_cod) = @Cod " &
                            "  AND COALESCE(g.d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                            "ORDER BY g.g1_niv, g.g1_comp;"

        dgvMateriais.Rows.Clear()
        Using cmd As New NpgsqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@Cod", codigo)
            Using da As New NpgsqlDataAdapter(cmd)
                Dim dt As New DataTable()
                da.Fill(dt)

                ' Define e mantém o nível uniforme da estrutura onde o usuário está
                Dim nivelUniforme As String = ""
                If Not String.IsNullOrWhiteSpace(_nivelForcado) Then
                    nivelUniforme = FormatarNivelSG1(_nivelForcado, "01")
                Else
                    For Each r As DataRow In dt.Rows
                        Dim nivDb = If(IsDBNull(r("nivel")), "", r("nivel").ToString().Trim())
                        If Not String.IsNullOrWhiteSpace(nivDb) Then
                            nivelUniforme = FormatarNivelSG1(nivDb, "01")
                            Exit For
                        End If
                    Next
                    If String.IsNullOrEmpty(nivelUniforme) Then nivelUniforme = "01"
                End If

                NivelAtualEstrutura = nivelUniforme

                For Each r As DataRow In dt.Rows
                    Dim comp = If(IsDBNull(r("componente")), "", r("componente").ToString().Trim())
                    Dim desc = If(IsDBNull(r("descricao")), "", r("descricao").ToString().Trim())
                    Dim qtd = If(IsDBNull(r("quantidade")), 1.0, Convert.ToDouble(r("quantidade")))
                    Dim um = If(IsDBNull(r("unidade")), "PC", r("unidade").ToString().Trim())

                    dgvMateriais.Rows.Add(nivelUniforme, comp, desc, qtd, um)
                Next

                lblBadgeQtdMateriais.Text = dt.Rows.Count.ToString()
            End Using
        End Using
    End Sub

    ' -------------------------------------------------------------------------
    ' 3. CONSULTA SZ1010 + SA1010 (PRODUTO X CLIENTE)
    ' -------------------------------------------------------------------------
    Private Sub CarregarProdutoCliente(codigo As String, conn As NpgsqlConnection)
        Dim sql As String = "SELECT " &
                            "    TRIM(z1.z1_cliente) AS cliente, " &
                            "    TRIM(COALESCE(a1.a1_nome, '')) AS nome, " &
                            "    TRIM(z1.z1_codcli)  AS codcli, " &
                            "    TRIM(z1.z1_revisao) AS revisao, " &
                            "    z1.r_e_c_n_o_       AS recno " &
                            "FROM public.sz1010 z1 " &
                            "LEFT JOIN public.sa1010 a1 " &
                            "    ON TRIM(a1.a1_cod) = TRIM(z1.z1_cliente) " &
                            "    AND COALESCE(a1.d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                            "WHERE TRIM(z1.z1_produto) = @Cod " &
                            "  AND COALESCE(z1.d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                            "ORDER BY z1.z1_cliente, z1.z1_codcli;"

        dgvCliente.Rows.Clear()
        Using cmd As New NpgsqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@Cod", codigo)
            Using da As New NpgsqlDataAdapter(cmd)
                Dim dt As New DataTable()
                da.Fill(dt)

                For Each r As DataRow In dt.Rows
                    Dim cli = If(IsDBNull(r("cliente")), "", r("cliente").ToString().Trim())
                    Dim nome = If(IsDBNull(r("nome")), "", r("nome").ToString().Trim())
                    Dim codcl = If(IsDBNull(r("codcli")), "S/CODIGO", r("codcli").ToString().Trim())
                    Dim rev = If(IsDBNull(r("revisao")), "02", r("revisao").ToString().Trim())
                    Dim recno As Long = If(IsDBNull(r("recno")), 0L, Convert.ToInt64(r("recno")))

                    Dim idx = dgvCliente.Rows.Add(cli, nome, codcl, rev)
                    dgvCliente.Rows(idx).Tag = recno
                Next

                lblBadgeQtdCliente.Text = dt.Rows.Count.ToString()
            End Using
        End Using
    End Sub

    ' -------------------------------------------------------------------------
    ' 4. CONSULTA SG2010 + SH1010 (OPERAÇÕES E CENTROS DE TRABALHO)
    ' -------------------------------------------------------------------------
    Private Sub CarregarRoteiroOperacoes(codigo As String, conn As NpgsqlConnection)
        Dim sql As String = "SELECT " &
                            "    TRIM(g2.g2_operac)                                          AS operacao, " &
                            "    TRIM(COALESCE(NULLIF(g2.g2_descri, ''), h1.h1_descri, '')) AS descricao, " &
                            "    TRIM(g2.g2_recurso)                                         AS recurso, " &
                            "    ROUND(g2.g2_tempad::numeric, 3)                             AS tempo, " &
                            "    COALESCE(g2.g2_setup, 0)                                    AS setup " &
                            "FROM public.sg2010 g2 " &
                            "LEFT JOIN public.sh1010 h1 " &
                            "    ON h1.h1_codigo = g2.g2_recurso " &
                            "    AND COALESCE(h1.d_e_l_e_t_, '') IN ('', ' ') " &
                            "WHERE TRIM(g2.g2_produto) = @Cod " &
                            "  AND COALESCE(g2.d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                            "  AND TRIM(g2.g2_codigo) = ( " &
                            "      SELECT MAX(TRIM(g2_sub.g2_codigo)) " &
                            "      FROM public.sg2010 g2_sub " &
                            "      WHERE TRIM(g2_sub.g2_produto) = TRIM(g2.g2_produto) " &
                            "      AND COALESCE(g2_sub.d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                            "  ) " &
                            "ORDER BY g2.g2_operac;"

        dgvRoteiro.Rows.Clear()
        Using cmd As New NpgsqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@Cod", codigo)
            Using da As New NpgsqlDataAdapter(cmd)
                Dim dt As New DataTable()
                da.Fill(dt)

                For Each r As DataRow In dt.Rows
                    Dim op = If(IsDBNull(r("operacao")), "10", r("operacao").ToString().Trim())
                    Dim desc = If(IsDBNull(r("descricao")), "", r("descricao").ToString().Trim())
                    Dim rec = If(IsDBNull(r("recurso")), "", r("recurso").ToString().Trim())
                    Dim setupVal As Double = If(IsDBNull(r("setup")), 0, Convert.ToDouble(r("setup")))
                    Dim tempoVal As Double = If(IsDBNull(r("tempo")), 1, Convert.ToDouble(r("tempo")))

                    dgvRoteiro.Rows.Add(op, desc, rec, $"{setupVal:N2} min", $"{tempoVal:N3} min")
                Next

                lblBadgeQtdRoteiro.Text = dt.Rows.Count.ToString()
            End Using
        End Using
    End Sub

    ' -------------------------------------------------------------------------
    ' 5. CONSULTA SZ0010 (RESTRIÇÕES DE ENGENHARIA COM SUPORTE A BYTEA)
    ' -------------------------------------------------------------------------
    Private Sub CarregarRestricoes(codigo As String, conn As NpgsqlConnection)
        Dim sql As String = "SELECT " &
                            "    Z0.z0_item           AS item, " &
                            "    Z0.z0_status         AS status, " &
                            "    Z0.z0_resumo         AS resumo, " &
                            "    Z0.z0_restric        AS restricao_raw, " &
                            "    Z0.z0_respons        AS responsavel, " &
                            "    Z0.z0_dtultal        AS dt_ultima_alt, " &
                            "    Z0.z0_hrultal        AS hr_ultima_alt, " &
                            "    Z0.z0_xrevm          AS revisao " &
                            "FROM public.sz0010 Z0 " &
                            "WHERE TRIM(Z0.z0_produto) = @Cod " &
                            "  AND COALESCE(Z0.d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                            "  AND COALESCE(Z0.z0_status, '') <> 'L' " &
                            "ORDER BY Z0.z0_item;"

        dgvRestricoes.Rows.Clear()
        Using cmd As New NpgsqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@Cod", codigo)
            Using da As New NpgsqlDataAdapter(cmd)
                Dim dt As New DataTable()
                da.Fill(dt)

                For Each r As DataRow In dt.Rows
                    Dim item = If(IsDBNull(r("item")), "001", r("item").ToString().Trim())
                    Dim status = If(IsDBNull(r("status")), "P", r("status").ToString().Trim())
                    Dim resumo = If(IsDBNull(r("resumo")), "", r("resumo").ToString().Trim())

                    ' Decodificação cuidadosa de bytea sem terminador nulo
                    Dim descRestricao As String = ""
                    If Not IsDBNull(r("restricao_raw")) Then
                        Dim rawBytes As Byte() = TryCast(r("restricao_raw"), Byte())
                        If rawBytes IsNot Nothing AndAlso rawBytes.Length > 0 Then
                            ' Filtra bytes \0
                            Dim cleanBytes = rawBytes.Where(Function(b) b <> 0).ToArray()
                            Dim strUtf8 = Encoding.UTF8.GetString(cleanBytes)
                            If strUtf8.Contains(ChrW(&HFFFD)) Then
                                descRestricao = Encoding.GetEncoding("ISO-8859-1").GetString(cleanBytes).Trim()
                            Else
                                descRestricao = strUtf8.Trim()
                            End If
                        End If
                    End If

                    Dim rev = If(IsDBNull(r("revisao")), "02", r("revisao").ToString().Trim())
                    Dim resp = If(IsDBNull(r("responsavel")), "ENGENHARIA", r("responsavel").ToString().Trim())
                    Dim dtAlt = If(IsDBNull(r("dt_ultima_alt")), "", r("dt_ultima_alt").ToString().Trim())
                    Dim hrAlt = If(IsDBNull(r("hr_ultima_alt")), "", r("hr_ultima_alt").ToString().Trim())
                    Dim dataHora = If(String.IsNullOrEmpty(dtAlt), "-", $"{dtAlt} {hrAlt}")

                    dgvRestricoes.Rows.Add(item, status, resumo, descRestricao, rev, resp, dataHora)
                Next

                lblBadgeQtdRestricoes.Text = dt.Rows.Count.ToString()

                ' Se vazio, mostra label amigável idêntica à imagem de referência
                If dt.Rows.Count = 0 Then
                    lblSemRestricoes.Visible = True
                    dgvRestricoes.Visible = False
                Else
                    lblSemRestricoes.Visible = False
                    dgvRestricoes.Visible = True
                End If
            End Using
        End Using
    End Sub

    ' -------------------------------------------------------------------------
    ' 6. ÁRVORE COMPLETA MULTINÍVEL (RECURSIVIDADE CTE ATÉ NÍVEL 12)
    ' -------------------------------------------------------------------------
    Private Sub AtualizarBadgeArvore(codigo As String, conn As NpgsqlConnection)
        Dim sql As String = "WITH RECURSIVE bom_tree AS ( " &
                            "  SELECT 1 as level, TRIM(g.g1_cod) as pai, TRIM(g.g1_comp) as componente, ARRAY[TRIM(g.g1_cod)] as path " &
                            "  FROM public.sg1010 g " &
                            "  WHERE TRIM(g.g1_cod) = @Cod AND COALESCE(g.d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                            "  UNION ALL " &
                            "  SELECT t.level + 1, TRIM(g.g1_cod), TRIM(g.g1_comp), t.path || TRIM(g.g1_cod) " &
                            "  FROM public.sg1010 g " &
                            "  INNER JOIN bom_tree t ON TRIM(g.g1_cod) = t.componente " &
                            "  WHERE t.level < 12 AND NOT (TRIM(g.g1_comp) = ANY(t.path)) AND COALESCE(g.d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                            ") " &
                            "SELECT COUNT(*) as total FROM bom_tree;"

        Using cmd As New NpgsqlCommand(sql, conn)
            cmd.Parameters.AddWithValue("@Cod", codigo)
            Dim totalObj = cmd.ExecuteScalar()
            Dim totalSubItens As Integer = If(totalObj IsNot Nothing, Convert.ToInt32(totalObj), 0)
            ' + 1 para o produto raiz (exatamente 41 nós para MT6-5351)
            Dim totalNos As Integer = totalSubItens + 1

            If btnTabArvore IsNot Nothing Then
                btnTabArvore.Text = $"🌲  Estrutura em Árvore Completa   {totalNos} "
            End If
            If lblTotalNosArvore IsNot Nothing Then
                lblTotalNosArvore.Text = $"{totalNos} nós no total"
            End If
        End Using
    End Sub

    Public Sub CarregarArvoreMultinivel(codigo As String)
        Try
            Me.Cursor = Cursors.WaitCursor
            lblStatus.Text = $"Explodindo árvore multinível recursiva de {codigo}..."

            Dim sql As String = "WITH RECURSIVE bom_tree AS ( " &
                                "  SELECT " &
                                "    1 as level, " &
                                "    TRIM(g.g1_cod) as pai, " &
                                "    TRIM(g.g1_comp) as componente, " &
                                "    g.g1_quant::numeric as quantidade, " &
                                "    TRIM(g.g1_trt) as trt, " &
                                "    TRIM(b.b1_desc) as descricao, " &
                                "    TRIM(b.b1_tipo) as tipo, " &
                                "    TRIM(b.b1_um) as um, " &
                                "    ARRAY[TRIM(g.g1_cod)] as path, " &
                                "    TRIM(g.g1_comp) as path_str " &
                                "  FROM public.sg1010 g " &
                                "  LEFT JOIN public.sb1010 b ON TRIM(b.b1_cod) = TRIM(g.g1_comp) AND COALESCE(b.d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                                "  WHERE TRIM(g.g1_cod) = @Cod AND COALESCE(g.d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                                "  UNION ALL " &
                                "  SELECT " &
                                "    t.level + 1, " &
                                "    TRIM(g.g1_cod), " &
                                "    TRIM(g.g1_comp), " &
                                "    (t.quantidade * g.g1_quant)::numeric, " &
                                "    TRIM(g.g1_trt), " &
                                "    TRIM(b.b1_desc), " &
                                "    TRIM(b.b1_tipo), " &
                                "    TRIM(b.b1_um), " &
                                "    t.path || TRIM(g.g1_cod), " &
                                "    t.path_str || ' > ' || TRIM(g.g1_comp) " &
                                "  FROM public.sg1010 g " &
                                "  INNER JOIN bom_tree t ON TRIM(g.g1_cod) = t.componente " &
                                "  LEFT JOIN public.sb1010 b ON TRIM(b.b1_cod) = TRIM(g.g1_comp) AND COALESCE(b.d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                                "  WHERE t.level < 12 AND NOT (TRIM(g.g1_comp) = ANY(t.path)) AND COALESCE(g.d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                                ") " &
                                "SELECT level, pai, componente, quantidade, trt, descricao, tipo, um, path_str " &
                                "FROM bom_tree " &
                                "ORDER BY path_str;"

            Using conn As New NpgsqlConnection(connStringProtheus)
                conn.Open()
                Using cmd As New NpgsqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@Cod", codigo)
                    Using da As New NpgsqlDataAdapter(cmd)
                        Dim dt As New DataTable()
                        da.Fill(dt)

                        ' 1. Popula DataGridView da Árvore
                        dgvArvoreCompleta.Rows.Clear()
                        For Each r As DataRow In dt.Rows
                            Dim lvl = Convert.ToInt32(r("level"))
                            Dim pai = r("pai").ToString().Trim()
                            Dim comp = r("componente").ToString().Trim()
                            Dim desc = If(IsDBNull(r("descricao")), "", r("descricao").ToString().Trim())
                            Dim tipo = If(IsDBNull(r("tipo")), "", r("tipo").ToString().Trim())
                            Dim um = If(IsDBNull(r("um")), "", r("um").ToString().Trim())
                            Dim qtd = If(IsDBNull(r("quantidade")), 1.0, Convert.ToDouble(r("quantidade")))
                            Dim pathStr = r("path_str").ToString().Trim()

                            dgvArvoreCompleta.Rows.Add(lvl, pai, comp, desc, tipo, um, qtd, pathStr)
                        Next

                        ' 2. Popula TreeView Hierárquico
                        tvwArvoreBOM.BeginUpdate()
                        tvwArvoreBOM.Nodes.Clear()

                        Dim rootNode As New TreeNode($"📦 [{txtTipo.Text}] {codigo} - {txtTituloProd.Text}") With {
                            .Tag = codigo
                        }
                        rootNode.NodeFont = New Font("Segoe UI", 9.0!, FontStyle.Bold)
                        tvwArvoreBOM.Nodes.Add(rootNode)

                        ' Indexador de nós para montagem em árvore rápida
                        Dim nodeMap As New Dictionary(Of String, TreeNode)(StringComparer.OrdinalIgnoreCase)
                        nodeMap(codigo) = rootNode

                        For Each r As DataRow In dt.Rows
                            Dim pai = r("pai").ToString().Trim()
                            Dim comp = r("componente").ToString().Trim()
                            Dim desc = If(IsDBNull(r("descricao")), "", r("descricao").ToString().Trim())
                            Dim tipo = If(IsDBNull(r("tipo")), "", r("tipo").ToString().Trim())
                            Dim um = If(IsDBNull(r("um")), "", r("um").ToString().Trim())
                            Dim qtd = If(IsDBNull(r("quantidade")), 1.0, Convert.ToDouble(r("quantidade")))

                            Dim textoNo As String = $"[{tipo}] {comp} - {desc} ({qtd:N4} {um})"
                            Dim childNode As New TreeNode(textoNo) With {.Tag = comp}

                            If nodeMap.ContainsKey(pai) Then
                                nodeMap(pai).Nodes.Add(childNode)
                            Else
                                rootNode.Nodes.Add(childNode)
                            End If

                            nodeMap(comp) = childNode
                        Next

                        rootNode.Expand()
                        For Each n As TreeNode In rootNode.Nodes
                            n.Expand()
                        Next
                        tvwArvoreBOM.EndUpdate()

                        If lblTotalNosArvore IsNot Nothing Then
                            lblTotalNosArvore.Text = $"{dt.Rows.Count + 1} nós no total"
                        End If
                        If btnTabArvore IsNot Nothing Then
                            btnTabArvore.Text = $"🌲  Estrutura em Árvore Completa   {dt.Rows.Count + 1} "
                        End If
                        lblStatus.Text = $"Árvore completa de {codigo} explodida com {dt.Rows.Count + 1} nós."
                    End Using
                End Using
            End Using

        Catch ex As Exception
            MessageBox.Show("Erro ao explodir árvore: " & ex.Message, "Erro Árvore", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Me.Cursor = Cursors.Default
        End Try
    End Sub

    ' =========================================================================
    ' EVENTOS E AÇÕES DOS BOTÕES
    ' =========================================================================
    Private Sub btnEditarCabecalho_Click(sender As Object, e As EventArgs)
        txtTituloProd.ReadOnly = Not txtTituloProd.ReadOnly
        txtDensidade.ReadOnly = Not txtDensidade.ReadOnly
        txtComentarios.ReadOnly = Not txtComentarios.ReadOnly
        MessageBox.Show("Modo de edição do cabeçalho alternado.", "Edição", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Sub btnEditarMateriais_Click(sender As Object, e As EventArgs)
        dgvMateriais.ReadOnly = Not dgvMateriais.ReadOnly
        dgvMateriais.AllowUserToDeleteRows = Not dgvMateriais.ReadOnly
        If Not dgvMateriais.ReadOnly AndAlso dgvMateriais.Columns.Contains("Nivel") Then
            dgvMateriais.Columns("Nivel").ReadOnly = True
        End If
        MessageBox.Show(If(dgvMateriais.ReadOnly, "Grid de Materiais bloqueado para edição.", "Grid de Materiais liberado para edição direta (e exclusão com Delete)."), "Materiais", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Sub dgvMateriais_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs)
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Exit Sub
        If Not dgvMateriais.ReadOnly AndAlso dgvMateriais.Columns(e.ColumnIndex).Name = "Qtd" Then Exit Sub

        Dim row = dgvMateriais.Rows(e.RowIndex)
        If row Is Nothing OrElse row.IsNewRow Then Exit Sub

        Dim codFilho = If(row.Cells("Codigo").Value, "").ToString().Trim()
        Dim descFilho = If(row.Cells("Descricao").Value, "").ToString().Trim()
        Dim nivLinha = If(row.Cells("Nivel").Value, NivelAtualEstrutura).ToString().Trim()
        AbrirModalFilhoRecursivo(codFilho, descFilho, nivLinha)
    End Sub

    Private Sub dgvArvoreCompleta_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs)
        If e.RowIndex < 0 Then Exit Sub
        Dim row = dgvArvoreCompleta.Rows(e.RowIndex)
        If row Is Nothing OrElse row.IsNewRow Then Exit Sub

        Dim codFilho = If(row.Cells("Componente").Value, "").ToString().Trim()
        Dim descFilho = If(row.Cells("Descricao").Value, "").ToString().Trim()
        Dim nivLinha = If(row.Cells("Level").Value, "01").ToString().Trim()
        AbrirModalFilhoRecursivo(codFilho, descFilho, nivLinha)
    End Sub

    Private Sub AbrirModalFilhoRecursivo(codFilho As String, descFilho As String, nivelDaLinhaPai As String)
        codFilho = ObterCodigoProtheusLimpo(codFilho)
        If String.IsNullOrEmpty(codFilho) Then Exit Sub

        If AncestraisAbertos Is Nothing Then
            AncestraisAbertos = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        End If
        If Not String.IsNullOrEmpty(CodigoProduto) Then
            AncestraisAbertos.Add(CodigoProduto)
        End If

        If AncestraisAbertos.Contains(codFilho) Then
            MessageBox.Show($"O produto '{codFilho}' já está aberto em um nível superior desta navegação.", "Navegação Circular Evitada", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Exit Sub
        End If

        Dim nivAtualInt As Integer = 1
        Integer.TryParse(FormatarNivelSG1(nivelDaLinhaPai, NivelAtualEstrutura), nivAtualInt)
        Dim proximoNivel As String = Math.Min(99, nivAtualInt + 1).ToString("D2")

        Using frmFilho As New frmEstruturaProduto(codFilho, descFilho, Nothing, TabelaBOMCAD, False, proximoNivel)
            frmFilho.AncestraisAbertos = New HashSet(Of String)(AncestraisAbertos, StringComparer.OrdinalIgnoreCase)
            frmFilho.AncestraisAbertos.Add(codFilho)
            frmFilho.TrilhaNavegacao = If(String.IsNullOrEmpty(TrilhaNavegacao), $"{CodigoProduto} ➔ {codFilho}", $"{TrilhaNavegacao} ➔ {codFilho}")
            frmFilho.Text = $"SINCO - Solid Edge | Nível {proximoNivel} ({frmFilho.TrilhaNavegacao})"
            If frmFilho.lblSubtituloVisao IsNot Nothing Then
                frmFilho.lblSubtituloVisao.Text = $"Nível {proximoNivel} | {frmFilho.TrilhaNavegacao}"
            End If
            frmFilho.ShowDialog(Me)
        End Using

        ' Recarrega o nível pai para refletir alterações feitas nos subníveis
        CarregarTodosModulos(CodigoProduto)
    End Sub

    Private Sub btnInserirMateriais_Click(sender As Object, e As EventArgs)
        Dim nivelPadrao As String = FormatarNivelSG1(NivelAtualEstrutura, "01")
        Dim codigosExistentes As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        For Each row As DataGridViewRow In dgvMateriais.Rows
            If row.IsNewRow Then Continue For
            If String.IsNullOrWhiteSpace(_nivelForcado) AndAlso row.Cells("Nivel").Value IsNot Nothing Then
                Dim nivExist = row.Cells("Nivel").Value.ToString().Trim()
                If Not String.IsNullOrEmpty(nivExist) Then
                    nivelPadrao = FormatarNivelSG1(nivExist, nivelPadrao)
                End If
            End If
            If row.Cells("Codigo").Value IsNot Nothing Then
                Dim codExist = row.Cells("Codigo").Value.ToString().Trim()
                If Not String.IsNullOrEmpty(codExist) Then codigosExistentes.Add(codExist)
            End If
        Next

        NivelAtualEstrutura = nivelPadrao

        Using modal As New ModalInserirComponenteSG1(connStringProtheus, CodigoProduto, nivelPadrao, codigosExistentes)
            If modal.ShowDialog(Me) = DialogResult.OK Then
                dgvMateriais.Rows.Add(
                    nivelPadrao,
                    modal.CodigoSelecionado,
                    modal.DescricaoSelecionada,
                    modal.QuantidadeInformada,
                    modal.UnidadeSelecionada
                )
                lblBadgeQtdMateriais.Text = dgvMateriais.Rows.Count.ToString()
                lblStatus.Text = $"Componente {modal.CodigoSelecionado} (Nív. {nivelPadrao} | {modal.QuantidadeInformada:N4} {modal.UnidadeSelecionada}) adicionado à estrutura."
            End If
        End Using
    End Sub

    Private Function ObterLinhaSelecionadaGrid(dgv As DataGridView) As DataGridViewRow
        If dgv Is Nothing Then Return Nothing
        If dgv.SelectedRows.Count > 0 Then
            Dim r = dgv.SelectedRows(0)
            If r IsNot Nothing AndAlso Not r.IsNewRow Then Return r
        End If
        If dgv.CurrentRow IsNot Nothing AndAlso Not dgv.CurrentRow.IsNewRow Then
            Return dgv.CurrentRow
        End If
        Return Nothing
    End Function

    Private Sub ExcluirLinhaSelecionadaGrid(dgv As DataGridView, badgeQtd As Label, nomeSecao As String, resumoItem As Func(Of DataGridViewRow, String))
        Dim row = ObterLinhaSelecionadaGrid(dgv)
        If row Is Nothing Then
            MessageBox.Show($"Selecione uma linha em {nomeSecao} para excluir.", "Nenhuma Linha Selecionada", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Exit Sub
        End If

        Dim descItem = resumoItem(row)
        Dim conf = MessageBox.Show(
            $"Deseja excluir {descItem} de {nomeSecao}?" & vbCrLf & vbCrLf &
            "Observação: para efetivar a exclusão lógica (d_e_l_e_t_ = '*') no Protheus, clique em '💾 Salvar no Protheus'.",
            $"Excluir de {nomeSecao}", MessageBoxButtons.YesNo, MessageBoxIcon.Question)

        If conf <> DialogResult.Yes Then Exit Sub

        dgv.Rows.Remove(row)
        If badgeQtd IsNot Nothing Then badgeQtd.Text = dgv.Rows.Count.ToString()
        lblStatus.Text = $"{descItem} removido(a) de {nomeSecao}. Clique em 'Salvar no Protheus' para gravar no ERP."
    End Sub

    Private Sub ExcluirLinhaSelecionadaMateriais()
        ExcluirLinhaSelecionadaGrid(dgvMateriais, lblBadgeQtdMateriais, "Árvore do Produto (SG1010)",
                                    Function(r) $"o componente '{If(r.Cells("Codigo").Value, "").ToString().Trim()}'")
    End Sub

    Private Sub ExcluirLinhaSelecionadaCliente()
        ExcluirLinhaSelecionadaGrid(dgvCliente, lblBadgeQtdCliente, "Produto MetalFisa/Cliente (SZ1010)",
                                    Function(r) $"o vínculo '{If(r.Cells("Cliente").Value, "").ToString().Trim()} / {If(r.Cells("CodCl").Value, "").ToString().Trim()}'")
    End Sub

    Private Sub ExcluirLinhaSelecionadaRoteiro()
        ExcluirLinhaSelecionadaGrid(dgvRoteiro, lblBadgeQtdRoteiro, "Operações / Roteiro (SG2010)",
                                    Function(r) $"a operação '{If(r.Cells("Operacao").Value, "").ToString().Trim()} - {If(r.Cells("Descricao").Value, "").ToString().Trim()}'")
    End Sub

    Private Sub btnEditarCliente_Click(sender As Object, e As EventArgs)
        dgvCliente.ReadOnly = Not dgvCliente.ReadOnly
        dgvCliente.AllowUserToDeleteRows = Not dgvCliente.ReadOnly
        MessageBox.Show(If(dgvCliente.ReadOnly, "Grid de Clientes bloqueado.", "Grid de Clientes liberado para edição (e exclusão com Delete)."), "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Sub btnInserirCliente_Click(sender As Object, e As EventArgs)
        Dim chavesExistentes As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each row As DataGridViewRow In dgvCliente.Rows
            If row.IsNewRow Then Continue For
            Dim c = If(row.Cells("Cliente").Value, "").ToString().Trim().PadLeft(8, "0"c)
            Dim codC = If(row.Cells("CodCl").Value, "").ToString().Trim().ToUpper()
            Dim rv = If(row.Cells("Rev").Value, "").ToString().Trim().ToUpper()
            If Not String.IsNullOrEmpty(c) Then
                chavesExistentes.Add($"{c}|{codC}|{rv}")
            End If
        Next

        Dim revPadrao As String = If(Not String.IsNullOrWhiteSpace(txtRevCliente.Text), txtRevCliente.Text.Trim(), "00")

        Using modal As New ModalInserirClienteSZ1(connStringProtheus, CodigoProduto, revPadrao, chavesExistentes)
            If modal.ShowDialog(Me) = DialogResult.OK Then
                Dim idx = dgvCliente.Rows.Add(
                    modal.ClienteSelecionado,
                    modal.NomeClienteSelecionado,
                    modal.CodigoNoClienteInformado,
                    modal.RevisaoClienteInformada
                )
                dgvCliente.Rows(idx).Tag = 0L
                lblBadgeQtdCliente.Text = dgvCliente.Rows.Count.ToString()
                lblStatus.Text = $"Vínculo com cliente {modal.ClienteSelecionado} ({modal.NomeClienteSelecionado}) adicionado."
            End If
        End Using
    End Sub

    Private Sub btnEditarRoteiro_Click(sender As Object, e As EventArgs)
        dgvRoteiro.ReadOnly = Not dgvRoteiro.ReadOnly
        dgvRoteiro.AllowUserToDeleteRows = Not dgvRoteiro.ReadOnly
        MessageBox.Show(If(dgvRoteiro.ReadOnly, "Grid de Roteiro bloqueado.", "Grid de Roteiro liberado para edição (e exclusão com Delete)."), "Roteiro", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Sub btnInserirRoteiro_Click(sender As Object, e As EventArgs)
        Dim proxOp As Integer = 10
        Dim opsExistentes As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each row As DataGridViewRow In dgvRoteiro.Rows
            If row.IsNewRow OrElse row.Cells("Operacao").Value Is Nothing Then Continue For
            Dim opStr = row.Cells("Operacao").Value.ToString().Trim().PadLeft(2, "0"c)
            opsExistentes.Add(opStr)
            Dim valOp As Integer
            If Integer.TryParse(opStr, valOp) Then
                If valOp >= proxOp Then proxOp = valOp + 10
            End If
        Next

        Using modal As New ModalInserirRoteiroSG2(connStringProtheus, CodigoProduto, proxOp.ToString("D2"), opsExistentes)
            If modal.ShowDialog(Me) = DialogResult.OK Then
                dgvRoteiro.Rows.Add(
                    modal.OperacaoInformada,
                    modal.DescricaoInformada,
                    modal.RecursoSelecionado,
                    $"{modal.SetupMinutos:N2} min",
                    $"{modal.TempoPadraoMinutos:N3} min"
                )
                lblBadgeQtdRoteiro.Text = dgvRoteiro.Rows.Count.ToString()
                lblStatus.Text = $"Operação {modal.OperacaoInformada} ({modal.DescricaoInformada} - {modal.RecursoSelecionado}) adicionada ao roteiro."
            End If
        End Using
    End Sub

    Private Sub btnNovaRestricao_Click(sender As Object, e As EventArgs)
        Dim resumo = InputBox("Título / Resumo da Restrição Técnica (máx 40 caracteres):", "Nova Restrição de Engenharia (SZ0)", "")
        If String.IsNullOrWhiteSpace(resumo) Then Exit Sub
        resumo = resumo.Trim()
        If resumo.Length > 40 Then resumo = resumo.Substring(0, 40)

        Dim desc = InputBox("Descrição Técnica Detalhada:", "Detalhes da Restrição", "")
        If desc Is Nothing Then desc = ""
        desc = desc.Trim()

        ' Calcula próximo número sequencial (001, 002, 003...)
        Dim proxItem As Integer = 1
        For Each row As DataGridViewRow In dgvRestricoes.Rows
            If Not row.IsNewRow AndAlso row.Cells("Item").Value IsNot Nothing Then
                Dim valIt As Integer
                If Integer.TryParse(row.Cells("Item").Value.ToString().Trim(), valIt) Then
                    If valIt >= proxItem Then proxItem = valIt + 1
                End If
            End If
        Next

        Dim itemSeq As String = proxItem.ToString("D3")
        Dim revProd As String = If(Not String.IsNullOrEmpty(txtRev.Text), txtRev.Text.Trim(), "00")

        dgvRestricoes.Rows.Add(itemSeq, "P", resumo, desc, revProd, "ENGENHARIA", DateTime.Now.ToString("yyyyMMdd HH:mm"))
        lblBadgeQtdRestricoes.Text = dgvRestricoes.Rows.Count.ToString()
        lblSemRestricoes.Visible = False
        dgvRestricoes.Visible = True
        lblStatus.Text = $"Restrição {itemSeq} ({resumo}) registrada."
    End Sub

    Private Sub btnGerarPDF_Click(sender As Object, e As EventArgs)
        MessageBox.Show($"Gerando relatório técnico e ficha de produto para {CodigoProduto}...", "PDF SINCO", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Sub btnExportarExcelArvore_Click(sender As Object, e As EventArgs)
        Try
            Dim sfd As New SaveFileDialog() With {
                .Filter = "Arquivo CSV (*.csv)|*.csv",
                .FileName = $"Estrutura_{CodigoProduto}_{DateTime.Now:yyyyMMdd}.csv"
            }
            If sfd.ShowDialog() = DialogResult.OK Then
                Dim sb As New StringBuilder()
                sb.AppendLine("Nível;Pai;Componente;Descrição;Tipo;UM;Quantidade;Caminho")
                For Each r As DataGridViewRow In dgvArvoreCompleta.Rows
                    If r.IsNewRow Then Continue For
                    sb.AppendLine($"{r.Cells("Level").Value};{r.Cells("Pai").Value};{r.Cells("Componente").Value};""{r.Cells("Descricao").Value}"";{r.Cells("Tipo").Value};{r.Cells("UM").Value};{r.Cells("Quantidade").Value};""{r.Cells("Caminho").Value}""")
                Next
                File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8)
                MessageBox.Show("Estrutura exportada com sucesso!", "Exportação Concluída", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
        Catch ex As Exception
            MessageBox.Show("Erro ao exportar: " & ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    ' =========================================================================
    ' GRAVAÇÃO INTEGRADA NO PROTHEUS VIA API REST TLPP
    ' =========================================================================
    Private Sub btnSalvarProtheus_Click(sender As Object, e As EventArgs)
        If dgvMateriais IsNot Nothing Then dgvMateriais.EndEdit()
        If dgvCliente IsNot Nothing Then dgvCliente.EndEdit()
        If dgvRoteiro IsNot Nothing Then dgvRoteiro.EndEdit()

        Dim conf As DialogResult = MessageBox.Show(
            $"Deseja sincronizar e gravar a engenharia completa de {CodigoProduto} no TOTVS Protheus?" & vbCrLf & vbCrLf &
            $"• Árvore de Materiais (SG1010): {dgvMateriais.Rows.Count} itens" & vbCrLf &
            $"• Amarração Cliente (SZ1010): {dgvCliente.Rows.Count} vínculos" & vbCrLf &
            $"• Roteiro Produtivo (SG2010): {dgvRoteiro.Rows.Count} operações" & vbCrLf &
            $"• Restrições (SZ0010): {dgvRestricoes.Rows.Count} itens",
            "Confirmar Gravação Protheus", MessageBoxButtons.YesNo, MessageBoxIcon.Question)

        If conf <> DialogResult.Yes Then Exit Sub

        progressBar.Visible = True
        progressBar.Value = 10
        lblStatus.Text = "Autenticando no Protheus TLPP..."
        Me.Cursor = Cursors.WaitCursor
        Application.DoEvents()

        Try
            ' 1. Obter Token OAuth2
            Dim accessToken As String = ObterTokenProtheus(apiProtheusBase)

            progressBar.Value = 35
            lblStatus.Text = "Enviando Estrutura de Materiais (SG1010)..."
            Application.DoEvents()

            ' 3. Gravar Estrutura BOM (SG1010)
            SalvarEstruturaBOM(accessToken)
            progressBar.Value = 70

            ' 4. Gravar Produto x Cliente (SZ1010)
            SalvarProdutoCliente(accessToken)
            progressBar.Value = 85

            ' 5. Gravar Roteiro (SG2010)
            SalvarRoteiroProdutivo(accessToken)
            progressBar.Value = 100

            ' 6. Recarrega os módulos do banco Protheus para refletir o estado persistido
            CarregarTodosModulos(CodigoProduto)

            lblStatus.Text = "Engenharia sincronizada com sucesso no Protheus!"
            MessageBox.Show($"✅ Produto {CodigoProduto} e módulos de engenharia salvos com sucesso no Protheus!", "Protheus Sincronizado", MessageBoxButtons.OK, MessageBoxIcon.Information)

        Catch ex As Exception
            MessageBox.Show("Erro ao enviar dados para a API do Protheus: " & ex.Message, "Erro Protheus", MessageBoxButtons.OK, MessageBoxIcon.Error)
            lblStatus.Text = "Erro na gravação Protheus."
        Finally
            Me.Cursor = Cursors.Default
            progressBar.Visible = False
            progressBar.Value = 0
        End Try
    End Sub

    Private Sub SalvarEstruturaBOM(token As String)
        ' 1. Consulta estado atual da estrutura SG1010 no Protheus para calcular o diff (INCLUIR / ALTERAR / EXCLUIR)
        Dim existentes As New Dictionary(Of String, (Quantidade As Double, Trt As String, Perda As Double, Ini As String, Fim As String))(StringComparer.OrdinalIgnoreCase)

        Using conn As New NpgsqlConnection(connStringProtheus)
            conn.Open()
            Dim sql As String = "SELECT TRIM(g1_comp) AS componente, " &
                                "       g1_quant AS quantidade, " &
                                "       COALESCE(g1_trt, '   ') AS trt, " &
                                "       COALESCE(g1_perda, 0) AS perda, " &
                                "       TRIM(COALESCE(g1_ini, '19000101')) AS ini, " &
                                "       TRIM(COALESCE(g1_fim, '20491231')) AS fim " &
                                "FROM public.sg1010 " &
                                "WHERE TRIM(g1_cod) = @Cod " &
                                "  AND COALESCE(d_e_l_e_t_, '') NOT IN ('*', '  *');"
            Using cmd As New NpgsqlCommand(sql, conn)
                cmd.Parameters.AddWithValue("@Cod", CodigoProduto)
                Using rdr = cmd.ExecuteReader()
                    While rdr.Read()
                        Dim compDb = If(IsDBNull(rdr("componente")), "", rdr("componente").ToString().Trim().ToUpper())
                        If String.IsNullOrEmpty(compDb) Then Continue While
                        Dim qtdDb As Double = If(IsDBNull(rdr("quantidade")), 1.0, Convert.ToDouble(rdr("quantidade")))
                        Dim trtDb As String = If(IsDBNull(rdr("trt")), "   ", rdr("trt").ToString())
                        trtDb = trtDb.PadRight(3, " "c).Substring(0, 3)
                        Dim perdaDb As Double = If(IsDBNull(rdr("perda")), 0.0, Convert.ToDouble(rdr("perda")))
                        Dim iniDb As String = If(IsDBNull(rdr("ini")), "", rdr("ini").ToString().Trim())
                        If String.IsNullOrEmpty(iniDb) Then iniDb = "19000101"
                        Dim fimDb As String = If(IsDBNull(rdr("fim")), "", rdr("fim").ToString().Trim())
                        If String.IsNullOrEmpty(fimDb) Then fimDb = "20491231"

                        If Not existentes.ContainsKey(compDb) Then
                            existentes(compDb) = (qtdDb, trtDb, perdaDb, iniDb, fimDb)
                        End If
                    End While
                End Using
            End Using
        End Using

        Dim noper As Integer = If(existentes.Count = 0, 3, 4)
        Dim nivPai As String = FormatarNivelSG1(NivelAtualEstrutura, "01")
        Dim nivInvPai As String = CalcularNivelInversoSG1(nivPai)
        Dim compsNoGrid As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim arrEstrutura As New JArray()

        ' 2. Identifica componentes incluídos ou alterados no grid
        For Each r As DataGridViewRow In dgvMateriais.Rows
            If r.IsNewRow Then Continue For
            Dim comp = If(r.Cells("Codigo").Value, "").ToString().Trim().ToUpper()
            If String.IsNullOrEmpty(comp) Then Continue For
            compsNoGrid.Add(comp)

            Dim qtd As Double = ConverterParaDecimalSeguro(If(r.Cells("Qtd").Value, "1").ToString())
            If qtd <= 0 Then qtd = 1.0

            If Not existentes.ContainsKey(comp) Then
                Dim item As New JObject()
                item("G1_COD") = CodigoProduto
                item("G1_COMP") = comp
                item("G1_TRT") = "   "
                item("G1_QUANT") = qtd
                item("G1_PERDA") = 0
                item("G1_INI") = "19000101"
                item("G1_FIM") = "20491231"
                item("G1_NIV") = nivPai
                item("G1_NIVINV") = nivInvPai
                item("OPCAO") = "INCLUIR"
                arrEstrutura.Add(item)
            Else
                Dim orig = existentes(comp)
                If Math.Abs(qtd - orig.Quantidade) > 0.00001 Then
                    Dim item As New JObject()
                    item("G1_COD") = CodigoProduto
                    item("G1_COMP") = comp
                    item("G1_TRT") = orig.Trt
                    item("G1_QUANT") = qtd
                    item("G1_PERDA") = orig.Perda
                    item("G1_INI") = orig.Ini
                    item("G1_FIM") = orig.Fim
                    item("G1_NIV") = nivPai
                    item("G1_NIVINV") = nivInvPai
                    item("OPCAO") = "ALTERAR"
                    arrEstrutura.Add(item)
                End If
            End If
        Next

        ' 3. Identifica componentes removidos do grid
        For Each kv In existentes
            If Not compsNoGrid.Contains(kv.Key) Then
                Dim item As New JObject()
                item("G1_COD") = CodigoProduto
                item("G1_COMP") = kv.Key
                item("G1_TRT") = kv.Value.Trt
                item("G1_QUANT") = kv.Value.Quantidade
                item("G1_PERDA") = kv.Value.Perda
                item("G1_INI") = kv.Value.Ini
                item("G1_FIM") = kv.Value.Fim
                item("G1_NIV") = nivPai
                item("G1_NIVINV") = nivInvPai
                item("OPCAO") = "EXCLUIR"
                arrEstrutura.Add(item)
            End If
        Next

        If arrEstrutura.Count = 0 Then Exit Sub

        Dim root As New JObject()
        Dim dataObj As New JObject()
        dataObj("NOPER") = noper
        dataObj("EMPRESA") = "01"
        dataObj("CFILANT") = "0101"
        dataObj("G1_COD") = CodigoProduto
        dataObj("G1_QUANT") = 1.0
        dataObj("AUTOREV") = False
        dataObj("estrutura") = arrEstrutura
        root("data") = dataObj

        EnviarPostApi($"{apiProtheusBase}/estrutura-produtos/editar", root.ToString(Formatting.None), token)
    End Sub

    Private Sub SalvarProdutoCliente(token As String)
        Dim existentesPorRecno As New Dictionary(Of Long, (Cliente As String, Loja As String, CodCli As String, Revisao As String, DescCli As String))()
        Using conn As New NpgsqlConnection(connStringProtheus)
            conn.Open()
            Dim sql As String = "SELECT TRIM(z1_cliente) AS cliente, " &
                                "       TRIM(COALESCE(z1_loja, '0001')) AS loja, " &
                                "       TRIM(COALESCE(z1_codcli, '')) AS codcli, " &
                                "       TRIM(COALESCE(z1_revisao, '')) AS revisao, " &
                                "       TRIM(COALESCE(z1_desccli, '')) AS desccli, " &
                                "       r_e_c_n_o_ AS recno " &
                                "FROM public.sz1010 " &
                                "WHERE TRIM(z1_produto) = @Cod " &
                                "  AND COALESCE(d_e_l_e_t_, '') NOT IN ('*', '  *');"
            Using cmd As New NpgsqlCommand(sql, conn)
                cmd.Parameters.AddWithValue("@Cod", CodigoProduto)
                Using rdr = cmd.ExecuteReader()
                    While rdr.Read()
                        Dim recnoDb As Long = If(IsDBNull(rdr("recno")), 0L, Convert.ToInt64(rdr("recno")))
                        If recnoDb <= 0 Then Continue While
                        Dim cliDb = If(IsDBNull(rdr("cliente")), "", rdr("cliente").ToString().Trim())
                        If String.IsNullOrEmpty(cliDb) Then Continue While
                        Dim cliKey = cliDb.PadLeft(8, "0"c)
                        Dim lojaDb = If(IsDBNull(rdr("loja")), "0001", rdr("loja").ToString().Trim())
                        If String.IsNullOrEmpty(lojaDb) Then lojaDb = "0001"
                        Dim codCliDb = If(IsDBNull(rdr("codcli")), "", rdr("codcli").ToString().Trim())
                        Dim revDb = If(IsDBNull(rdr("revisao")), "", rdr("revisao").ToString().Trim())
                        Dim descCliDb = If(IsDBNull(rdr("desccli")), "", rdr("desccli").ToString().Trim())
                        existentesPorRecno(recnoDb) = (cliKey, lojaDb, codCliDb, revDb, descCliDb)
                    End While
                End Using
            End Using
        End Using

        If dgvCliente.Rows.Count = 0 AndAlso existentesPorRecno.Count = 0 Then Exit Sub

        Dim recnosPresentesNoGrid As New HashSet(Of Long)()
        Dim arrIncluir As New JArray()
        Dim arrAlterar As New JArray()
        Dim arrExcluir As New JArray()

        For Each r As DataGridViewRow In dgvCliente.Rows
            If r.IsNewRow Then Continue For
            Dim cli = If(r.Cells("Cliente").Value, "").ToString().Trim()
            Dim codcl = If(r.Cells("CodCl").Value, "").ToString().Trim().ToUpper()
            Dim rev = If(r.Cells("Rev").Value, "00").ToString().Trim().ToUpper()
            If String.IsNullOrEmpty(cli) Then Continue For

            Dim cliKey = cli.PadLeft(8, "0"c)
            Dim recnoLinha As Long = 0L
            If r.Tag IsNot Nothing AndAlso IsNumeric(r.Tag) Then
                recnoLinha = Convert.ToInt64(r.Tag)
            End If

            If recnoLinha > 0 AndAlso existentesPorRecno.ContainsKey(recnoLinha) Then
                recnosPresentesNoGrid.Add(recnoLinha)
                Dim orig = existentesPorRecno(recnoLinha)
                If Not String.Equals(cliKey, orig.Cliente, StringComparison.OrdinalIgnoreCase) OrElse
                   Not String.Equals(codcl, orig.CodCli, StringComparison.OrdinalIgnoreCase) OrElse
                   Not String.Equals(rev, orig.Revisao, StringComparison.OrdinalIgnoreCase) Then
                    Dim item As New JObject()
                    item("RECNO") = recnoLinha
                    item("Z1_CLIENTE") = cliKey
                    item("Z1_LOJA") = orig.Loja
                    item("Z1_PRODUTO") = CodigoProduto
                    item("Z1_CODCLI") = codcl
                    item("Z1_DESCCLI") = txtTituloProd.Text.Trim()
                    item("Z1_REVISAO") = rev
                    arrAlterar.Add(item)
                End If
            Else
                Dim matchDb = existentesPorRecno.FirstOrDefault(Function(kv) Not recnosPresentesNoGrid.Contains(kv.Key) AndAlso
                                                                           String.Equals(kv.Value.Cliente, cliKey, StringComparison.OrdinalIgnoreCase) AndAlso
                                                                           String.Equals(kv.Value.CodCli, codcl, StringComparison.OrdinalIgnoreCase))
                If matchDb.Key > 0 Then
                    recnosPresentesNoGrid.Add(matchDb.Key)
                    If Not String.Equals(rev, matchDb.Value.Revisao, StringComparison.OrdinalIgnoreCase) Then
                        Dim item As New JObject()
                        item("RECNO") = matchDb.Key
                        item("Z1_CLIENTE") = cliKey
                        item("Z1_LOJA") = matchDb.Value.Loja
                        item("Z1_PRODUTO") = CodigoProduto
                        item("Z1_CODCLI") = codcl
                        item("Z1_DESCCLI") = txtTituloProd.Text.Trim()
                        item("Z1_REVISAO") = rev
                        arrAlterar.Add(item)
                    End If
                Else
                    Dim item As New JObject()
                    item("Z1_CLIENTE") = cliKey
                    item("Z1_LOJA") = "0001"
                    item("Z1_PRODUTO") = CodigoProduto
                    item("Z1_CODCLI") = codcl
                    item("Z1_DESCCLI") = txtTituloProd.Text.Trim()
                    item("Z1_REVISAO") = rev
                    arrIncluir.Add(item)
                End If
            End If
        Next

        For Each kv In existentesPorRecno
            If Not recnosPresentesNoGrid.Contains(kv.Key) Then
                Dim item As New JObject()
                item("RECNO") = kv.Key
                item("Z1_CLIENTE") = kv.Value.Cliente
                item("Z1_LOJA") = kv.Value.Loja
                item("Z1_PRODUTO") = CodigoProduto
                item("Z1_CODCLI") = kv.Value.CodCli
                item("Z1_DESCCLI") = If(Not String.IsNullOrEmpty(kv.Value.DescCli), kv.Value.DescCli, txtTituloProd.Text.Trim())
                item("Z1_REVISAO") = kv.Value.Revisao
                arrExcluir.Add(item)
            End If
        Next

        Dim enviarLoteSZ1 As Action(Of Integer, JArray) = Sub(noperOp As Integer, itensArr As JArray)
                                                             If itensArr Is Nothing OrElse itensArr.Count = 0 Then Exit Sub
                                                             Dim root As New JObject()
                                                             Dim dataObj As New JObject()
                                                             dataObj("EMPRESA") = "01"
                                                             dataObj("CFILANT") = "0101"
                                                             dataObj("NOPER") = noperOp
                                                             dataObj("produtos_clientes") = itensArr
                                                             root("data") = dataObj
                                                             EnviarPostApi($"{apiProtheusBase}/produto-cliente/editar", root.ToString(Formatting.None), token)
                                                         End Sub

        enviarLoteSZ1(5, arrExcluir)
        enviarLoteSZ1(4, arrAlterar)
        enviarLoteSZ1(3, arrIncluir)
    End Sub

    Private Sub SalvarRoteiroProdutivo(token As String)
        Dim g2Codigo As String = "01"
        Dim existentes As New Dictionary(Of String, (Descricao As String, Recurso As String, Tempo As Double, Setup As Double))(StringComparer.OrdinalIgnoreCase)

        Using conn As New NpgsqlConnection(connStringProtheus)
            conn.Open()
            Dim sql As String = "SELECT TRIM(g2_codigo) AS codigo_rot, " &
                                "       TRIM(g2_operac) AS operacao, " &
                                "       TRIM(COALESCE(g2_descri, '')) AS descricao, " &
                                "       TRIM(COALESCE(g2_recurso, '')) AS recurso, " &
                                "       ROUND(g2_tempad::numeric, 3) AS tempo, " &
                                "       COALESCE(g2_setup, 0) AS setup " &
                                "FROM public.sg2010 " &
                                "WHERE TRIM(g2_produto) = @Cod " &
                                "  AND COALESCE(d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                                "  AND TRIM(g2_codigo) = ( " &
                                "      SELECT MAX(TRIM(g2_sub.g2_codigo)) " &
                                "      FROM public.sg2010 g2_sub " &
                                "      WHERE TRIM(g2_sub.g2_produto) = @Cod " &
                                "      AND COALESCE(g2_sub.d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                                "  );"
            Using cmd As New NpgsqlCommand(sql, conn)
                cmd.Parameters.AddWithValue("@Cod", CodigoProduto)
                Using rdr = cmd.ExecuteReader()
                    While rdr.Read()
                        Dim codRot = If(IsDBNull(rdr("codigo_rot")), "01", rdr("codigo_rot").ToString().Trim())
                        If Not String.IsNullOrEmpty(codRot) Then g2Codigo = codRot.PadLeft(2, "0"c)
                        Dim opDb = If(IsDBNull(rdr("operacao")), "", rdr("operacao").ToString().Trim().PadLeft(2, "0"c))
                        If String.IsNullOrEmpty(opDb) Then Continue While
                        Dim descDb = If(IsDBNull(rdr("descricao")), "", rdr("descricao").ToString().Trim())
                        Dim recDb = If(IsDBNull(rdr("recurso")), "", rdr("recurso").ToString().Trim())
                        Dim tempoDb As Double = If(IsDBNull(rdr("tempo")), 1.0, Convert.ToDouble(rdr("tempo")))
                        Dim setupDb As Double = If(IsDBNull(rdr("setup")), 0.0, Convert.ToDouble(rdr("setup")))
                        If Not existentes.ContainsKey(opDb) Then
                            existentes(opDb) = (descDb, recDb, tempoDb, setupDb)
                        End If
                    End While
                End Using
            End Using
        End Using

        If dgvRoteiro.Rows.Count = 0 AndAlso existentes.Count = 0 Then Exit Sub

        Dim noper As Integer = If(existentes.Count = 0, 3, 4)
        Dim houveMudanca As Boolean = False
        Dim opsNoGrid As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim arr As New JArray()

        For Each r As DataGridViewRow In dgvRoteiro.Rows
            If r.IsNewRow Then Continue For
            Dim op = If(r.Cells("Operacao").Value, "10").ToString().Trim().PadLeft(2, "0"c)
            Dim desc = If(r.Cells("Descricao").Value, "").ToString().Trim()
            If desc.Length > 30 Then desc = desc.Substring(0, 30)
            Dim rec = If(r.Cells("Recurso").Value, "").ToString().Trim()

            Dim setupMin As Double = ConverterParaDecimalSeguro(If(r.Cells("Setup").Value, "0").ToString())
            Dim cicloMin As Double = ConverterParaDecimalSeguro(If(r.Cells("TempoPadrao").Value, "1").ToString())
            If cicloMin <= 0 Then cicloMin = 1.0

            opsNoGrid.Add(op)

            Dim item As New JObject()
            item("G2_OPERAC") = op
            item("G2_DESCRI") = desc
            item("G2_RECURSO") = rec
            item("G2_TEMPAD") = cicloMin
            item("G2_SETUP") = setupMin
            item("G2_LOTEPAD") = 1
            item("G2_MAOOBRA") = 1
            item("G2_TPOPER") = "1"

            If Not existentes.ContainsKey(op) Then
                item("OPERACAO") = "INCLUIR"
                houveMudanca = True
            Else
                item("OPERACAO") = "ALTERAR"
                Dim orig = existentes(op)
                If Not String.Equals(rec, orig.Recurso, StringComparison.OrdinalIgnoreCase) OrElse
                   Math.Abs(setupMin - orig.Setup) > 0.001 OrElse
                   Math.Abs(cicloMin - orig.Tempo) > 0.001 OrElse
                   (Not String.IsNullOrEmpty(orig.Descricao) AndAlso Not String.Equals(desc, orig.Descricao, StringComparison.OrdinalIgnoreCase)) Then
                    houveMudanca = True
                End If
            End If
            arr.Add(item)
        Next

        For Each kv In existentes
            If Not opsNoGrid.Contains(kv.Key) Then
                Dim item As New JObject()
                item("G2_OPERAC") = kv.Key
                item("G2_DESCRI") = If(kv.Value.Descricao.Length > 30, kv.Value.Descricao.Substring(0, 30), kv.Value.Descricao)
                item("G2_RECURSO") = kv.Value.Recurso
                item("G2_TEMPAD") = kv.Value.Tempo
                item("G2_SETUP") = kv.Value.Setup
                item("G2_LOTEPAD") = 1
                item("G2_MAOOBRA") = 1
                item("G2_TPOPER") = "1"
                item("OPERACAO") = "EXCLUIR"
                arr.Add(item)
                houveMudanca = True
            End If
        Next

        If Not houveMudanca OrElse arr.Count = 0 Then Exit Sub

        Dim root As New JObject()
        Dim dataObj As New JObject()
        dataObj("NOPER") = noper
        dataObj("EMPRESA") = "01"
        dataObj("CFILANT") = "0101"
        dataObj("G2_CODIGO") = g2Codigo
        dataObj("G2_PRODUTO") = CodigoProduto
        dataObj("roteiros") = arr
        root("data") = dataObj

        EnviarPostApi($"{apiProtheusBase}/roteiro-produtivo/editar", root.ToString(Formatting.None), token)
    End Sub

    Friend Shared Function ObterTokenProtheus(apiBase As String) As String
        ServicePointManager.SecurityProtocol = DirectCast(3072, SecurityProtocolType) Or SecurityProtocolType.Tls11 Or SecurityProtocolType.Tls
        ServicePointManager.ServerCertificateValidationCallback = Function(s, cert, chain, sslPolicyErrors) True

        Dim tokenUrl As String = $"{apiBase}/tlpp/oauth2/token?grant_type=password&username=sinco&password=Metal1120"
        Dim tokenReq As HttpWebRequest = CType(WebRequest.Create(tokenUrl), HttpWebRequest)
        tokenReq.Method = "GET"
        tokenReq.Timeout = 25000

        Dim accessToken As String = ""
        Using tokenResp As HttpWebResponse = CType(tokenReq.GetResponse(), HttpWebResponse)
            Using rdr As New StreamReader(tokenResp.GetResponseStream())
                Dim respText As String = rdr.ReadToEnd()
                Dim m = Regex.Match(respText, """access_token""\s*:\s*""([^""]+)""")
                If m.Success Then accessToken = m.Groups(1).Value
            End Using
        End Using

        If String.IsNullOrEmpty(accessToken) Then
            Throw New Exception("Falha ao obter token OAuth2 do Protheus.")
        End If

        Return accessToken
    End Function

    Friend Shared Function EnviarPostApi(url As String, jsonBody As String, token As String) As String
        Dim postReq As HttpWebRequest = CType(WebRequest.Create(url), HttpWebRequest)
        postReq.Method = "POST"
        postReq.ContentType = "application/json; charset=utf-8"
        postReq.Headers.Add("Authorization", "Bearer " & token)
        postReq.Timeout = 40000

        Dim bodyBytes As Byte() = Encoding.UTF8.GetBytes(jsonBody)
        postReq.ContentLength = bodyBytes.Length
        Using s = postReq.GetRequestStream()
            s.Write(bodyBytes, 0, bodyBytes.Length)
        End Using

        Dim respText As String = ""
        Try
            Using postResp As HttpWebResponse = CType(postReq.GetResponse(), HttpWebResponse)
                Using rdr As New StreamReader(postResp.GetResponseStream())
                    respText = rdr.ReadToEnd()
                End Using
            End Using
        Catch webEx As WebException
            Dim detalhe As String = webEx.Message
            If webEx.Response IsNot Nothing Then
                Try
                    Using rdrErr As New StreamReader(webEx.Response.GetResponseStream())
                        detalhe = rdrErr.ReadToEnd()
                    End Using
                Catch
                End Try
            End If
            Throw New Exception($"Erro na API Protheus ({url}): {detalhe}", webEx)
        End Try

        Dim jResp As JObject = Nothing
        If Not String.IsNullOrWhiteSpace(respText) Then
            Try
                jResp = JObject.Parse(respText)
            Catch
                jResp = Nothing
            End Try
        End If

        If jResp IsNot Nothing Then
            Dim statusVal As String = If(jResp("status"), "").ToString().Trim().ToLowerInvariant()
            If statusVal = "error" OrElse statusVal = "partial" Then
                Dim msgErro As String = If(jResp("message"), "").ToString().Trim()
                If String.IsNullOrEmpty(msgErro) Then msgErro = respText
                Throw New Exception($"Erro retornado pela API Protheus ({url}): {msgErro}")
            End If
        End If

        Return respText
    End Function

    ' =========================================================================
    ' MODAL COMPLETO DE PESQUISA E INSERÇÃO DE COMPONENTE (SB1010 -> SG1010)
    ' =========================================================================
    Private Class ModalInserirComponenteSG1
        Inherits Form

        Public Property CodigoSelecionado As String = ""
        Public Property DescricaoSelecionada As String = ""
        Public Property UnidadeSelecionada As String = "PC"
        Public Property NivelInformado As String = "01"
        Public Property QuantidadeInformada As Double = 1.0

        Private ReadOnly _connString As String
        Private ReadOnly _codigoPai As String
        Private ReadOnly _nivelPadrao As String
        Private ReadOnly _codigosExistentes As HashSet(Of String)
        Private ReadOnly _codigosCadastradosCache As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        Private txtBusca As TextBox
        Private cboTipoFiltro As ComboBox
        Private btnPesquisar As Button
        Private dgvProdutos As DataGridView

        Private txtCodigoSel As TextBox
        Private txtDescricaoSel As TextBox
        Private txtUMSel As TextBox
        Private txtNivel As TextBox
        Private txtQuantidade As TextBox
        Private lblInfoResultados As Label
        Private btnCancelar As Button
        Private btnConfirmar As Button
        Private tmrDebounce As Timer

        Private _preenchendoGrid As Boolean = False

        Public Sub New(connString As String, codigoPai As String, Optional nivelPadrao As String = "01", Optional codigosExistentes As IEnumerable(Of String) = Nothing)
            _connString = connString
            _codigoPai = If(codigoPai, "").Trim().ToUpper()
            _nivelPadrao = If(String.IsNullOrWhiteSpace(nivelPadrao), "01", nivelPadrao.Trim())
            _codigosExistentes = If(codigosExistentes IsNot Nothing, New HashSet(Of String)(codigosExistentes, StringComparer.OrdinalIgnoreCase), New HashSet(Of String)(StringComparer.OrdinalIgnoreCase))

            InicializarModal()

            AddHandler Me.Shown, Sub(s, e)
                                    PesquisarProdutos()
                                    txtBusca.Focus()
                                End Sub
            AddHandler Me.FormClosed, Sub(s, e)
                                          If tmrDebounce IsNot Nothing Then
                                              tmrDebounce.Stop()
                                              tmrDebounce.Dispose()
                                          End If
                                      End Sub
        End Sub

        Private Sub InicializarModal()
            Dim corSlate900 As Color = Color.FromArgb(15, 23, 42)
            Dim corSlate700 As Color = Color.FromArgb(51, 65, 85)
            Dim corSlate600 As Color = Color.FromArgb(71, 85, 105)
            Dim corSlate200 As Color = Color.FromArgb(226, 232, 240)
            Dim corSlate100 As Color = Color.FromArgb(241, 245, 249)
            Dim corSlate50 As Color = Color.FromArgb(248, 250, 252)
            Dim corVerdeBOM As Color = Color.FromArgb(5, 150, 105)

            Me.Text = "Inserir Componente na Estrutura (SG1010)"
            Me.Size = New Size(780, 520)
            Me.StartPosition = FormStartPosition.CenterParent
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.BackColor = corSlate50
            Me.Font = New Font("Segoe UI", 9.0!, FontStyle.Regular)

            tmrDebounce = New Timer() With {.Interval = 350}
            AddHandler tmrDebounce.Tick, Sub(s, e)
                                             tmrDebounce.Stop()
                                             PesquisarProdutos()
                                         End Sub

            ' 1. Cabeçalho
            Dim pnlHeader As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 46,
                .BackColor = corSlate900,
                .Padding = New Padding(14, 0, 14, 0)
            }

            Dim lblTituloModal As New Label() With {
                .Text = "➕  Inserir Componente na Estrutura (SG1010)",
                .Font = New Font("Segoe UI", 10.0!, FontStyle.Bold),
                .ForeColor = Color.White,
                .Location = New Point(14, 12),
                .AutoSize = True
            }

            Dim lblBadgePai As New Label() With {
                .Text = If(String.IsNullOrEmpty(_codigoPai), "PRODUTO PAI", $"PAI: {_codigoPai}"),
                .Dock = DockStyle.Right,
                .Width = 155,
                .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold),
                .ForeColor = Color.FromArgb(167, 243, 208),
                .BackColor = Color.FromArgb(30, 41, 59),
                .TextAlign = ContentAlignment.MiddleCenter
            }

            pnlHeader.Controls.Add(lblTituloModal)
            pnlHeader.Controls.Add(lblBadgePai)

            ' 2. Painel de Pesquisa
            Dim pnlBusca As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 58,
                .BackColor = Color.White
            }

            Dim lblPesq As New Label() With {
                .Text = "PESQUISAR PRODUTO (CÓDIGO, DESCRIÇÃO OU DESENHO):",
                .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold),
                .ForeColor = corSlate600,
                .Location = New Point(14, 6),
                .AutoSize = True
            }

            txtBusca = New TextBox() With {
                .Location = New Point(14, 23),
                .Size = New Size(465, 24),
                .Font = New Font("Segoe UI", 9.0!, FontStyle.Regular),
                .CharacterCasing = CharacterCasing.Upper
            }
            AddHandler txtBusca.TextChanged, Sub(s, e)
                                                 tmrDebounce.Stop()
                                                 tmrDebounce.Start()
                                             End Sub
            AddHandler txtBusca.KeyDown, Sub(s, e)
                                             If e.KeyCode = Keys.Enter Then
                                                 tmrDebounce.Stop()
                                                 PesquisarProdutos()
                                                 e.SuppressKeyPress = True
                                             ElseIf e.KeyCode = Keys.Down AndAlso dgvProdutos.Rows.Count > 0 Then
                                                 dgvProdutos.Focus()
                                             End If
                                         End Sub

            Dim lblTipo As New Label() With {
                .Text = "TIPO:",
                .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold),
                .ForeColor = corSlate600,
                .Location = New Point(488, 6),
                .AutoSize = True
            }

            cboTipoFiltro = New ComboBox() With {
                .Location = New Point(488, 23),
                .Size = New Size(110, 24),
                .DropDownStyle = ComboBoxStyle.DropDownList,
                .Font = New Font("Segoe UI", 9.0!)
            }
            cboTipoFiltro.Items.AddRange({"TODOS", "MP", "PI", "PA", "MC", "BN", "EM"})
            cboTipoFiltro.SelectedIndex = 0
            AddHandler cboTipoFiltro.SelectedIndexChanged, Sub(s, e) PesquisarProdutos()

            btnPesquisar = New Button() With {
                .Text = "🔍 Pesquisar",
                .Location = New Point(606, 22),
                .Size = New Size(142, 26),
                .BackColor = Color.FromArgb(30, 41, 59),
                .ForeColor = Color.White,
                .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold),
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand
            }
            btnPesquisar.FlatAppearance.BorderSize = 0
            AddHandler btnPesquisar.Click, Sub(s, e)
                                               tmrDebounce.Stop()
                                               PesquisarProdutos()
                                           End Sub

            Dim pnlSepBusca As New Panel() With {.Dock = DockStyle.Bottom, .Height = 1, .BackColor = corSlate200}

            pnlBusca.Controls.AddRange({lblPesq, txtBusca, lblTipo, cboTipoFiltro, btnPesquisar, pnlSepBusca})

            ' 3. Grid de Produtos (SB1010)
            Dim pnlGrid As New Panel() With {
                .Dock = DockStyle.Fill,
                .BackColor = corSlate50,
                .Padding = New Padding(14, 8, 14, 8)
            }

            dgvProdutos = New DataGridView() With {
                .Dock = DockStyle.Fill,
                .BackgroundColor = Color.White,
                .BorderStyle = BorderStyle.FixedSingle,
                .AllowUserToAddRows = False,
                .AllowUserToDeleteRows = False,
                .ReadOnly = True,
                .MultiSelect = False,
                .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                .RowHeadersVisible = False,
                .EnableHeadersVisualStyles = False,
                .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                .GridColor = corSlate200
            }
            dgvProdutos.ColumnHeadersDefaultCellStyle.BackColor = corSlate100
            dgvProdutos.ColumnHeadersDefaultCellStyle.ForeColor = corSlate700
            dgvProdutos.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 8.0!, FontStyle.Bold)
            dgvProdutos.ColumnHeadersHeight = 28
            dgvProdutos.RowTemplate.Height = 24
            dgvProdutos.DefaultCellStyle.SelectionBackColor = Color.FromArgb(209, 250, 229)
            dgvProdutos.DefaultCellStyle.SelectionForeColor = corSlate900
            dgvProdutos.AlternatingRowsDefaultCellStyle.BackColor = corSlate50

            Dim colCod As New DataGridViewTextBoxColumn() With {.Name = "Codigo", .HeaderText = "CÓDIGO", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 110}
            colCod.DefaultCellStyle.Font = New Font("Segoe UI", 8.5!, FontStyle.Bold)

            Dim colDesc As New DataGridViewTextBoxColumn() With {.Name = "Descricao", .HeaderText = "DESCRIÇÃO DO PRODUTO", .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill}

            Dim colTipo As New DataGridViewTextBoxColumn() With {.Name = "Tipo", .HeaderText = "TIPO", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 55}
            colTipo.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

            Dim colUM As New DataGridViewTextBoxColumn() With {.Name = "UM", .HeaderText = "UN", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 55}
            colUM.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

            Dim colGrupo As New DataGridViewTextBoxColumn() With {.Name = "Grupo", .HeaderText = "GRUPO", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 65}
            colGrupo.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

            Dim colDesenho As New DataGridViewTextBoxColumn() With {.Name = "Desenho", .HeaderText = "DESENHO", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 120}

            dgvProdutos.Columns.AddRange({colCod, colDesc, colTipo, colUM, colGrupo, colDesenho})

            AddHandler dgvProdutos.SelectionChanged, Sub(s, e)
                                                         If Not _preenchendoGrid Then PreencherCamposDaLinhaSelecionada()
                                                     End Sub
            AddHandler dgvProdutos.CellClick, Sub(s, e)
                                                  If e.RowIndex >= 0 Then PreencherCamposDaLinhaSelecionada()
                                              End Sub
            AddHandler dgvProdutos.CellDoubleClick, Sub(s, e)
                                                        If e.RowIndex >= 0 Then
                                                            PreencherCamposDaLinhaSelecionada()
                                                            txtQuantidade.Focus()
                                                            txtQuantidade.SelectAll()
                                                        End If
                                                    End Sub

            pnlGrid.Controls.Add(dgvProdutos)

            ' 4. Painel Inferior de Confirmação e Quantidade
            Dim pnlInferior As New Panel() With {
                .Dock = DockStyle.Bottom,
                .Height = 115,
                .BackColor = corSlate50
            }

            Dim pnlSepInf As New Panel() With {.Dock = DockStyle.Top, .Height = 1, .BackColor = corSlate200}

            Dim lblCodSel As New Label() With {.Text = "CÓDIGO:", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corSlate600, .Location = New Point(14, 10), .AutoSize = True}
            txtCodigoSel = New TextBox() With {.Location = New Point(14, 26), .Size = New Size(125, 24), .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold), .CharacterCasing = CharacterCasing.Upper}

            Dim lblDescSel As New Label() With {.Text = "DESCRIÇÃO:", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corSlate600, .Location = New Point(147, 10), .AutoSize = True}
            txtDescricaoSel = New TextBox() With {.Location = New Point(147, 26), .Size = New Size(330, 24), .Font = New Font("Segoe UI", 9.0!)}

            Dim lblUMSel As New Label() With {.Text = "UN:", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corSlate600, .Location = New Point(485, 10), .AutoSize = True}
            txtUMSel = New TextBox() With {.Location = New Point(485, 26), .Size = New Size(48, 24), .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold), .CharacterCasing = CharacterCasing.Upper, .TextAlign = HorizontalAlignment.Center, .Text = "PC"}

            Dim lblNiv As New Label() With {.Text = "NÍVEL:", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corSlate600, .Location = New Point(541, 10), .AutoSize = True}
            txtNivel = New TextBox() With {.Location = New Point(541, 26), .Size = New Size(50, 24), .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold), .TextAlign = HorizontalAlignment.Center, .Text = FormatarNivelSG1(_nivelPadrao, "01"), .ReadOnly = True, .BackColor = corSlate100, .ForeColor = corSlate700}

            Dim lblQtd As New Label() With {.Text = "QUANTIDADE:", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corVerdeBOM, .Location = New Point(599, 10), .AutoSize = True}
            txtQuantidade = New TextBox() With {.Location = New Point(599, 26), .Size = New Size(149, 24), .Font = New Font("Segoe UI", 10.0!, FontStyle.Bold), .TextAlign = HorizontalAlignment.Right, .Text = "1,0000"}
            AddHandler txtQuantidade.KeyDown, Sub(s, e)
                                                  If e.KeyCode = Keys.Enter Then
                                                      e.SuppressKeyPress = True
                                                      ConfirmarInsercao()
                                                  End If
                                              End Sub

            lblInfoResultados = New Label() With {
                .Text = "Selecione um produto acima ou informe o código e a quantidade.",
                .Font = New Font("Segoe UI", 8.0!),
                .ForeColor = corSlate600,
                .Location = New Point(14, 70),
                .Size = New Size(455, 24),
                .TextAlign = ContentAlignment.MiddleLeft
            }

            btnCancelar = New Button() With {
                .Text = "Cancelar",
                .Location = New Point(475, 64),
                .Size = New Size(105, 34),
                .BackColor = Color.White,
                .ForeColor = corSlate700,
                .Font = New Font("Segoe UI", 8.75!, FontStyle.Regular),
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand,
                .DialogResult = DialogResult.Cancel
            }
            btnCancelar.FlatAppearance.BorderColor = corSlate200

            btnConfirmar = New Button() With {
                .Text = "✅  Inserir Componente",
                .Location = New Point(588, 64),
                .Size = New Size(160, 34),
                .BackColor = corVerdeBOM,
                .ForeColor = Color.White,
                .Font = New Font("Segoe UI", 8.75!, FontStyle.Bold),
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand
            }
            btnConfirmar.FlatAppearance.BorderSize = 0
            AddHandler btnConfirmar.Click, Sub(s, e) ConfirmarInsercao()

            pnlInferior.Controls.AddRange({pnlSepInf, lblCodSel, txtCodigoSel, lblDescSel, txtDescricaoSel, lblUMSel, txtUMSel, lblNiv, txtNivel, lblQtd, txtQuantidade, lblInfoResultados, btnCancelar, btnConfirmar})

            Me.CancelButton = btnCancelar

            ' Ordem correta de docking: Fill -> Bottom -> Top -> Top
            Me.Controls.Add(pnlGrid)
            Me.Controls.Add(pnlInferior)
            Me.Controls.Add(pnlBusca)
            Me.Controls.Add(pnlHeader)
        End Sub

        Private Sub PesquisarProdutos()
            Dim termo As String = If(txtBusca.Text, "").Trim()
            Dim tipo As String = If(cboTipoFiltro.SelectedItem IsNot Nothing, cboTipoFiltro.SelectedItem.ToString(), "TODOS")

            _preenchendoGrid = True
            Try
                Me.Cursor = Cursors.WaitCursor
                dgvProdutos.Rows.Clear()

                Dim sql As String = "SELECT TRIM(b1_cod) AS codigo, " &
                                    "       TRIM(b1_desc) AS descricao, " &
                                    "       TRIM(b1_tipo) AS tipo, " &
                                    "       TRIM(b1_um) AS um, " &
                                    "       TRIM(b1_grupo) AS grupo, " &
                                    "       TRIM(COALESCE(b1_xcoddes, '')) AS desenho " &
                                    "FROM public.sb1010 " &
                                    "WHERE COALESCE(d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                                    "  AND (@Termo = '' OR b1_cod ILIKE @LikeTermo OR b1_desc ILIKE @LikeTermo OR b1_xcoddes ILIKE @LikeTermo) " &
                                    "  AND (@Tipo = 'TODOS' OR TRIM(b1_tipo) = @Tipo) " &
                                    "ORDER BY b1_cod " &
                                    "LIMIT 150;"

                Using conn As New NpgsqlConnection(_connString)
                    conn.Open()
                    Using cmd As New NpgsqlCommand(sql, conn)
                        cmd.Parameters.AddWithValue("@Termo", termo)
                        cmd.Parameters.AddWithValue("@LikeTermo", $"%{termo}%")
                        cmd.Parameters.AddWithValue("@Tipo", tipo)

                        Using rdr = cmd.ExecuteReader()
                            While rdr.Read()
                                Dim cod As String = If(IsDBNull(rdr("codigo")), "", rdr("codigo").ToString().Trim())
                                Dim desc As String = If(IsDBNull(rdr("descricao")), "", rdr("descricao").ToString().Trim())
                                Dim tp As String = If(IsDBNull(rdr("tipo")), "", rdr("tipo").ToString().Trim())
                                Dim um As String = If(IsDBNull(rdr("um")), "PC", rdr("um").ToString().Trim())
                                Dim grp As String = If(IsDBNull(rdr("grupo")), "", rdr("grupo").ToString().Trim())
                                Dim des As String = If(IsDBNull(rdr("desenho")), "", rdr("desenho").ToString().Trim())

                                If Not String.IsNullOrEmpty(cod) Then
                                    _codigosCadastradosCache.Add(cod)
                                    dgvProdutos.Rows.Add(cod, desc, tp, um, grp, des)
                                End If
                            End While
                        End Using
                    End Using
                End Using

                lblInfoResultados.Text = If(dgvProdutos.Rows.Count = 0,
                    "Nenhum produto encontrado na SB1010 para o filtro informado.",
                    $"{dgvProdutos.Rows.Count} produto(s) encontrado(s). Duplo clique foca a quantidade.")

                If dgvProdutos.Rows.Count > 0 Then
                    dgvProdutos.Rows(0).Selected = True
                End If
            Catch ex As Exception
                lblInfoResultados.Text = "Erro ao consultar produtos no Protheus: " & ex.Message
            Finally
                _preenchendoGrid = False
                If dgvProdutos.Rows.Count > 0 Then
                    PreencherCamposDaLinhaSelecionada()
                End If
                Me.Cursor = Cursors.Default
            End Try
        End Sub

        Private Sub PreencherCamposDaLinhaSelecionada()
            If dgvProdutos.SelectedRows.Count = 0 Then Exit Sub
            Dim row = dgvProdutos.SelectedRows(0)
            If row Is Nothing OrElse row.IsNewRow Then Exit Sub

            txtCodigoSel.Text = If(row.Cells("Codigo").Value, "").ToString().Trim()
            txtDescricaoSel.Text = If(row.Cells("Descricao").Value, "").ToString().Trim()
            Dim umVal As String = If(row.Cells("UM").Value, "").ToString().Trim()
            txtUMSel.Text = If(String.IsNullOrEmpty(umVal), "PC", umVal)
        End Sub

        Private Sub ConfirmarInsercao()
            Dim novoComp As String = ObterCodigoProtheusLimpo(txtCodigoSel.Text)
            If String.IsNullOrEmpty(novoComp) Then
                MessageBox.Show("Selecione um produto na lista ou informe o código do componente.", "Componente Obrigatório", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtBusca.Focus()
                Exit Sub
            End If

            ' 1. Validação de Referência Circular
            If Not String.IsNullOrEmpty(_codigoPai) AndAlso novoComp.Equals(_codigoPai, StringComparison.OrdinalIgnoreCase) Then
                MessageBox.Show("Um produto não pode conter a si próprio como componente na estrutura (referência circular proibida).", "Validação de Estrutura", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Exit Sub
            End If

            ' 2. Validação de Duplicidade na Estrutura Atual
            If _codigosExistentes.Contains(novoComp) Then
                MessageBox.Show($"O componente '{novoComp}' já consta na estrutura.", "Componente Duplicado", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Exit Sub
            End If

            ' 3. Valida/completa na SB1010 caso o código tenha sido digitado manualmente fora da lista exibida
            Dim descComp As String = txtDescricaoSel.Text.Trim()
            Dim umComp As String = txtUMSel.Text.Trim().ToUpper()

            If Not _codigosCadastradosCache.Contains(novoComp) Then
                Dim compCadastrado As Boolean = False
                Try
                    Using conn As New NpgsqlConnection(_connString)
                        conn.Open()
                        Dim sql As String = "SELECT TRIM(b1_desc) AS descricao, TRIM(b1_um) AS um FROM public.sb1010 WHERE (TRIM(b1_cod) = @Cod OR TRIM(b1_cod) = @CodPad) AND COALESCE(d_e_l_e_t_, '') NOT IN ('*', '  *') LIMIT 1;"
                        Using cmd As New NpgsqlCommand(sql, conn)
                            cmd.Parameters.AddWithValue("@Cod", novoComp)
                            cmd.Parameters.AddWithValue("@CodPad", novoComp.PadRight(15, " "c))
                            Using rdr = cmd.ExecuteReader()
                                If rdr.Read() Then
                                    compCadastrado = True
                                    If String.IsNullOrEmpty(descComp) Then
                                        descComp = If(IsDBNull(rdr("descricao")), "", rdr("descricao").ToString().Trim())
                                    End If
                                    If String.IsNullOrEmpty(umComp) Then
                                        umComp = If(IsDBNull(rdr("um")), "PC", rdr("um").ToString().Trim())
                                    End If
                                End If
                            End Using
                        End Using
                    End Using
                Catch ex As Exception
                    System.Diagnostics.Debug.WriteLine("Erro ao consultar componente no Protheus: " & ex.Message)
                End Try

                If Not compCadastrado Then
                    Dim conf = MessageBox.Show($"O componente '{novoComp}' não foi localizado no cadastro de produtos (SB1010) do Protheus." & vbCrLf & vbCrLf &
                                               "Deseja adicioná-lo à estrutura mesmo assim como item pendente de cadastro?",
                                               "Componente Não Encontrado", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                    If conf <> DialogResult.Yes Then Exit Sub
                End If
            End If

            If String.IsNullOrEmpty(descComp) Then descComp = "COMPONENTE MANUAL"
            If String.IsNullOrEmpty(umComp) Then umComp = "PC"

            ' 4. Validação de Quantidade
            Dim qtd As Double = ConverterParaDecimalSeguro(txtQuantidade.Text)
            If qtd <= 0 Then
                MessageBox.Show("A quantidade do componente deve ser um valor numérico positivo maior que zero.", "Quantidade Inválida", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtQuantidade.Focus()
                txtQuantidade.SelectAll()
                Exit Sub
            End If

            ' 5. Nível formatado
            Dim niv As String = txtNivel.Text.Trim()
            If String.IsNullOrEmpty(niv) Then niv = _nivelPadrao
            If IsNumeric(niv) AndAlso niv.Length = 1 Then niv = "0" & niv

            CodigoSelecionado = novoComp
            DescricaoSelecionada = descComp
            UnidadeSelecionada = umComp
            NivelInformado = niv
            QuantidadeInformada = qtd

            Me.DialogResult = DialogResult.OK
            Me.Close()
        End Sub
    End Class

    ' =========================================================================
    ' MODAL COMPLETO DE PESQUISA E VÍNCULO PRODUTO X CLIENTE (SA1010 -> SZ1010)
    ' =========================================================================
    Private Class ModalInserirClienteSZ1
        Inherits Form

        Public Property ClienteSelecionado As String = ""
        Public Property NomeClienteSelecionado As String = ""
        Public Property CodigoNoClienteInformado As String = "S/CODIGO"
        Public Property RevisaoClienteInformada As String = "00"

        Private ReadOnly _connString As String
        Private ReadOnly _codigoPai As String
        Private ReadOnly _revPadrao As String
        Private ReadOnly _chavesExistentes As HashSet(Of String)
        Private ReadOnly _clientesCadastradosCache As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        Private txtBusca As TextBox
        Private cboUFFiltro As ComboBox
        Private btnPesquisar As Button
        Private dgvClientes As DataGridView

        Private txtClienteSel As TextBox
        Private txtNomeSel As TextBox
        Private txtCodCli As TextBox
        Private txtRevisaoCli As TextBox
        Private lblInfoResultados As Label
        Private btnCancelar As Button
        Private btnConfirmar As Button
        Private tmrDebounce As Timer

        Private _preenchendoGrid As Boolean = False

        Public Sub New(connString As String, codigoPai As String, Optional revPadrao As String = "00", Optional chavesExistentes As IEnumerable(Of String) = Nothing)
            _connString = connString
            _codigoPai = If(codigoPai, "").Trim().ToUpper()
            _revPadrao = If(String.IsNullOrWhiteSpace(revPadrao), "00", revPadrao.Trim().ToUpper())
            _chavesExistentes = If(chavesExistentes IsNot Nothing, New HashSet(Of String)(chavesExistentes, StringComparer.OrdinalIgnoreCase), New HashSet(Of String)(StringComparer.OrdinalIgnoreCase))

            InicializarModal()

            AddHandler Me.Shown, Sub(s, e)
                                    PesquisarClientes()
                                    txtBusca.Focus()
                                End Sub
            AddHandler Me.FormClosed, Sub(s, e)
                                          If tmrDebounce IsNot Nothing Then
                                              tmrDebounce.Stop()
                                              tmrDebounce.Dispose()
                                          End If
                                      End Sub
        End Sub

        Private Sub InicializarModal()
            Dim corSlate900 As Color = Color.FromArgb(15, 23, 42)
            Dim corSlate700 As Color = Color.FromArgb(51, 65, 85)
            Dim corSlate600 As Color = Color.FromArgb(71, 85, 105)
            Dim corSlate200 As Color = Color.FromArgb(226, 232, 240)
            Dim corSlate100 As Color = Color.FromArgb(241, 245, 249)
            Dim corSlate50 As Color = Color.FromArgb(248, 250, 252)
            Dim corAmbarCliente As Color = Color.FromArgb(217, 119, 6)

            Me.Text = "Vincular Produto x Cliente (SZ1010 / SA1010)"
            Me.Size = New Size(780, 520)
            Me.StartPosition = FormStartPosition.CenterParent
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.BackColor = corSlate50
            Me.Font = New Font("Segoe UI", 9.0!, FontStyle.Regular)

            tmrDebounce = New Timer() With {.Interval = 350}
            AddHandler tmrDebounce.Tick, Sub(s, e)
                                             tmrDebounce.Stop()
                                             PesquisarClientes()
                                         End Sub

            ' 1. Cabeçalho
            Dim pnlHeader As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 46,
                .BackColor = corSlate900,
                .Padding = New Padding(14, 0, 14, 0)
            }

            Dim lblTituloModal As New Label() With {
                .Text = "🏢  Vincular Produto x Cliente (SZ1010 / SA1010)",
                .Font = New Font("Segoe UI", 10.0!, FontStyle.Bold),
                .ForeColor = Color.White,
                .Location = New Point(14, 12),
                .AutoSize = True
            }

            Dim lblBadgePai As New Label() With {
                .Text = If(String.IsNullOrEmpty(_codigoPai), "PRODUTO", $"PAI: {_codigoPai}"),
                .Dock = DockStyle.Right,
                .Width = 155,
                .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold),
                .ForeColor = Color.FromArgb(253, 230, 138),
                .BackColor = Color.FromArgb(30, 41, 59),
                .TextAlign = ContentAlignment.MiddleCenter
            }

            pnlHeader.Controls.Add(lblTituloModal)
            pnlHeader.Controls.Add(lblBadgePai)

            ' 2. Painel de Pesquisa
            Dim pnlBusca As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 58,
                .BackColor = Color.White
            }

            Dim lblPesq As New Label() With {
                .Text = "PESQUISAR CLIENTE (CÓDIGO, RAZÃO SOCIAL, FANTASIA OU CNPJ):",
                .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold),
                .ForeColor = corSlate600,
                .Location = New Point(14, 6),
                .AutoSize = True
            }

            txtBusca = New TextBox() With {
                .Location = New Point(14, 23),
                .Size = New Size(465, 24),
                .Font = New Font("Segoe UI", 9.0!, FontStyle.Regular),
                .CharacterCasing = CharacterCasing.Upper
            }
            AddHandler txtBusca.TextChanged, Sub(s, e)
                                                 tmrDebounce.Stop()
                                                 tmrDebounce.Start()
                                             End Sub
            AddHandler txtBusca.KeyDown, Sub(s, e)
                                             If e.KeyCode = Keys.Enter Then
                                                 tmrDebounce.Stop()
                                                 PesquisarClientes()
                                                 e.SuppressKeyPress = True
                                             ElseIf e.KeyCode = Keys.Down AndAlso dgvClientes.Rows.Count > 0 Then
                                                 dgvClientes.Focus()
                                             End If
                                         End Sub

            Dim lblUF As New Label() With {
                .Text = "UF:",
                .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold),
                .ForeColor = corSlate600,
                .Location = New Point(488, 6),
                .AutoSize = True
            }

            cboUFFiltro = New ComboBox() With {
                .Location = New Point(488, 23),
                .Size = New Size(110, 24),
                .DropDownStyle = ComboBoxStyle.DropDownList,
                .Font = New Font("Segoe UI", 9.0!)
            }
            cboUFFiltro.Items.AddRange({"TODOS", "MG", "SP", "RJ", "PR", "SC", "RS", "ES", "GO", "BA", "PE", "DF", "EX"})
            cboUFFiltro.SelectedIndex = 0
            AddHandler cboUFFiltro.SelectedIndexChanged, Sub(s, e) PesquisarClientes()

            btnPesquisar = New Button() With {
                .Text = "🔍 Pesquisar",
                .Location = New Point(606, 22),
                .Size = New Size(142, 26),
                .BackColor = Color.FromArgb(30, 41, 59),
                .ForeColor = Color.White,
                .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold),
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand
            }
            btnPesquisar.FlatAppearance.BorderSize = 0
            AddHandler btnPesquisar.Click, Sub(s, e)
                                               tmrDebounce.Stop()
                                               PesquisarClientes()
                                           End Sub

            Dim pnlSepBusca As New Panel() With {.Dock = DockStyle.Bottom, .Height = 1, .BackColor = corSlate200}
            pnlBusca.Controls.AddRange({lblPesq, txtBusca, lblUF, cboUFFiltro, btnPesquisar, pnlSepBusca})

            ' 3. Grid de Clientes (SA1010)
            Dim pnlGrid As New Panel() With {
                .Dock = DockStyle.Fill,
                .BackColor = corSlate50,
                .Padding = New Padding(14, 8, 14, 8)
            }

            dgvClientes = New DataGridView() With {
                .Dock = DockStyle.Fill,
                .BackgroundColor = Color.White,
                .BorderStyle = BorderStyle.FixedSingle,
                .AllowUserToAddRows = False,
                .AllowUserToDeleteRows = False,
                .ReadOnly = True,
                .MultiSelect = False,
                .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                .RowHeadersVisible = False,
                .EnableHeadersVisualStyles = False,
                .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                .GridColor = corSlate200
            }
            dgvClientes.ColumnHeadersDefaultCellStyle.BackColor = corSlate100
            dgvClientes.ColumnHeadersDefaultCellStyle.ForeColor = corSlate700
            dgvClientes.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 8.0!, FontStyle.Bold)
            dgvClientes.ColumnHeadersHeight = 28
            dgvClientes.RowTemplate.Height = 24
            dgvClientes.DefaultCellStyle.SelectionBackColor = Color.FromArgb(254, 243, 199)
            dgvClientes.DefaultCellStyle.SelectionForeColor = corSlate900
            dgvClientes.AlternatingRowsDefaultCellStyle.BackColor = corSlate50

            Dim colCod As New DataGridViewTextBoxColumn() With {.Name = "Codigo", .HeaderText = "CÓDIGO", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 85}
            colCod.DefaultCellStyle.Font = New Font("Segoe UI", 8.5!, FontStyle.Bold)

            Dim colLoja As New DataGridViewTextBoxColumn() With {.Name = "Loja", .HeaderText = "LOJA", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 50}
            colLoja.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

            Dim colNome As New DataGridViewTextBoxColumn() With {.Name = "Nome", .HeaderText = "RAZÃO SOCIAL / NOME", .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill}
            Dim colFant As New DataGridViewTextBoxColumn() With {.Name = "Fantasia", .HeaderText = "FANTASIA", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 125}
            Dim colCid As New DataGridViewTextBoxColumn() With {.Name = "CidadeUF", .HeaderText = "CIDADE / UF", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 115}
            Dim colCnpj As New DataGridViewTextBoxColumn() With {.Name = "CNPJ", .HeaderText = "CNPJ / CPF", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 115}

            dgvClientes.Columns.AddRange({colCod, colLoja, colNome, colFant, colCid, colCnpj})

            AddHandler dgvClientes.SelectionChanged, Sub(s, e)
                                                         If Not _preenchendoGrid Then PreencherCamposDaLinhaSelecionada()
                                                     End Sub
            AddHandler dgvClientes.CellClick, Sub(s, e)
                                                  If e.RowIndex >= 0 Then PreencherCamposDaLinhaSelecionada()
                                              End Sub
            AddHandler dgvClientes.CellDoubleClick, Sub(s, e)
                                                        If e.RowIndex >= 0 Then
                                                            PreencherCamposDaLinhaSelecionada()
                                                            txtCodCli.Focus()
                                                            txtCodCli.SelectAll()
                                                        End If
                                                    End Sub

            pnlGrid.Controls.Add(dgvClientes)

            ' 4. Painel Inferior
            Dim pnlInferior As New Panel() With {
                .Dock = DockStyle.Bottom,
                .Height = 115,
                .BackColor = corSlate50
            }

            Dim pnlSepInf As New Panel() With {.Dock = DockStyle.Top, .Height = 1, .BackColor = corSlate200}

            Dim lblCliSel As New Label() With {.Text = "CLIENTE:", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corSlate600, .Location = New Point(14, 10), .AutoSize = True}
            txtClienteSel = New TextBox() With {.Location = New Point(14, 26), .Size = New Size(95, 24), .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold), .CharacterCasing = CharacterCasing.Upper}

            Dim lblNomeSel As New Label() With {.Text = "NOME DO CLIENTE:", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corSlate600, .Location = New Point(117, 10), .AutoSize = True}
            txtNomeSel = New TextBox() With {.Location = New Point(117, 26), .Size = New Size(320, 24), .Font = New Font("Segoe UI", 9.0!)}

            Dim lblCodCli As New Label() With {.Text = "CÓD. PEÇA NO CLIENTE:", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corAmbarCliente, .Location = New Point(445, 10), .AutoSize = True}
            txtCodCli = New TextBox() With {.Location = New Point(445, 26), .Size = New Size(185, 24), .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold), .CharacterCasing = CharacterCasing.Upper, .Text = "S/CODIGO"}

            Dim lblRevCli As New Label() With {.Text = "REV. CLIENTE:", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corAmbarCliente, .Location = New Point(638, 10), .AutoSize = True}
            txtRevisaoCli = New TextBox() With {.Location = New Point(638, 26), .Size = New Size(110, 24), .Font = New Font("Segoe UI", 9.5!, FontStyle.Bold), .CharacterCasing = CharacterCasing.Upper, .TextAlign = HorizontalAlignment.Center, .Text = _revPadrao}
            AddHandler txtRevisaoCli.KeyDown, Sub(s, e)
                                                  If e.KeyCode = Keys.Enter Then
                                                      e.SuppressKeyPress = True
                                                      ConfirmarVinculo()
                                                  End If
                                              End Sub

            lblInfoResultados = New Label() With {
                .Text = "Selecione um cliente acima e informe código no cliente e revisão.",
                .Font = New Font("Segoe UI", 8.0!),
                .ForeColor = corSlate600,
                .Location = New Point(14, 70),
                .Size = New Size(455, 24),
                .TextAlign = ContentAlignment.MiddleLeft
            }

            btnCancelar = New Button() With {
                .Text = "Cancelar",
                .Location = New Point(475, 64),
                .Size = New Size(105, 34),
                .BackColor = Color.White,
                .ForeColor = corSlate700,
                .Font = New Font("Segoe UI", 8.75!, FontStyle.Regular),
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand,
                .DialogResult = DialogResult.Cancel
            }
            btnCancelar.FlatAppearance.BorderColor = corSlate200

            btnConfirmar = New Button() With {
                .Text = "✅  Vincular Cliente",
                .Location = New Point(588, 64),
                .Size = New Size(160, 34),
                .BackColor = corAmbarCliente,
                .ForeColor = Color.White,
                .Font = New Font("Segoe UI", 8.75!, FontStyle.Bold),
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand
            }
            btnConfirmar.FlatAppearance.BorderSize = 0
            AddHandler btnConfirmar.Click, Sub(s, e) ConfirmarVinculo()

            pnlInferior.Controls.AddRange({pnlSepInf, lblCliSel, txtClienteSel, lblNomeSel, txtNomeSel, lblCodCli, txtCodCli, lblRevCli, txtRevisaoCli, lblInfoResultados, btnCancelar, btnConfirmar})

            Me.CancelButton = btnCancelar

            Me.Controls.Add(pnlGrid)
            Me.Controls.Add(pnlInferior)
            Me.Controls.Add(pnlBusca)
            Me.Controls.Add(pnlHeader)
        End Sub

        Private Sub PesquisarClientes()
            Dim termo As String = If(txtBusca.Text, "").Trim()
            Dim uf As String = If(cboUFFiltro.SelectedItem IsNot Nothing, cboUFFiltro.SelectedItem.ToString(), "TODOS")

            _preenchendoGrid = True
            Try
                Me.Cursor = Cursors.WaitCursor
                dgvClientes.Rows.Clear()

                Dim sql As String = "SELECT TRIM(a1_cod) AS codigo, " &
                                    "       TRIM(COALESCE(a1_loja, '0001')) AS loja, " &
                                    "       TRIM(a1_nome) AS nome, " &
                                    "       TRIM(COALESCE(a1_nreduz, '')) AS fantasia, " &
                                    "       TRIM(COALESCE(a1_mun, '')) AS municipio, " &
                                    "       TRIM(COALESCE(a1_est, '')) AS uf, " &
                                    "       TRIM(COALESCE(a1_cgc, '')) AS cnpj " &
                                    "FROM public.sa1010 " &
                                    "WHERE COALESCE(d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                                    "  AND (@Termo = '' OR a1_cod ILIKE @LikeTermo OR a1_nome ILIKE @LikeTermo OR a1_nreduz ILIKE @LikeTermo OR a1_cgc ILIKE @LikeTermo) " &
                                    "  AND (@UF = 'TODOS' OR TRIM(a1_est) = @UF) " &
                                    "ORDER BY a1_nome " &
                                    "LIMIT 150;"

                Using conn As New NpgsqlConnection(_connString)
                    conn.Open()
                    Using cmd As New NpgsqlCommand(sql, conn)
                        cmd.Parameters.AddWithValue("@Termo", termo)
                        cmd.Parameters.AddWithValue("@LikeTermo", $"%{termo}%")
                        cmd.Parameters.AddWithValue("@UF", uf)

                        Using rdr = cmd.ExecuteReader()
                            While rdr.Read()
                                Dim cod As String = If(IsDBNull(rdr("codigo")), "", rdr("codigo").ToString().Trim())
                                Dim loja As String = If(IsDBNull(rdr("loja")), "0001", rdr("loja").ToString().Trim())
                                Dim nome As String = If(IsDBNull(rdr("nome")), "", rdr("nome").ToString().Trim())
                                Dim fant As String = If(IsDBNull(rdr("fantasia")), "", rdr("fantasia").ToString().Trim())
                                Dim mun As String = If(IsDBNull(rdr("municipio")), "", rdr("municipio").ToString().Trim())
                                Dim est As String = If(IsDBNull(rdr("uf")), "", rdr("uf").ToString().Trim())
                                Dim cidUf As String = If(String.IsNullOrEmpty(mun), est, If(String.IsNullOrEmpty(est), mun, $"{mun}/{est}"))
                                Dim cnpj As String = If(IsDBNull(rdr("cnpj")), "", rdr("cnpj").ToString().Trim())

                                If Not String.IsNullOrEmpty(cod) Then
                                    _clientesCadastradosCache.Add(cod.PadLeft(8, "0"c))
                                    dgvClientes.Rows.Add(cod, loja, nome, fant, cidUf, cnpj)
                                End If
                            End While
                        End Using
                    End Using
                End Using

                lblInfoResultados.Text = If(dgvClientes.Rows.Count = 0,
                    "Nenhum cliente encontrado na SA1010 para o filtro informado.",
                    $"{dgvClientes.Rows.Count} cliente(s) encontrado(s). Duplo clique foca o código no cliente.")

                If dgvClientes.Rows.Count > 0 Then
                    dgvClientes.Rows(0).Selected = True
                End If
            Catch ex As Exception
                lblInfoResultados.Text = "Erro ao consultar clientes no Protheus: " & ex.Message
            Finally
                _preenchendoGrid = False
                If dgvClientes.Rows.Count > 0 Then
                    PreencherCamposDaLinhaSelecionada()
                End If
                Me.Cursor = Cursors.Default
            End Try
        End Sub

        Private Sub PreencherCamposDaLinhaSelecionada()
            If dgvClientes.SelectedRows.Count = 0 Then Exit Sub
            Dim row = dgvClientes.SelectedRows(0)
            If row Is Nothing OrElse row.IsNewRow Then Exit Sub

            txtClienteSel.Text = If(row.Cells("Codigo").Value, "").ToString().Trim()
            txtNomeSel.Text = If(row.Cells("Nome").Value, "").ToString().Trim()
        End Sub

        Private Sub ConfirmarVinculo()
            Dim cli As String = txtClienteSel.Text.Trim().ToUpper()
            If String.IsNullOrEmpty(cli) Then
                MessageBox.Show("Selecione um cliente na lista ou informe o código do cliente.", "Cliente Obrigatório", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtBusca.Focus()
                Exit Sub
            End If
            If IsNumeric(cli) AndAlso cli.Length < 8 Then
                cli = cli.PadLeft(8, "0"c)
            End If

            Dim codcl As String = txtCodCli.Text.Trim().ToUpper()
            If String.IsNullOrEmpty(codcl) Then codcl = "S/CODIGO"

            Dim rev As String = txtRevisaoCli.Text.Trim().ToUpper()
            If String.IsNullOrEmpty(rev) Then rev = "00"

            Dim chave As String = $"{cli}|{codcl}|{rev}"
            If _chavesExistentes.Contains(chave) Then
                MessageBox.Show($"O vínculo '{cli} / {codcl} (Rev {rev})' já consta na lista deste produto.", "Vínculo Duplicado", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Exit Sub
            End If

            Dim nomeCli As String = txtNomeSel.Text.Trim()
            If Not _clientesCadastradosCache.Contains(cli) Then
                Dim clienteExiste As Boolean = False
                Try
                    Using conn As New NpgsqlConnection(_connString)
                        conn.Open()
                        Dim sql As String = "SELECT TRIM(a1_nome) FROM public.sa1010 WHERE (TRIM(a1_cod) = @Cli OR TRIM(a1_cod) = @CliPad) AND COALESCE(d_e_l_e_t_, '') NOT IN ('*', '  *') LIMIT 1;"
                        Using cmd As New NpgsqlCommand(sql, conn)
                            cmd.Parameters.AddWithValue("@Cli", cli)
                            cmd.Parameters.AddWithValue("@CliPad", cli.PadRight(8, " "c))
                            Dim res = cmd.ExecuteScalar()
                            If res IsNot Nothing AndAlso Not IsDBNull(res) Then
                                clienteExiste = True
                                If String.IsNullOrEmpty(nomeCli) Then nomeCli = res.ToString().Trim()
                            End If
                        End Using
                    End Using
                Catch ex As Exception
                    System.Diagnostics.Debug.WriteLine("Erro ao consultar cliente no SA1010: " & ex.Message)
                End Try

                If Not clienteExiste Then
                    Dim conf = MessageBox.Show($"O cliente '{cli}' não foi encontrado na tabela de clientes (SA1010) do Protheus." & vbCrLf & vbCrLf &
                                               "Deseja vincular este código mesmo assim?", "Cliente Não Localizado", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                    If conf <> DialogResult.Yes Then Exit Sub
                End If
            End If

            If String.IsNullOrEmpty(nomeCli) Then nomeCli = "CLIENTE VINCULADO"

            ClienteSelecionado = cli
            NomeClienteSelecionado = nomeCli
            CodigoNoClienteInformado = codcl
            RevisaoClienteInformada = rev

            Me.DialogResult = DialogResult.OK
            Me.Close()
        End Sub
    End Class

    ' =========================================================================
    ' MODAL COMPLETO DE PESQUISA E INSERÇÃO DE OPERAÇÃO (SH1010 -> SG2010)
    ' =========================================================================
    Private Class ModalInserirRoteiroSG2
        Inherits Form

        Public Property OperacaoInformada As String = "10"
        Public Property RecursoSelecionado As String = ""
        Public Property DescricaoInformada As String = ""
        Public Property SetupMinutos As Double = 0.0
        Public Property TempoPadraoMinutos As Double = 1.0

        Private ReadOnly _connString As String
        Private ReadOnly _codigoPai As String
        Private ReadOnly _opPadrao As String
        Private ReadOnly _opsExistentes As HashSet(Of String)
        Private ReadOnly _recursosCadastradosCache As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        Private txtBusca As TextBox
        Private btnPesquisar As Button
        Private dgvRecursos As DataGridView

        Private txtOperacao As TextBox
        Private txtRecursoSel As TextBox
        Private txtDescricaoOp As TextBox
        Private txtSetup As TextBox
        Private txtTempoPadrao As TextBox
        Private lblInfoResultados As Label
        Private btnCancelar As Button
        Private btnConfirmar As Button
        Private tmrDebounce As Timer

        Private _preenchendoGrid As Boolean = False

        Public Sub New(connString As String, codigoPai As String, Optional opPadrao As String = "10", Optional opsExistentes As IEnumerable(Of String) = Nothing)
            _connString = connString
            _codigoPai = If(codigoPai, "").Trim().ToUpper()
            _opPadrao = If(String.IsNullOrWhiteSpace(opPadrao), "10", opPadrao.Trim())
            _opsExistentes = If(opsExistentes IsNot Nothing, New HashSet(Of String)(opsExistentes, StringComparer.OrdinalIgnoreCase), New HashSet(Of String)(StringComparer.OrdinalIgnoreCase))

            InicializarModal()

            AddHandler Me.Shown, Sub(s, e)
                                    PesquisarRecursos()
                                    txtBusca.Focus()
                                End Sub
            AddHandler Me.FormClosed, Sub(s, e)
                                          If tmrDebounce IsNot Nothing Then
                                              tmrDebounce.Stop()
                                              tmrDebounce.Dispose()
                                          End If
                                      End Sub
        End Sub

        Private Sub InicializarModal()
            Dim corSlate900 As Color = Color.FromArgb(15, 23, 42)
            Dim corSlate700 As Color = Color.FromArgb(51, 65, 85)
            Dim corSlate600 As Color = Color.FromArgb(71, 85, 105)
            Dim corSlate200 As Color = Color.FromArgb(226, 232, 240)
            Dim corSlate100 As Color = Color.FromArgb(241, 245, 249)
            Dim corSlate50 As Color = Color.FromArgb(248, 250, 252)
            Dim corAzulRoteiro As Color = Color.FromArgb(30, 58, 138)

            Me.Text = "Inserir Operação no Roteiro Produtivo (SG2010 / SH1010)"
            Me.Size = New Size(780, 520)
            Me.StartPosition = FormStartPosition.CenterParent
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.BackColor = corSlate50
            Me.Font = New Font("Segoe UI", 9.0!, FontStyle.Regular)

            tmrDebounce = New Timer() With {.Interval = 350}
            AddHandler tmrDebounce.Tick, Sub(s, e)
                                             tmrDebounce.Stop()
                                             PesquisarRecursos()
                                         End Sub

            ' 1. Cabeçalho
            Dim pnlHeader As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 46,
                .BackColor = corSlate900,
                .Padding = New Padding(14, 0, 14, 0)
            }

            Dim lblTituloModal As New Label() With {
                .Text = "⚙️  Inserir Operação no Roteiro Produtivo (SG2010 / SH1010)",
                .Font = New Font("Segoe UI", 10.0!, FontStyle.Bold),
                .ForeColor = Color.White,
                .Location = New Point(14, 12),
                .AutoSize = True
            }

            Dim lblBadgePai As New Label() With {
                .Text = If(String.IsNullOrEmpty(_codigoPai), "PRODUTO", $"PAI: {_codigoPai}"),
                .Dock = DockStyle.Right,
                .Width = 155,
                .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold),
                .ForeColor = Color.FromArgb(191, 219, 254),
                .BackColor = Color.FromArgb(30, 41, 59),
                .TextAlign = ContentAlignment.MiddleCenter
            }

            pnlHeader.Controls.Add(lblTituloModal)
            pnlHeader.Controls.Add(lblBadgePai)

            ' 2. Painel de Pesquisa
            Dim pnlBusca As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 58,
                .BackColor = Color.White
            }

            Dim lblPesq As New Label() With {
                .Text = "PESQUISAR RECURSO / CENTRO DE TRABALHO (CÓDIGO, DESCRIÇÃO OU CENTRO DE CUSTO):",
                .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold),
                .ForeColor = corSlate600,
                .Location = New Point(14, 6),
                .AutoSize = True
            }

            txtBusca = New TextBox() With {
                .Location = New Point(14, 23),
                .Size = New Size(584, 24),
                .Font = New Font("Segoe UI", 9.0!, FontStyle.Regular),
                .CharacterCasing = CharacterCasing.Upper
            }
            AddHandler txtBusca.TextChanged, Sub(s, e)
                                                 tmrDebounce.Stop()
                                                 tmrDebounce.Start()
                                             End Sub
            AddHandler txtBusca.KeyDown, Sub(s, e)
                                             If e.KeyCode = Keys.Enter Then
                                                 tmrDebounce.Stop()
                                                 PesquisarRecursos()
                                                 e.SuppressKeyPress = True
                                             ElseIf e.KeyCode = Keys.Down AndAlso dgvRecursos.Rows.Count > 0 Then
                                                 dgvRecursos.Focus()
                                             End If
                                         End Sub

            btnPesquisar = New Button() With {
                .Text = "🔍 Pesquisar",
                .Location = New Point(606, 22),
                .Size = New Size(142, 26),
                .BackColor = Color.FromArgb(30, 41, 59),
                .ForeColor = Color.White,
                .Font = New Font("Segoe UI", 8.5!, FontStyle.Bold),
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand
            }
            btnPesquisar.FlatAppearance.BorderSize = 0
            AddHandler btnPesquisar.Click, Sub(s, e)
                                               tmrDebounce.Stop()
                                               PesquisarRecursos()
                                           End Sub

            Dim pnlSepBusca As New Panel() With {.Dock = DockStyle.Bottom, .Height = 1, .BackColor = corSlate200}
            pnlBusca.Controls.AddRange({lblPesq, txtBusca, btnPesquisar, pnlSepBusca})

            ' 3. Grid de Recursos (SH1010)
            Dim pnlGrid As New Panel() With {
                .Dock = DockStyle.Fill,
                .BackColor = corSlate50,
                .Padding = New Padding(14, 8, 14, 8)
            }

            dgvRecursos = New DataGridView() With {
                .Dock = DockStyle.Fill,
                .BackgroundColor = Color.White,
                .BorderStyle = BorderStyle.FixedSingle,
                .AllowUserToAddRows = False,
                .AllowUserToDeleteRows = False,
                .ReadOnly = True,
                .MultiSelect = False,
                .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                .RowHeadersVisible = False,
                .EnableHeadersVisualStyles = False,
                .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                .GridColor = corSlate200
            }
            dgvRecursos.ColumnHeadersDefaultCellStyle.BackColor = corSlate100
            dgvRecursos.ColumnHeadersDefaultCellStyle.ForeColor = corSlate700
            dgvRecursos.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 8.0!, FontStyle.Bold)
            dgvRecursos.ColumnHeadersHeight = 28
            dgvRecursos.RowTemplate.Height = 24
            dgvRecursos.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254)
            dgvRecursos.DefaultCellStyle.SelectionForeColor = corSlate900
            dgvRecursos.AlternatingRowsDefaultCellStyle.BackColor = corSlate50

            Dim colCod As New DataGridViewTextBoxColumn() With {.Name = "Codigo", .HeaderText = "RECURSO", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 115}
            colCod.DefaultCellStyle.Font = New Font("Segoe UI", 8.5!, FontStyle.Bold)

            Dim colDesc As New DataGridViewTextBoxColumn() With {.Name = "Descricao", .HeaderText = "DESCRIÇÃO DO RECURSO / CENTRO DE TRABALHO", .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill}

            Dim colCC As New DataGridViewTextBoxColumn() With {.Name = "CCusto", .HeaderText = "CENTRO DE CUSTO", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 140}
            colCC.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

            dgvRecursos.Columns.AddRange({colCod, colDesc, colCC})

            AddHandler dgvRecursos.SelectionChanged, Sub(s, e)
                                                         If Not _preenchendoGrid Then PreencherCamposDaLinhaSelecionada()
                                                     End Sub
            AddHandler dgvRecursos.CellClick, Sub(s, e)
                                                  If e.RowIndex >= 0 Then PreencherCamposDaLinhaSelecionada()
                                              End Sub
            AddHandler dgvRecursos.CellDoubleClick, Sub(s, e)
                                                        If e.RowIndex >= 0 Then
                                                            PreencherCamposDaLinhaSelecionada()
                                                            txtTempoPadrao.Focus()
                                                            txtTempoPadrao.SelectAll()
                                                        End If
                                                    End Sub

            pnlGrid.Controls.Add(dgvRecursos)

            ' 4. Painel Inferior
            Dim pnlInferior As New Panel() With {
                .Dock = DockStyle.Bottom,
                .Height = 115,
                .BackColor = corSlate50
            }

            Dim pnlSepInf As New Panel() With {.Dock = DockStyle.Top, .Height = 1, .BackColor = corSlate200}

            Dim lblOp As New Label() With {.Text = "OPERAÇÃO:", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corAzulRoteiro, .Location = New Point(14, 10), .AutoSize = True}
            txtOperacao = New TextBox() With {.Location = New Point(14, 26), .Size = New Size(68, 24), .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold), .TextAlign = HorizontalAlignment.Center, .Text = _opPadrao}

            Dim lblRec As New Label() With {.Text = "RECURSO:", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corSlate600, .Location = New Point(90, 10), .AutoSize = True}
            txtRecursoSel = New TextBox() With {.Location = New Point(90, 26), .Size = New Size(95, 24), .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold), .CharacterCasing = CharacterCasing.Upper}

            Dim lblDescOp As New Label() With {.Text = "DESCRIÇÃO DA OPERAÇÃO:", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corSlate600, .Location = New Point(193, 10), .AutoSize = True}
            txtDescricaoOp = New TextBox() With {.Location = New Point(193, 26), .Size = New Size(285, 24), .Font = New Font("Segoe UI", 9.0!), .MaxLength = 30}

            Dim lblStp As New Label() With {.Text = "SETUP (MIN):", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corSlate600, .Location = New Point(486, 10), .AutoSize = True}
            txtSetup = New TextBox() With {.Location = New Point(486, 26), .Size = New Size(105, 24), .Font = New Font("Segoe UI", 9.0!), .TextAlign = HorizontalAlignment.Right, .Text = "0,00"}

            Dim lblTmp As New Label() With {.Text = "TEMPO PADRÃO (MIN):", .Font = New Font("Segoe UI", 7.5!, FontStyle.Bold), .ForeColor = corAzulRoteiro, .Location = New Point(599, 10), .AutoSize = True}
            txtTempoPadrao = New TextBox() With {.Location = New Point(599, 26), .Size = New Size(149, 24), .Font = New Font("Segoe UI", 10.0!, FontStyle.Bold), .TextAlign = HorizontalAlignment.Right, .Text = "1,000"}
            AddHandler txtTempoPadrao.KeyDown, Sub(s, e)
                                                   If e.KeyCode = Keys.Enter Then
                                                       e.SuppressKeyPress = True
                                                       ConfirmarOperacao()
                                                   End If
                                               End Sub

            lblInfoResultados = New Label() With {
                .Text = "Selecione um recurso acima e informe sequência, setup e tempo padrão.",
                .Font = New Font("Segoe UI", 8.0!),
                .ForeColor = corSlate600,
                .Location = New Point(14, 70),
                .Size = New Size(455, 24),
                .TextAlign = ContentAlignment.MiddleLeft
            }

            btnCancelar = New Button() With {
                .Text = "Cancelar",
                .Location = New Point(475, 64),
                .Size = New Size(105, 34),
                .BackColor = Color.White,
                .ForeColor = corSlate700,
                .Font = New Font("Segoe UI", 8.75!, FontStyle.Regular),
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand,
                .DialogResult = DialogResult.Cancel
            }
            btnCancelar.FlatAppearance.BorderColor = corSlate200

            btnConfirmar = New Button() With {
                .Text = "✅  Inserir Operação",
                .Location = New Point(588, 64),
                .Size = New Size(160, 34),
                .BackColor = corAzulRoteiro,
                .ForeColor = Color.White,
                .Font = New Font("Segoe UI", 8.75!, FontStyle.Bold),
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand
            }
            btnConfirmar.FlatAppearance.BorderSize = 0
            AddHandler btnConfirmar.Click, Sub(s, e) ConfirmarOperacao()

            pnlInferior.Controls.AddRange({pnlSepInf, lblOp, txtOperacao, lblRec, txtRecursoSel, lblDescOp, txtDescricaoOp, lblStp, txtSetup, lblTmp, txtTempoPadrao, lblInfoResultados, btnCancelar, btnConfirmar})

            Me.CancelButton = btnCancelar

            Me.Controls.Add(pnlGrid)
            Me.Controls.Add(pnlInferior)
            Me.Controls.Add(pnlBusca)
            Me.Controls.Add(pnlHeader)
        End Sub

        Private Sub PesquisarRecursos()
            Dim termo As String = If(txtBusca.Text, "").Trim()

            _preenchendoGrid = True
            Try
                Me.Cursor = Cursors.WaitCursor
                dgvRecursos.Rows.Clear()

                Dim sql As String = "SELECT TRIM(h1_codigo) AS codigo, " &
                                    "       TRIM(h1_descri) AS descricao, " &
                                    "       TRIM(COALESCE(h1_ccusto, '')) AS ccusto " &
                                    "FROM public.sh1010 " &
                                    "WHERE COALESCE(d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                                    "  AND (@Termo = '' OR h1_codigo ILIKE @LikeTermo OR h1_descri ILIKE @LikeTermo OR h1_ccusto ILIKE @LikeTermo) " &
                                    "ORDER BY h1_codigo " &
                                    "LIMIT 150;"

                Using conn As New NpgsqlConnection(_connString)
                    conn.Open()
                    Using cmd As New NpgsqlCommand(sql, conn)
                        cmd.Parameters.AddWithValue("@Termo", termo)
                        cmd.Parameters.AddWithValue("@LikeTermo", $"%{termo}%")

                        Using rdr = cmd.ExecuteReader()
                            While rdr.Read()
                                Dim cod As String = If(IsDBNull(rdr("codigo")), "", rdr("codigo").ToString().Trim())
                                Dim desc As String = If(IsDBNull(rdr("descricao")), "", rdr("descricao").ToString().Trim())
                                Dim cc As String = If(IsDBNull(rdr("ccusto")), "", rdr("ccusto").ToString().Trim())

                                If Not String.IsNullOrEmpty(cod) Then
                                    _recursosCadastradosCache.Add(cod)
                                    dgvRecursos.Rows.Add(cod, desc, cc)
                                End If
                            End While
                        End Using
                    End Using
                End Using

                lblInfoResultados.Text = If(dgvRecursos.Rows.Count = 0,
                    "Nenhum recurso encontrado na SH1010 para o filtro informado.",
                    $"{dgvRecursos.Rows.Count} recurso(s) encontrado(s). Duplo clique foca o tempo padrão.")

                If dgvRecursos.Rows.Count > 0 Then
                    dgvRecursos.Rows(0).Selected = True
                End If
            Catch ex As Exception
                lblInfoResultados.Text = "Erro ao consultar recursos no Protheus: " & ex.Message
            Finally
                _preenchendoGrid = False
                If dgvRecursos.Rows.Count > 0 Then
                    PreencherCamposDaLinhaSelecionada()
                End If
                Me.Cursor = Cursors.Default
            End Try
        End Sub

        Private Sub PreencherCamposDaLinhaSelecionada()
            If dgvRecursos.SelectedRows.Count = 0 Then Exit Sub
            Dim row = dgvRecursos.SelectedRows(0)
            If row Is Nothing OrElse row.IsNewRow Then Exit Sub

            txtRecursoSel.Text = If(row.Cells("Codigo").Value, "").ToString().Trim()
            Dim descVal As String = If(row.Cells("Descricao").Value, "").ToString().Trim()
            If descVal.Length > 30 Then descVal = descVal.Substring(0, 30)
            txtDescricaoOp.Text = descVal
        End Sub

        Private Sub ConfirmarOperacao()
            Dim op As String = txtOperacao.Text.Trim()
            If String.IsNullOrEmpty(op) Then
                MessageBox.Show("Informe a sequência da operação (ex: 10, 20).", "Operação Obrigatória", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtOperacao.Focus()
                Exit Sub
            End If
            If IsNumeric(op) AndAlso op.Length = 1 Then op = "0" & op

            If _opsExistentes.Contains(op) Then
                MessageBox.Show($"A operação '{op}' já consta no roteiro deste produto. Informe outra sequência.", "Operação Duplicada", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtOperacao.Focus()
                txtOperacao.SelectAll()
                Exit Sub
            End If

            Dim rec As String = txtRecursoSel.Text.Trim().ToUpper()
            If String.IsNullOrEmpty(rec) Then
                MessageBox.Show("Selecione um recurso na lista ou informe o código do recurso.", "Recurso Obrigatório", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtBusca.Focus()
                Exit Sub
            End If

            Dim descOp As String = txtDescricaoOp.Text.Trim()
            If Not _recursosCadastradosCache.Contains(rec) Then
                Dim recursoExiste As Boolean = False
                Try
                    Using conn As New NpgsqlConnection(_connString)
                        conn.Open()
                        Dim sql As String = "SELECT TRIM(h1_descri) FROM public.sh1010 WHERE TRIM(h1_codigo) = @Rec AND COALESCE(d_e_l_e_t_, '') NOT IN ('*', '  *') LIMIT 1;"
                        Using cmd As New NpgsqlCommand(sql, conn)
                            cmd.Parameters.AddWithValue("@Rec", rec)
                            Dim res = cmd.ExecuteScalar()
                            If res IsNot Nothing AndAlso Not IsDBNull(res) Then
                                recursoExiste = True
                                If String.IsNullOrEmpty(descOp) Then descOp = res.ToString().Trim()
                            End If
                        End Using
                    End Using
                Catch ex As Exception
                    System.Diagnostics.Debug.WriteLine("Erro ao consultar recurso no SH1010: " & ex.Message)
                End Try

                If Not recursoExiste Then
                    Dim conf = MessageBox.Show($"O recurso '{rec}' não foi localizado na tabela de recursos (SH1010) do Protheus." & vbCrLf & vbCrLf &
                                               "Deseja adicioná-lo ao roteiro mesmo assim?", "Recurso Não Localizado", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                    If conf <> DialogResult.Yes Then Exit Sub
                End If
            End If

            If String.IsNullOrEmpty(descOp) Then descOp = "PROCESSO PRODUTIVO"
            If descOp.Length > 30 Then descOp = descOp.Substring(0, 30)

            Dim setupMin As Double = ConverterParaDecimalSeguro(txtSetup.Text)
            If setupMin < 0 Then
                MessageBox.Show("O tempo de setup não pode ser negativo.", "Setup Inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtSetup.Focus()
                txtSetup.SelectAll()
                Exit Sub
            End If

            Dim cicloMin As Double = ConverterParaDecimalSeguro(txtTempoPadrao.Text)
            If cicloMin <= 0 Then
                MessageBox.Show("O tempo padrão da operação deve ser maior que zero.", "Tempo Padrão Inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtTempoPadrao.Focus()
                txtTempoPadrao.SelectAll()
                Exit Sub
            End If

            OperacaoInformada = op
            RecursoSelecionado = rec
            DescricaoInformada = descOp
            SetupMinutos = setupMin
            TempoPadraoMinutos = cicloMin

            Me.DialogResult = DialogResult.OK
            Me.Close()
        End Sub
    End Class

    ' =========================================================================
    ' SINCRONIZAÇÃO MULTINÍVEL DA BOM (SOLID EDGE -> PROTHEUS SG1010)
    ' =========================================================================
    Private Sub btnSincronizarBOM_Click(sender As Object, e As EventArgs)
        ExecutarFluxoSincronizacaoBOM()
    End Sub

    Public Sub ExecutarFluxoSincronizacaoBOM()
        Try
            Me.Cursor = Cursors.WaitCursor
            lblStatus.Text = "Lendo árvore Pai → Filho direto da BOM do Solid Edge..."
            Application.DoEvents()

            Dim relacoes = ExtrairRelacoesPaiFilhoDaBOM()
            If relacoes Is Nothing OrElse relacoes.Count = 0 Then
                Me.Cursor = Cursors.Default
                lblStatus.Text = "Nenhuma relação de estrutura encontrada na BOM."
                MessageBox.Show(
                    "Não foi possível extrair itens de estrutura da BOM." & vbCrLf & vbCrLf &
                    "Certifique-se de que o documento ativo no Solid Edge é um conjunto (.ASM) com componentes ou carregue primeiro a estrutura (Est. BOM).",
                    "Sincronizar Estrutura da BOM", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Exit Sub
            End If

            Me.Cursor = Cursors.Default
            Using modal As New ModalSincronizarBOMProtheus(connStringProtheus, apiProtheusBase, CodigoProduto, relacoes)
                If modal.ShowDialog(Me) = DialogResult.OK Then
                    CarregarTodosModulos(CodigoProduto)
                    lblStatus.Text = $"Estrutura de {CodigoProduto} sincronizada com sucesso a partir da BOM!"
                Else
                    lblStatus.Text = "Sincronização da BOM cancelada."
                End If
            End Using
        Catch ex As Exception
            Me.Cursor = Cursors.Default
            MessageBox.Show("Erro ao preparar sincronização da BOM: " & ex.Message, "Erro BOM → Protheus", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Shared Function RemoverExtensoesECodInstanciaCAD(nomeOuCaminho As String) As String
        If String.IsNullOrWhiteSpace(nomeOuCaminho) Then Return ""
        Dim s As String = nomeOuCaminho.Trim()
        If s.Contains("\"c) OrElse s.Contains("/"c) Then
            s = IO.Path.GetFileName(s)
        End If

        ' Remove sufixo de instância usado pelo Solid Edge no Occurrence.Name (ex.: peca.psm:1)
        s = Regex.Replace(s, ":\d+$", "").Trim()

        Dim anterior As String
        Do
            anterior = s
            s = Regex.Replace(s, "(\.(par|psm|asm|prt|dft|dwg|dxf|pdf))+$", "", RegexOptions.IgnoreCase).Trim()
            s = Regex.Replace(s, "(\s+(par|psm|asm|prt|dft))+$", "", RegexOptions.IgnoreCase).Trim()
        Loop While s <> anterior

        Return s
    End Function

    Private Shared Function ResolverCodigoItemEstruturaBOM(caminhoOuNome As String, codPai As String, codPrefixoBase As String) As String
        Dim nomeSemExt As String = RemoverExtensoesECodInstanciaCAD(caminhoOuNome)
        If String.IsNullOrWhiteSpace(nomeSemExt) Then Return ""

        Dim codRaw As String = ObterCodigoProtheusLimpo(nomeSemExt)
        If String.IsNullOrEmpty(codRaw) Then Return ""

        Dim compartilhaPrefixo As Boolean =
            codRaw.Equals(codPai, StringComparison.OrdinalIgnoreCase) OrElse
            (Not String.IsNullOrEmpty(codPrefixoBase) AndAlso codRaw.Equals(codPrefixoBase, StringComparison.OrdinalIgnoreCase))

        If compartilhaPrefixo Then
            Dim mSuf As Match = Regex.Match(nomeSemExt, "_(\d+)$")
            If mSuf.Success Then
                Return $"{codRaw}_{mSuf.Groups(1).Value}"
            End If
        End If

        Return codRaw
    End Function

    Private Function ExtrairRelacoesPaiFilhoDaBOM() As List(Of ItemBomRelacao)
        Dim resultado As New List(Of ItemBomRelacao)()

        ' Mapa auxiliar de títulos já extraídos na TabelaBOMCAD (evita reabrir arquivos .par/.psm fechados)
        Dim titulosCache As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        If TabelaBOMCAD IsNot Nothing AndAlso TabelaBOMCAD.Rows.Count > 0 Then
            For Each r As DataRow In TabelaBOMCAD.Rows
                Dim arq = If(TabelaBOMCAD.Columns.Contains("Arquivo") AndAlso Not IsDBNull(r("Arquivo")), Convert.ToString(r("Arquivo")), "")
                Dim tit = If(TabelaBOMCAD.Columns.Contains("Título") AndAlso Not IsDBNull(r("Título")), Convert.ToString(r("Título")).Trim(), "")
                If String.IsNullOrWhiteSpace(arq) OrElse String.IsNullOrWhiteSpace(tit) Then Continue For

                Dim nomeSemExt = RemoverExtensoesECodInstanciaCAD(arq)
                Dim codLimpo = ObterCodigoProtheusLimpo(nomeSemExt)
                If Not String.IsNullOrEmpty(codLimpo) AndAlso Not titulosCache.ContainsKey(codLimpo) Then
                    titulosCache(codLimpo) = tit
                End If

                If Not String.IsNullOrEmpty(nomeSemExt) AndAlso Not titulosCache.ContainsKey(nomeSemExt) Then
                    titulosCache(nomeSemExt) = tit
                End If
            Next
        End If

        ' Resolve o documento ativo no Solid Edge com fallback caso DocumentoAtivoCAD esteja nulo ou desconectado
        Dim docRaiz As Object = DocumentoAtivoCAD
        Dim pathRaiz As String = ""
        If docRaiz IsNot Nothing Then
            Try
                pathRaiz = CStr(docRaiz.FullName)
            Catch
                docRaiz = Nothing
                pathRaiz = ""
            End Try
        End If

        If docRaiz Is Nothing Then
            Try
                Dim seAppFallback As Object = SolidEdgeFactory.GetApp(False)
                If seAppFallback IsNot Nothing AndAlso seAppFallback.Documents IsNot Nothing AndAlso CInt(seAppFallback.Documents.Count) > 0 Then
                    docRaiz = seAppFallback.ActiveDocument
                    If docRaiz IsNot Nothing Then
                        pathRaiz = CStr(docRaiz.FullName)
                    End If
                End If
            Catch
                docRaiz = Nothing
                pathRaiz = ""
            End Try
        End If

        ' Fonte 1 (Prioritária): Leitura direta de Occurrences do documento .ASM ativo no Solid Edge
        If docRaiz IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(pathRaiz) AndAlso
           IO.Path.GetExtension(pathRaiz).Equals(".asm", StringComparison.OrdinalIgnoreCase) Then
            Dim appObj As Object = Nothing
            Try
                appObj = docRaiz.Application
            Catch
                Try
                    appObj = SolidEdgeFactory.GetApp(False)
                Catch
                    appObj = Nothing
                End Try
            End Try

            Dim conjuntosExpandidos As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            Dim coletarDeConjunto As Action(Of Object, String, Integer, String, String) = Nothing
            coletarDeConjunto = Sub(docAsm As Object, caminhoAsm As String, nivelFilhos As Integer, codPai As String, codPrefixoBase As String)
                                    If docAsm Is Nothing OrElse nivelFilhos > 20 Then Exit Sub
                                    Dim chaveConjunto As String = If(Not String.IsNullOrWhiteSpace(caminhoAsm), caminhoAsm.Trim(), codPai)
                                    If String.IsNullOrEmpty(codPai) OrElse String.IsNullOrEmpty(chaveConjunto) OrElse conjuntosExpandidos.Contains(chaveConjunto) Then Exit Sub
                                    conjuntosExpandidos.Add(chaveConjunto)

                                    Dim occsObj As Object = Nothing
                                    Dim count As Integer = 0
                                    Try
                                        occsObj = docAsm.Occurrences
                                        If occsObj IsNot Nothing Then
                                            count = CInt(occsObj.Count)
                                        End If
                                    Catch
                                        count = 0
                                    End Try
                                    If count <= 0 Then Exit Sub

                                    Dim filhosAgrupados As New Dictionary(Of String, (Qtd As Double, Titulo As String, TipoArq As String, SubPath As String, FonteNome As String, EhSubassembly As Boolean, SubDoc As Object, AbriuTemp As Boolean))(StringComparer.OrdinalIgnoreCase)

                                    For i As Integer = 1 To count
                                        Try
                                            Dim occ As Object = occsObj.Item(i)
                                            If occ Is Nothing Then Continue For

                                            Dim occName As String = ""
                                            Try : occName = CStr(occ.Name) : Catch : End Try

                                            Dim ehSubassembly As Boolean = False
                                            Try : ehSubassembly = CBool(occ.Subassembly) : Catch : End Try

                                            Dim subPath As String = ""
                                            Try : subPath = CStr(occ.OccurrenceFileName) : Catch : End Try

                                            Dim subDoc As Object = Nothing
                                            Try : subDoc = occ.OccurrenceDocument : Catch : End Try

                                            If String.IsNullOrWhiteSpace(subPath) AndAlso subDoc IsNot Nothing Then
                                                Try : subPath = CStr(subDoc.FullName) : Catch : End Try
                                            End If

                                            Dim fonteNomeItem As String = If(Not String.IsNullOrWhiteSpace(subPath), subPath, occName)
                                            Dim codFilho As String = ResolverCodigoItemEstruturaBOM(fonteNomeItem, codPai, codPrefixoBase)
                                            If String.IsNullOrEmpty(codFilho) OrElse codFilho.Equals(codPai, StringComparison.OrdinalIgnoreCase) Then Continue For

                                            Dim tipoArq As String = If(Not String.IsNullOrWhiteSpace(subPath), IO.Path.GetExtension(subPath).Replace(".", "").ToUpperInvariant(), "")
                                            If String.IsNullOrWhiteSpace(tipoArq) Then
                                                tipoArq = If(ehSubassembly, "ASM", "PAR")
                                            End If

                                            Dim qLocal As Double = 1.0
                                            Try
                                                Dim qObj = occ.Quantity
                                                If qObj IsNot Nothing Then
                                                    Dim qParsed = ConverterParaDecimalSeguro(qObj.ToString())
                                                    If qParsed > 0 Then qLocal = qParsed
                                                End If
                                            Catch
                                            End Try

                                            If filhosAgrupados.ContainsKey(codFilho) Then
                                                Dim atual = filhosAgrupados(codFilho)
                                                filhosAgrupados(codFilho) = (atual.Qtd + qLocal, atual.Titulo, atual.TipoArq, atual.SubPath, atual.FonteNome, atual.EhSubassembly OrElse ehSubassembly, If(atual.SubDoc Is Nothing, subDoc, atual.SubDoc), atual.AbriuTemp)
                                            Else
                                                Dim abriuTemp As Boolean = False
                                                If subDoc Is Nothing AndAlso (tipoArq = "ASM" OrElse ehSubassembly) AndAlso appObj IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(subPath) AndAlso IO.File.Exists(subPath) Then
                                                    Try
                                                        subDoc = appObj.Documents.Open(subPath)
                                                        abriuTemp = (subDoc IsNot Nothing)
                                                    Catch
                                                        subDoc = Nothing
                                                    End Try
                                                End If

                                                Dim chaveTitSemExt = RemoverExtensoesECodInstanciaCAD(fonteNomeItem)
                                                Dim tituloItem As String = ""
                                                If titulosCache.ContainsKey(chaveTitSemExt) Then
                                                    tituloItem = titulosCache(chaveTitSemExt)
                                                ElseIf titulosCache.ContainsKey(codFilho) Then
                                                    tituloItem = titulosCache(codFilho)
                                                End If
                                                If String.IsNullOrWhiteSpace(tituloItem) AndAlso subDoc IsNot Nothing Then
                                                    tituloItem = ObterTituloDocumentoCOM(subDoc)
                                                End If
                                                If String.IsNullOrWhiteSpace(tituloItem) Then
                                                    tituloItem = chaveTitSemExt
                                                End If

                                                filhosAgrupados(codFilho) = (qLocal, tituloItem, tipoArq, subPath, fonteNomeItem, ehSubassembly, subDoc, abriuTemp)
                                            End If
                                        Catch
                                        End Try
                                    Next

                                    For Each kv In filhosAgrupados
                                        resultado.Add(New ItemBomRelacao() With {
                                            .Nivel = nivelFilhos,
                                            .CodigoPai = codPai,
                                            .CodigoFilho = kv.Key,
                                            .TituloCAD = kv.Value.Titulo,
                                            .TipoArquivoCAD = kv.Value.TipoArq,
                                            .QuantidadeBOM = kv.Value.Qtd
                                        })

                                        Dim ehAsmFilho As Boolean = (kv.Value.TipoArq = "ASM" OrElse kv.Value.EhSubassembly)
                                        If ehAsmFilho AndAlso kv.Value.SubDoc IsNot Nothing Then
                                            Dim caminhoFilhoAsm As String = kv.Value.SubPath
                                            If String.IsNullOrWhiteSpace(caminhoFilhoAsm) Then
                                                Try : caminhoFilhoAsm = CStr(kv.Value.SubDoc.FullName) : Catch : End Try
                                            End If
                                            Dim prefixoFilho As String = ObterCodigoProtheusLimpo(RemoverExtensoesECodInstanciaCAD(kv.Value.FonteNome))
                                            coletarDeConjunto(kv.Value.SubDoc, caminhoFilhoAsm, nivelFilhos + 1, kv.Key, prefixoFilho)
                                        End If

                                        If kv.Value.AbriuTemp AndAlso kv.Value.SubDoc IsNot Nothing Then
                                            Try
                                                kv.Value.SubDoc.Close(False)
                                            Catch
                                            End Try
                                        End If
                                    Next
                                End Sub

            Dim codRaizPai As String = ObterCodigoProtheusLimpo(pathRaiz)
            If String.IsNullOrEmpty(codRaizPai) Then codRaizPai = CodigoProduto
            coletarDeConjunto(docRaiz, pathRaiz, 1, codRaizPai, codRaizPai)
        End If

        ' Fonte 2 (Fallback): Reconstrução a partir de TabelaBOMCAD quando já carregada no grid principal
        If resultado.Count = 0 AndAlso TabelaBOMCAD IsNot Nothing AndAlso TabelaBOMCAD.Rows.Count > 0 Then
            Dim paiPorNivel As New Dictionary(Of Integer, (Codigo As String, PrefixoBase As String, QtdeAcum As Double))()
            Dim chavesAdicionadas As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim temColunaTipoLinha As Boolean = TabelaBOMCAD.Columns.Contains("TipoLinha")

            For Each row As DataRow In TabelaBOMCAD.Rows
                If temColunaTipoLinha AndAlso Not IsDBNull(row("TipoLinha")) Then
                    Dim tipoLinha As String = Convert.ToString(row("TipoLinha")).Trim().ToUpperInvariant()
                    If Not String.IsNullOrEmpty(tipoLinha) AndAlso tipoLinha <> "PECA" Then Continue For
                End If

                Dim tipoArq As String = If(TabelaBOMCAD.Columns.Contains("TipoArquivo") AndAlso Not IsDBNull(row("TipoArquivo")), Convert.ToString(row("TipoArquivo")).Trim().ToUpper(), "")
                If tipoArq = "PROC" OrElse tipoArq = "MAT" Then Continue For

                Dim niv As Integer = If(TabelaBOMCAD.Columns.Contains("Nivel") AndAlso Not IsDBNull(row("Nivel")), Convert.ToInt32(row("Nivel")), 0)
                Dim arq As String = If(TabelaBOMCAD.Columns.Contains("Arquivo") AndAlso Not IsDBNull(row("Arquivo")), Convert.ToString(row("Arquivo")), "")
                If String.IsNullOrWhiteSpace(arq) Then Continue For

                Dim qtdAcum As Double = If(TabelaBOMCAD.Columns.Contains("Qtde") AndAlso Not IsDBNull(row("Qtde")), Convert.ToDouble(row("Qtde")), 1.0)
                If qtdAcum <= 0 Then qtdAcum = 1.0

                Dim titulo As String = If(TabelaBOMCAD.Columns.Contains("Título") AndAlso Not IsDBNull(row("Título")), Convert.ToString(row("Título")).Trim(), "")
                If String.IsNullOrWhiteSpace(titulo) Then titulo = RemoverExtensoesECodInstanciaCAD(arq)

                Dim prefixoBruto As String = ObterCodigoProtheusLimpo(RemoverExtensoesECodInstanciaCAD(arq))
                If niv = 0 OrElse Not paiPorNivel.ContainsKey(niv - 1) Then
                    If String.IsNullOrEmpty(prefixoBruto) Then Continue For
                    paiPorNivel(niv) = (prefixoBruto, prefixoBruto, qtdAcum)
                    Continue For
                End If

                Dim infoPai = paiPorNivel(niv - 1)
                Dim codPai As String = infoPai.Codigo
                Dim cod As String = ResolverCodigoItemEstruturaBOM(arq, codPai, infoPai.PrefixoBase)
                If String.IsNullOrEmpty(cod) Then Continue For

                paiPorNivel(niv) = (cod, prefixoBruto, qtdAcum)

                If niv >= 1 AndAlso Not String.IsNullOrEmpty(codPai) AndAlso Not codPai.Equals(cod, StringComparison.OrdinalIgnoreCase) Then
                    Dim qtdUnit As Double = If(infoPai.QtdeAcum > 0, qtdAcum / infoPai.QtdeAcum, qtdAcum)
                    If qtdUnit <= 0 Then qtdUnit = 1.0
                    Dim chaveRel As String = $"{codPai}|{cod}"
                    If Not chavesAdicionadas.Contains(chaveRel) Then
                        chavesAdicionadas.Add(chaveRel)
                        resultado.Add(New ItemBomRelacao() With {
                            .Nivel = niv,
                            .CodigoPai = codPai,
                            .CodigoFilho = cod,
                            .TituloCAD = titulo,
                            .TipoArquivoCAD = tipoArq,
                            .QuantidadeBOM = qtdUnit
                        })
                    End If
                End If
            Next
        End If

        Return resultado
    End Function

    Private Function ObterTituloDocumentoCOM(docObj As Object) As String
        If docObj Is Nothing Then Return ""
        Try
            Dim propSets As Object = docObj.Properties
            For Each propSet As Object In propSets
                For Each prop As Object In propSet
                    If prop Is Nothing Then Continue For
                    Dim nome As String = ""
                    Try : nome = CStr(prop.Name) : Catch : Continue For : End Try
                    If nome.Equals("Title", StringComparison.OrdinalIgnoreCase) OrElse nome.Equals("Título", StringComparison.OrdinalIgnoreCase) Then
                        Dim val = prop.Value
                        If val IsNot Nothing Then Return val.ToString().Trim()
                    End If
                Next
            Next
        Catch
        End Try
        Return ""
    End Function

    Private Class ItemBomRelacao
        Public Property Nivel As Integer
        Public Property CodigoPai As String
        Public Property CodigoFilho As String
        Public Property TituloCAD As String
        Public Property TipoArquivoCAD As String
        Public Property QuantidadeBOM As Double
    End Class

    Private Class ModalSincronizarBOMProtheus
        Inherits Form

        Private Class ProdutoSB1Info
            Public Property Codigo As String
            Public Property Descricao As String
            Public Property Tipo As String
            Public Property UM As String
            Public Property Grupo As String
        End Class

        Private Class ItemSG1ERP
            Public Property Componente As String
            Public Property Quantidade As Double
            Public Property Trt As String
            Public Property Perda As Double
            Public Property Ini As String
            Public Property Fim As String
        End Class

        Private Class ItemDiffBOM
            Public Property Selecionado As Boolean
            Public Property Nivel As Integer
            Public Property CodigoPai As String
            Public Property CodigoFilho As String
            Public Property Descricao As String
            Public Property UM As String
            Public Property TipoArquivoCAD As String
            Public Property CadastradoPaiSB1 As Boolean
            Public Property CadastradoFilhoSB1 As Boolean
            Public Property QtdERP As Double
            Public Property QtdBOM As Double
            Public Property QtdGravar As Double
            Public Property Acao As String
            Public Property TrtERP As String
            Public Property PerdaERP As Double
            Public Property IniERP As String
            Public Property FimERP As String
            Public Property PaiTinhaEstruturaERP As Boolean
        End Class

        Private ReadOnly _connString As String
        Private ReadOnly _apiBase As String
        Private ReadOnly _codigoRaiz As String
        Private ReadOnly _relacoesBOM As List(Of ItemBomRelacao)

        Private ReadOnly _produtosSB1 As New Dictionary(Of String, ProdutoSB1Info)(StringComparer.OrdinalIgnoreCase)
        Private ReadOnly _estruturaERP As New Dictionary(Of String, Dictionary(Of String, ItemSG1ERP))(StringComparer.OrdinalIgnoreCase)
        Private ReadOnly _todosItens As New List(Of ItemDiffBOM)()

        Private lblBadgeIncluir As Label
        Private lblBadgeAlterar As Label
        Private lblBadgeExcluir As Label
        Private lblBadgeIguais As Label
        Private cboFiltroPai As ComboBox
        Private chkOcultarIguais As CheckBox
        Private dgvDiff As DataGridView
        Private lblStatusSync As Label
        Private pgbSync As ProgressBar
        Private btnCancelar As Button
        Private btnAplicar As Button

        Private _populandoGrid As Boolean = False

        Public Sub New(connString As String, apiBase As String, codigoRaiz As String, relacoesBOM As List(Of ItemBomRelacao))
            _connString = connString
            _apiBase = apiBase
            _codigoRaiz = If(codigoRaiz, "").Trim().ToUpper()
            _relacoesBOM = If(relacoesBOM, New List(Of ItemBomRelacao)())

            InicializarComponentesModal()
            CarregarComparacaoProtheus()
            PopularFiltroPais()
            AplicarFiltrosNoGrid()
        End Sub

        Private Sub InicializarComponentesModal()
            Dim corSlate900 As Color = Color.FromArgb(15, 23, 42)
            Dim corSlate700 As Color = Color.FromArgb(51, 65, 85)
            Dim corSlate600 As Color = Color.FromArgb(71, 85, 105)
            Dim corSlate200 As Color = Color.FromArgb(226, 232, 240)
            Dim corSlate100 As Color = Color.FromArgb(241, 245, 249)
            Dim corSlate50 As Color = Color.FromArgb(248, 250, 252)
            Dim corVerdeBOM As Color = Color.FromArgb(5, 150, 105)

            Me.Text = "Sincronizar Estrutura Completa da BOM (Solid Edge → Protheus SG1010)"
            Me.Size = New Size(1120, 680)
            Me.MinimumSize = New Size(980, 560)
            Me.StartPosition = FormStartPosition.CenterParent
            Me.BackColor = corSlate50
            Me.Font = New Font("Segoe UI", 9.0!, FontStyle.Regular)

            ' 1. Cabeçalho
            Dim pnlHeader As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 48,
                .BackColor = corSlate900,
                .Padding = New Padding(14, 8, 14, 8)
            }

            Dim lblTitulo As New Label() With {
                .Text = "🌲  Criar / Sincronizar Estrutura a partir da BOM (Solid Edge → Protheus SG1010)",
                .Font = New Font("Segoe UI", 10.0!, FontStyle.Bold),
                .ForeColor = Color.White,
                .Location = New Point(14, 13),
                .AutoSize = True
            }

            lblBadgeIguais = CriarBadgeHeader(Color.FromArgb(51, 65, 85), Color.FromArgb(203, 213, 225), 115)
            lblBadgeExcluir = CriarBadgeHeader(Color.FromArgb(127, 29, 29), Color.FromArgb(254, 202, 202), 145)
            lblBadgeAlterar = CriarBadgeHeader(Color.FromArgb(146, 64, 14), Color.FromArgb(253, 230, 138), 115)
            lblBadgeIncluir = CriarBadgeHeader(Color.FromArgb(6, 95, 70), Color.FromArgb(167, 243, 208), 115)

            pnlHeader.Controls.AddRange({lblTitulo, lblBadgeIncluir, lblBadgeAlterar, lblBadgeExcluir, lblBadgeIguais})

            ' 2. Barra de Filtros e Ações em Massa
            Dim pnlFiltros As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 52,
                .BackColor = Color.White,
                .Padding = New Padding(14, 8, 14, 8)
            }

            Dim lblFiltroPai As New Label() With {
                .Text = "CONJUNTO PAI:",
                .Font = New Font("Segoe UI", 8.0!, FontStyle.Bold),
                .ForeColor = corSlate600,
                .Location = New Point(14, 17),
                .AutoSize = True
            }

            cboFiltroPai = New ComboBox() With {
                .Location = New Point(110, 13),
                .Size = New Size(220, 24),
                .DropDownStyle = ComboBoxStyle.DropDownList,
                .Font = New Font("Segoe UI", 8.75!, FontStyle.Bold)
            }
            AddHandler cboFiltroPai.SelectedIndexChanged, Sub(s, e) AplicarFiltrosNoGrid()

            chkOcultarIguais = New CheckBox() With {
                .Text = "Ocultar itens já iguais no Protheus",
                .Location = New Point(345, 16),
                .AutoSize = True,
                .Font = New Font("Segoe UI", 8.5!, FontStyle.Regular),
                .ForeColor = corSlate700,
                .Checked = True
            }
            AddHandler chkOcultarIguais.CheckedChanged, Sub(s, e) AplicarFiltrosNoGrid()

            Dim btnMarcarBom As New Button() With {
                .Text = "☑️ Marcar Incluir/Alterar",
                .Location = New Point(605, 11),
                .Size = New Size(165, 30),
                .BackColor = Color.FromArgb(236, 253, 245),
                .ForeColor = corVerdeBOM,
                .Font = New Font("Segoe UI", 8.25!, FontStyle.Bold),
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand
            }
            btnMarcarBom.FlatAppearance.BorderColor = Color.FromArgb(167, 243, 208)
            AddHandler btnMarcarBom.Click, Sub(s, e) MarcarEmMassa(Function(x) x.Acao = "INCLUIR" OrElse x.Acao = "ALTERAR", True)

            Dim btnMarcarExclusoes As New Button() With {
                .Text = "🗑️ Marcar Exclusões",
                .Location = New Point(778, 11),
                .Size = New Size(150, 30),
                .BackColor = Color.FromArgb(254, 242, 242),
                .ForeColor = Color.FromArgb(185, 28, 28),
                .Font = New Font("Segoe UI", 8.25!, FontStyle.Bold),
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand
            }
            btnMarcarExclusoes.FlatAppearance.BorderColor = Color.FromArgb(254, 202, 202)
            AddHandler btnMarcarExclusoes.Click, Sub(s, e) MarcarEmMassa(Function(x) x.Acao = "EXCLUIR", True)

            Dim btnDesmarcarTudo As New Button() With {
                .Text = "⬜ Desmarcar Tudo",
                .Location = New Point(936, 11),
                .Size = New Size(148, 30),
                .BackColor = Color.White,
                .ForeColor = corSlate700,
                .Font = New Font("Segoe UI", 8.25!, FontStyle.Bold),
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand
            }
            btnDesmarcarTudo.FlatAppearance.BorderColor = corSlate200
            AddHandler btnDesmarcarTudo.Click, Sub(s, e) MarcarEmMassa(Function(x) True, False)

            Dim pnlSepFiltros As New Panel() With {.Dock = DockStyle.Bottom, .Height = 1, .BackColor = corSlate200}
            pnlFiltros.Controls.AddRange({lblFiltroPai, cboFiltroPai, chkOcultarIguais, btnMarcarBom, btnMarcarExclusoes, btnDesmarcarTudo, pnlSepFiltros})

            ' 3. Grid Interativo
            Dim pnlGrid As New Panel() With {
                .Dock = DockStyle.Fill,
                .BackColor = corSlate50,
                .Padding = New Padding(14, 8, 14, 8)
            }

            dgvDiff = New DataGridView() With {
                .Dock = DockStyle.Fill,
                .BackgroundColor = Color.White,
                .BorderStyle = BorderStyle.FixedSingle,
                .AllowUserToAddRows = False,
                .AllowUserToDeleteRows = False,
                .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                .RowHeadersVisible = False,
                .EnableHeadersVisualStyles = False,
                .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                .GridColor = corSlate200
            }
            dgvDiff.ColumnHeadersDefaultCellStyle.BackColor = corSlate100
            dgvDiff.ColumnHeadersDefaultCellStyle.ForeColor = corSlate700
            dgvDiff.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 8.0!, FontStyle.Bold)
            dgvDiff.ColumnHeadersHeight = 30
            dgvDiff.RowTemplate.Height = 26

            Dim colSel As New DataGridViewCheckBoxColumn() With {.Name = "Selecionado", .HeaderText = "APLICAR", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 64}
            Dim colNiv As New DataGridViewTextBoxColumn() With {.Name = "Nivel", .HeaderText = "NÍV.", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 46, .ReadOnly = True}
            colNiv.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

            Dim colPai As New DataGridViewTextBoxColumn() With {.Name = "Pai", .HeaderText = "CONJUNTO PAI", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 115, .ReadOnly = True}
            colPai.DefaultCellStyle.Font = New Font("Segoe UI", 8.5!, FontStyle.Bold)

            Dim colComp As New DataGridViewTextBoxColumn() With {.Name = "Componente", .HeaderText = "COMPONENTE", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 115, .ReadOnly = True}
            colComp.DefaultCellStyle.Font = New Font("Segoe UI", 8.5!, FontStyle.Bold)

            Dim colDesc As New DataGridViewTextBoxColumn() With {.Name = "Descricao", .HeaderText = "DESCRIÇÃO", .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, .ReadOnly = True}

            Dim colUM As New DataGridViewTextBoxColumn() With {.Name = "UM", .HeaderText = "UN", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 44, .ReadOnly = True}
            colUM.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

            Dim colSB1 As New DataGridViewTextBoxColumn() With {.Name = "StatusSB1", .HeaderText = "CADASTRO SB1", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 122, .ReadOnly = True}
            colSB1.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

            Dim colQtdERP As New DataGridViewTextBoxColumn() With {.Name = "QtdERP", .HeaderText = "QTDE PROTHEUS", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 105, .ReadOnly = True}
            colQtdERP.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
            colQtdERP.DefaultCellStyle.Format = "N4"

            Dim colQtdBOM As New DataGridViewTextBoxColumn() With {.Name = "QtdBOM", .HeaderText = "QTDE BOM CAD", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 102, .ReadOnly = True}
            colQtdBOM.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
            colQtdBOM.DefaultCellStyle.Format = "N4"

            Dim colQtdGravar As New DataGridViewTextBoxColumn() With {.Name = "QtdGravar", .HeaderText = "QTDE A GRAVAR", .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .Width = 106}
            colQtdGravar.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
            colQtdGravar.DefaultCellStyle.Format = "N4"
            colQtdGravar.DefaultCellStyle.Font = New Font("Segoe UI", 8.5!, FontStyle.Bold)

            Dim colAcao As New DataGridViewComboBoxColumn() With {
                .Name = "Acao",
                .HeaderText = "AÇÃO",
                .AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                .Width = 105,
                .FlatStyle = FlatStyle.Flat
            }
            colAcao.Items.AddRange("INCLUIR", "ALTERAR", "EXCLUIR", "MANTER")

            dgvDiff.Columns.AddRange({colSel, colNiv, colPai, colComp, colDesc, colUM, colSB1, colQtdERP, colQtdBOM, colQtdGravar, colAcao})

            AddHandler dgvDiff.DataError, Sub(s, e) e.ThrowException = False
            AddHandler dgvDiff.CurrentCellDirtyStateChanged, Sub(s, e)
                                                                 If dgvDiff.IsCurrentCellDirty AndAlso (TypeOf dgvDiff.CurrentCell Is DataGridViewCheckBoxCell OrElse TypeOf dgvDiff.CurrentCell Is DataGridViewComboBoxCell) Then
                                                                     dgvDiff.CommitEdit(DataGridViewDataErrorContexts.Commit)
                                                                 End If
                                                             End Sub
            AddHandler dgvDiff.CellBeginEdit, AddressOf dgvDiff_CellBeginEdit
            AddHandler dgvDiff.CellValueChanged, AddressOf dgvDiff_CellValueChanged

            pnlGrid.Controls.Add(dgvDiff)

            ' 4. Rodapé
            Dim pnlRodape As New Panel() With {
                .Dock = DockStyle.Bottom,
                .Height = 64,
                .BackColor = Color.White
            }
            Dim pnlSepRodape As New Panel() With {.Dock = DockStyle.Top, .Height = 1, .BackColor = corSlate200}

            lblStatusSync = New Label() With {
                .Text = "Revise os itens marcados e clique em Aplicar para gravar no Protheus.",
                .Font = New Font("Segoe UI", 8.5!),
                .ForeColor = corSlate600,
                .Location = New Point(14, 12),
                .Size = New Size(580, 20)
            }

            pgbSync = New ProgressBar() With {
                .Location = New Point(14, 36),
                .Size = New Size(580, 16),
                .Visible = False
            }

            btnCancelar = New Button() With {
                .Text = "Cancelar",
                .Dock = DockStyle.Right,
                .Width = 115,
                .BackColor = Color.White,
                .ForeColor = corSlate700,
                .Font = New Font("Segoe UI", 9.0!, FontStyle.Regular),
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand,
                .DialogResult = DialogResult.Cancel
            }
            btnCancelar.FlatAppearance.BorderColor = corSlate200

            btnAplicar = New Button() With {
                .Text = "🚀  Aplicar Alterações Selecionadas no Protheus",
                .Dock = DockStyle.Right,
                .Width = 340,
                .BackColor = corVerdeBOM,
                .ForeColor = Color.White,
                .Font = New Font("Segoe UI", 9.0!, FontStyle.Bold),
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand
            }
            btnAplicar.FlatAppearance.BorderSize = 0
            AddHandler btnAplicar.Click, AddressOf btnAplicar_Click

            Dim pnlBotoesRodape As New Panel() With {
                .Dock = DockStyle.Right,
                .Width = 468,
                .Padding = New Padding(8, 12, 14, 12)
            }
            pnlBotoesRodape.Controls.Add(btnAplicar)
            pnlBotoesRodape.Controls.Add(New Panel() With {.Dock = DockStyle.Right, .Width = 8})
            pnlBotoesRodape.Controls.Add(btnCancelar)

            pnlRodape.Controls.Add(lblStatusSync)
            pnlRodape.Controls.Add(pgbSync)
            pnlRodape.Controls.Add(pnlBotoesRodape)
            pnlRodape.Controls.Add(pnlSepRodape)

            Me.CancelButton = btnCancelar

            Me.Controls.Add(pnlGrid)
            Me.Controls.Add(pnlRodape)
            Me.Controls.Add(pnlFiltros)
            Me.Controls.Add(pnlHeader)
        End Sub

        Private Function CriarBadgeHeader(backCor As Color, foreCor As Color, width As Integer) As Label
            Return New Label() With {
                .Dock = DockStyle.Right,
                .Width = width,
                .Font = New Font("Segoe UI", 8.0!, FontStyle.Bold),
                .BackColor = backCor,
                .ForeColor = foreCor,
                .TextAlign = ContentAlignment.MiddleCenter,
                .Margin = New Padding(4, 0, 0, 0)
            }
        End Function

        Private Sub CarregarComparacaoProtheus()
            _produtosSB1.Clear()
            _estruturaERP.Clear()
            _todosItens.Clear()

            Dim todosCodigos As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim paisBOM As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            For Each rel In _relacoesBOM
                If Not String.IsNullOrEmpty(rel.CodigoPai) Then
                    todosCodigos.Add(rel.CodigoPai)
                    paisBOM.Add(rel.CodigoPai)
                End If
                If Not String.IsNullOrEmpty(rel.CodigoFilho) Then
                    todosCodigos.Add(rel.CodigoFilho)
                End If
            Next

            Using conn As New NpgsqlConnection(_connString)
                conn.Open()

                ' 1. Consulta SG1010 atual para todos os conjuntos pais da BOM
                If paisBOM.Count > 0 Then
                    Dim sqlSG1 As String = "SELECT TRIM(g1_cod) AS pai, " &
                                           "       TRIM(g1_comp) AS componente, " &
                                           "       g1_quant AS quantidade, " &
                                           "       COALESCE(g1_trt, '   ') AS trt, " &
                                           "       COALESCE(g1_perda, 0) AS perda, " &
                                           "       TRIM(COALESCE(g1_ini, '19000101')) AS ini, " &
                                           "       TRIM(COALESCE(g1_fim, '20491231')) AS fim " &
                                           "FROM public.sg1010 " &
                                           "WHERE TRIM(g1_cod) = ANY(@Pais) " &
                                           "  AND COALESCE(d_e_l_e_t_, '') NOT IN ('*', '  *') " &
                                           "ORDER BY g1_cod, g1_comp;"

                    Using cmd As New NpgsqlCommand(sqlSG1, conn)
                        Dim pPais = cmd.Parameters.Add("@Pais", NpgsqlTypes.NpgsqlDbType.Array Or NpgsqlTypes.NpgsqlDbType.Text)
                        pPais.Value = paisBOM.ToArray()
                        Using rdr = cmd.ExecuteReader()
                            While rdr.Read()
                                Dim pai = If(IsDBNull(rdr("pai")), "", rdr("pai").ToString().Trim().ToUpper())
                                Dim comp = If(IsDBNull(rdr("componente")), "", rdr("componente").ToString().Trim().ToUpper())
                                If String.IsNullOrEmpty(pai) OrElse String.IsNullOrEmpty(comp) Then Continue While

                                todosCodigos.Add(comp)

                                If Not _estruturaERP.ContainsKey(pai) Then
                                    _estruturaERP(pai) = New Dictionary(Of String, ItemSG1ERP)(StringComparer.OrdinalIgnoreCase)
                                End If

                                If Not _estruturaERP(pai).ContainsKey(comp) Then
                                    Dim trt = If(IsDBNull(rdr("trt")), "   ", rdr("trt").ToString()).PadRight(3, " "c).Substring(0, 3)
                                    Dim ini = If(IsDBNull(rdr("ini")), "", rdr("ini").ToString().Trim())
                                    Dim fim = If(IsDBNull(rdr("fim")), "", rdr("fim").ToString().Trim())
                                    _estruturaERP(pai)(comp) = New ItemSG1ERP() With {
                                        .Componente = comp,
                                        .Quantidade = If(IsDBNull(rdr("quantidade")), 1.0, Convert.ToDouble(rdr("quantidade"))),
                                        .Trt = trt,
                                        .Perda = If(IsDBNull(rdr("perda")), 0.0, Convert.ToDouble(rdr("perda"))),
                                        .Ini = If(String.IsNullOrEmpty(ini), "19000101", ini),
                                        .Fim = If(String.IsNullOrEmpty(fim), "20491231", fim)
                                    }
                                End If
                            End While
                        End Using
                    End Using
                End If

                ' 2. Consulta SB1010 para todos os códigos envolvidos (BOM + SG1010)
                If todosCodigos.Count > 0 Then
                    Dim sqlSB1 As String = "SELECT TRIM(b1_cod) AS codigo, " &
                                           "       TRIM(b1_desc) AS descricao, " &
                                           "       TRIM(b1_tipo) AS tipo, " &
                                           "       TRIM(b1_um) AS um, " &
                                           "       TRIM(b1_grupo) AS grupo " &
                                           "FROM public.sb1010 " &
                                           "WHERE TRIM(b1_cod) = ANY(@Codigos) " &
                                           "  AND COALESCE(d_e_l_e_t_, '') NOT IN ('*', '  *');"

                    Using cmd As New NpgsqlCommand(sqlSB1, conn)
                        Dim pCods = cmd.Parameters.Add("@Codigos", NpgsqlTypes.NpgsqlDbType.Array Or NpgsqlTypes.NpgsqlDbType.Text)
                        pCods.Value = todosCodigos.ToArray()
                        Using rdr = cmd.ExecuteReader()
                            While rdr.Read()
                                Dim cod = If(IsDBNull(rdr("codigo")), "", rdr("codigo").ToString().Trim().ToUpper())
                                If String.IsNullOrEmpty(cod) OrElse _produtosSB1.ContainsKey(cod) Then Continue While
                                _produtosSB1(cod) = New ProdutoSB1Info() With {
                                    .Codigo = cod,
                                    .Descricao = If(IsDBNull(rdr("descricao")), "", rdr("descricao").ToString().Trim()),
                                    .Tipo = If(IsDBNull(rdr("tipo")), "", rdr("tipo").ToString().Trim()),
                                    .UM = If(IsDBNull(rdr("um")), "PC", rdr("um").ToString().Trim()),
                                    .Grupo = If(IsDBNull(rdr("grupo")), "", rdr("grupo").ToString().Trim())
                                }
                            End While
                        End Using
                    End Using
                End If
            End Using

            ' 3. Classifica cada relação BOM vs Protheus
            Dim nivelPorPai As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
            Dim bomPorPai As New Dictionary(Of String, HashSet(Of String))(StringComparer.OrdinalIgnoreCase)

            For Each rel In _relacoesBOM
                If Not nivelPorPai.ContainsKey(rel.CodigoPai) OrElse rel.Nivel < nivelPorPai(rel.CodigoPai) Then
                    nivelPorPai(rel.CodigoPai) = rel.Nivel
                End If
                If Not bomPorPai.ContainsKey(rel.CodigoPai) Then
                    bomPorPai(rel.CodigoPai) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                End If
                bomPorPai(rel.CodigoPai).Add(rel.CodigoFilho)

                Dim erpPai As Dictionary(Of String, ItemSG1ERP) = If(_estruturaERP.ContainsKey(rel.CodigoPai), _estruturaERP(rel.CodigoPai), Nothing)
                Dim paiTinhaEstrutura As Boolean = (erpPai IsNot Nothing AndAlso erpPai.Count > 0)
                Dim itemERP As ItemSG1ERP = If(erpPai IsNot Nothing AndAlso erpPai.ContainsKey(rel.CodigoFilho), erpPai(rel.CodigoFilho), Nothing)

                Dim infoSB1Filho As ProdutoSB1Info = If(_produtosSB1.ContainsKey(rel.CodigoFilho), _produtosSB1(rel.CodigoFilho), Nothing)
                Dim descFinal As String = If(infoSB1Filho IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(infoSB1Filho.Descricao), infoSB1Filho.Descricao, rel.TituloCAD)
                Dim umFinal As String = If(infoSB1Filho IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(infoSB1Filho.UM), infoSB1Filho.UM, If(rel.TipoArquivoCAD = "ASM", "CJ", "PC"))

                Dim acaoItem As String
                Dim selecItem As Boolean
                Dim qtdERPVal As Double = If(itemERP IsNot Nothing, itemERP.Quantidade, 0.0)

                If itemERP Is Nothing Then
                    acaoItem = "INCLUIR"
                    selecItem = True
                ElseIf Math.Abs(rel.QuantidadeBOM - itemERP.Quantidade) > 0.0001 Then
                    acaoItem = "ALTERAR"
                    selecItem = True
                Else
                    acaoItem = "MANTER"
                    selecItem = False
                End If

                _todosItens.Add(New ItemDiffBOM() With {
                    .Selecionado = selecItem,
                    .Nivel = rel.Nivel,
                    .CodigoPai = rel.CodigoPai,
                    .CodigoFilho = rel.CodigoFilho,
                    .Descricao = descFinal,
                    .UM = umFinal,
                    .TipoArquivoCAD = rel.TipoArquivoCAD,
                    .CadastradoPaiSB1 = _produtosSB1.ContainsKey(rel.CodigoPai),
                    .CadastradoFilhoSB1 = (infoSB1Filho IsNot Nothing),
                    .QtdERP = qtdERPVal,
                    .QtdBOM = rel.QuantidadeBOM,
                    .QtdGravar = rel.QuantidadeBOM,
                    .Acao = acaoItem,
                    .TrtERP = If(itemERP IsNot Nothing, itemERP.Trt, "   "),
                    .PerdaERP = If(itemERP IsNot Nothing, itemERP.Perda, 0.0),
                    .IniERP = If(itemERP IsNot Nothing, itemERP.Ini, "19000101"),
                    .FimERP = If(itemERP IsNot Nothing, itemERP.Fim, "20491231"),
                    .PaiTinhaEstruturaERP = paiTinhaEstrutura
                })
            Next

            ' 4. Itens que existem no Protheus (SG1010) para os pais da BOM mas não constam na BOM
            For Each kvPai In _estruturaERP
                Dim pai = kvPai.Key
                Dim filhosBOM = If(bomPorPai.ContainsKey(pai), bomPorPai(pai), New HashSet(Of String)(StringComparer.OrdinalIgnoreCase))
                Dim nivPai As Integer = If(nivelPorPai.ContainsKey(pai), nivelPorPai(pai), 1)

                For Each kvComp In kvPai.Value
                    If filhosBOM.Contains(kvComp.Key) Then Continue For

                    Dim infoSB1 As ProdutoSB1Info = If(_produtosSB1.ContainsKey(kvComp.Key), _produtosSB1(kvComp.Key), Nothing)
                    _todosItens.Add(New ItemDiffBOM() With {
                        .Selecionado = False,
                        .Nivel = nivPai,
                        .CodigoPai = pai,
                        .CodigoFilho = kvComp.Key,
                        .Descricao = If(infoSB1 IsNot Nothing, infoSB1.Descricao, ""),
                        .UM = If(infoSB1 IsNot Nothing, infoSB1.UM, "PC"),
                        .TipoArquivoCAD = "",
                        .CadastradoPaiSB1 = _produtosSB1.ContainsKey(pai),
                        .CadastradoFilhoSB1 = (infoSB1 IsNot Nothing),
                        .QtdERP = kvComp.Value.Quantidade,
                        .QtdBOM = 0.0,
                        .QtdGravar = kvComp.Value.Quantidade,
                        .Acao = "EXCLUIR",
                        .TrtERP = kvComp.Value.Trt,
                        .PerdaERP = kvComp.Value.Perda,
                        .IniERP = kvComp.Value.Ini,
                        .FimERP = kvComp.Value.Fim,
                        .PaiTinhaEstruturaERP = True
                    })
                Next
            Next

            Dim temDiferencas As Boolean = _todosItens.Any(Function(x) x.Acao <> "MANTER")
            chkOcultarIguais.Checked = temDiferencas
            AtualizarContadores()
        End Sub

        Private Sub PopularFiltroPais()
            cboFiltroPai.Items.Clear()
            cboFiltroPai.Items.Add("TODOS OS CONJUNTOS DA BOM")

            Dim paisUnicos = _todosItens.Select(Function(x) x.CodigoPai).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(Function(s) s).ToList()
            For Each p In paisUnicos
                cboFiltroPai.Items.Add(p)
            Next
            cboFiltroPai.SelectedIndex = 0
        End Sub

        Private Sub AplicarFiltrosNoGrid()
            Dim filtroPai As String = If(cboFiltroPai.SelectedIndex > 0, cboFiltroPai.SelectedItem.ToString(), "")
            Dim ocultarIguais As Boolean = chkOcultarIguais.Checked

            _populandoGrid = True
            Try
                dgvDiff.Rows.Clear()
                For Each item In _todosItens
                    If Not String.IsNullOrEmpty(filtroPai) AndAlso Not item.CodigoPai.Equals(filtroPai, StringComparison.OrdinalIgnoreCase) Then
                        Continue For
                    End If
                    If ocultarIguais AndAlso item.Acao = "MANTER" Then
                        Continue For
                    End If

                    Dim statusSB1 As String
                    If item.CadastradoPaiSB1 AndAlso item.CadastradoFilhoSB1 Then
                        statusSB1 = "✅ Cadastrado"
                    ElseIf Not item.CadastradoPaiSB1 AndAlso Not item.CadastradoFilhoSB1 Then
                        statusSB1 = "⚠️ Pai e Filho s/ SB1"
                    ElseIf Not item.CadastradoPaiSB1 Then
                        statusSB1 = "⚠️ Pai s/ SB1"
                    Else
                        statusSB1 = "⚠️ Filho s/ SB1"
                    End If

                    Dim idx = dgvDiff.Rows.Add(
                        item.Selecionado,
                        item.Nivel.ToString("D2"),
                        item.CodigoPai,
                        item.CodigoFilho,
                        item.Descricao,
                        item.UM,
                        statusSB1,
                        item.QtdERP,
                        item.QtdBOM,
                        item.QtdGravar,
                        item.Acao
                    )
                    Dim row = dgvDiff.Rows(idx)
                    row.Tag = item
                    AplicarCorLinhaDiff(row, item)
                Next
            Finally
                _populandoGrid = False
                AtualizarContadores()
            End Try
        End Sub

        Private Sub AplicarCorLinhaDiff(row As DataGridViewRow, item As ItemDiffBOM)
            Select Case item.Acao
                Case "INCLUIR"
                    row.DefaultCellStyle.BackColor = Color.FromArgb(236, 253, 245)
                    row.DefaultCellStyle.ForeColor = Color.FromArgb(6, 95, 70)
                Case "ALTERAR"
                    row.DefaultCellStyle.BackColor = Color.FromArgb(254, 243, 199)
                    row.DefaultCellStyle.ForeColor = Color.FromArgb(146, 64, 14)
                Case "EXCLUIR"
                    row.DefaultCellStyle.BackColor = Color.FromArgb(254, 242, 242)
                    row.DefaultCellStyle.ForeColor = Color.FromArgb(153, 27, 27)
                Case Else
                    row.DefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252)
                    row.DefaultCellStyle.ForeColor = Color.FromArgb(100, 116, 139)
            End Select
        End Sub

        Private Sub dgvDiff_CellBeginEdit(sender As Object, e As DataGridViewCellCancelEventArgs)
            If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Exit Sub
            If dgvDiff.Columns(e.ColumnIndex).Name = "QtdGravar" Then
                Dim item = TryCast(dgvDiff.Rows(e.RowIndex).Tag, ItemDiffBOM)
                If item IsNot Nothing AndAlso (item.Acao = "EXCLUIR" OrElse item.Acao = "MANTER") Then
                    e.Cancel = True
                End If
            End If
        End Sub

        Private Sub dgvDiff_CellValueChanged(sender As Object, e As DataGridViewCellEventArgs)
            If _populandoGrid OrElse e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Exit Sub
            Dim row = dgvDiff.Rows(e.RowIndex)
            Dim item = TryCast(row.Tag, ItemDiffBOM)
            If item Is Nothing Then Exit Sub

            Dim colName = dgvDiff.Columns(e.ColumnIndex).Name
            _populandoGrid = True
            Try
                If colName = "Selecionado" Then
                    item.Selecionado = Convert.ToBoolean(row.Cells("Selecionado").Value)
                    If item.Selecionado AndAlso item.Acao = "MANTER" Then
                        item.Acao = If(item.QtdERP > 0, "ALTERAR", "INCLUIR")
                        row.Cells("Acao").Value = item.Acao
                    End If
                ElseIf colName = "QtdGravar" Then
                    Dim q = ConverterParaDecimalSeguro(Convert.ToString(row.Cells("QtdGravar").Value))
                    If q > 0 Then
                        item.QtdGravar = q
                        row.Cells("QtdGravar").Value = q
                    Else
                        row.Cells("QtdGravar").Value = item.QtdGravar
                    End If
                ElseIf colName = "Acao" Then
                    item.Acao = Convert.ToString(row.Cells("Acao").Value)
                    item.Selecionado = (item.Acao <> "MANTER")
                    row.Cells("Selecionado").Value = item.Selecionado
                End If
                AplicarCorLinhaDiff(row, item)
            Finally
                _populandoGrid = False
                AtualizarContadores()
            End Try
        End Sub

        Private Sub MarcarEmMassa(predicado As Func(Of ItemDiffBOM, Boolean), marcar As Boolean)
            For Each item In _todosItens
                If predicado(item) AndAlso item.Acao <> "MANTER" Then
                    item.Selecionado = marcar
                ElseIf Not marcar Then
                    item.Selecionado = False
                End If
            Next
            AplicarFiltrosNoGrid()
        End Sub

        Private Sub AtualizarContadores()
            Dim qtdInc = _todosItens.Where(Function(x) x.Acao = "INCLUIR").Count()
            Dim qtdAlt = _todosItens.Where(Function(x) x.Acao = "ALTERAR").Count()
            Dim qtdExc = _todosItens.Where(Function(x) x.Acao = "EXCLUIR").Count()
            Dim qtdIguais = _todosItens.Where(Function(x) x.Acao = "MANTER").Count()
            Dim qtdMarcados = _todosItens.Where(Function(x) x.Selecionado AndAlso x.Acao <> "MANTER").Count()

            lblBadgeIncluir.Text = $"➕ Incluir: {qtdInc}"
            lblBadgeAlterar.Text = $"✏️ Alterar: {qtdAlt}"
            lblBadgeExcluir.Text = $"🗑️ Só Protheus: {qtdExc}"
            lblBadgeIguais.Text = $"✅ Iguais: {qtdIguais}"

            btnAplicar.Text = $"🚀  Aplicar ({qtdMarcados}) no Protheus"
            btnAplicar.Enabled = (qtdMarcados > 0)
        End Sub

        Private Sub btnAplicar_Click(sender As Object, e As EventArgs)
            dgvDiff.EndEdit()
            AplicarSincronizacaoNoProtheus()
        End Sub

        Private Sub AplicarSincronizacaoNoProtheus()
            Dim selecionados = _todosItens.Where(Function(x) x.Selecionado AndAlso x.Acao <> "MANTER").ToList()
            If selecionados.Count = 0 Then
                MessageBox.Show("Nenhum item marcado para sincronizar.", "BOM → Protheus", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Exit Sub
            End If

            ' Valida quantidades > 0
            For Each item In selecionados
                If (item.Acao = "INCLUIR" OrElse item.Acao = "ALTERAR") AndAlso item.QtdGravar <= 0 Then
                    MessageBox.Show($"O componente {item.CodigoFilho} (Pai {item.CodigoPai}) precisa ter quantidade maior que zero.", "Quantidade Inválida", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Exit Sub
                End If
            Next

            ' Verifica itens não cadastrados na SB1010
            Dim pendentesSB1 As New Dictionary(Of String, (Descricao As String, TipoArq As String))(StringComparer.OrdinalIgnoreCase)
            For Each item In selecionados
                If item.Acao = "EXCLUIR" Then Continue For
                If Not item.CadastradoPaiSB1 AndAlso Not pendentesSB1.ContainsKey(item.CodigoPai) Then
                    pendentesSB1(item.CodigoPai) = (item.CodigoPai, "ASM")
                End If
                If Not item.CadastradoFilhoSB1 AndAlso Not pendentesSB1.ContainsKey(item.CodigoFilho) Then
                    pendentesSB1(item.CodigoFilho) = (If(String.IsNullOrWhiteSpace(item.Descricao), item.CodigoFilho, item.Descricao), item.TipoArquivoCAD)
                End If
            Next

            Dim cadastrarFaltantes As Boolean = False
            If pendentesSB1.Count > 0 Then
                Dim listaAmostra = String.Join(vbCrLf, pendentesSB1.Keys.Take(12).Select(Function(k) "  • " & k))
                If pendentesSB1.Count > 12 Then listaAmostra &= vbCrLf & $"  ... e mais {pendentesSB1.Count - 12} item(ns)"

                Dim respSB1 = MessageBox.Show(
                    $"Existem {pendentesSB1.Count} produto(s) ainda não cadastrados na SB1010 do Protheus:" & vbCrLf & vbCrLf &
                    listaAmostra & vbCrLf & vbCrLf &
                    "Deseja cadastrá-los automaticamente na SB1010 antes de gravar a estrutura (SG1010)?" & vbCrLf &
                    "• SIM: Cadastra os faltantes na SB1010 e grava toda a estrutura selecionada." & vbCrLf &
                    "• NÃO: Ignora os itens sem cadastro e grava apenas os já existentes na SB1010.",
                    "Produtos Não Cadastrados na SB1010", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question)

                If respSB1 = DialogResult.Cancel Then Exit Sub
                cadastrarFaltantes = (respSB1 = DialogResult.Yes)
            End If

            Me.Cursor = Cursors.WaitCursor
            btnAplicar.Enabled = False
            btnCancelar.Enabled = False
            pgbSync.Visible = True
            pgbSync.Value = 5
            lblStatusSync.Text = "Autenticando na API TLPP do Protheus..."
            Application.DoEvents()

            Try
                Dim token = ObterTokenProtheus(_apiBase)

                ' 1. Cadastra produtos faltantes na SB1010, se o usuário escolheu SIM
                If pendentesSB1.Count > 0 Then
                    If cadastrarFaltantes Then
                        Dim idxCad As Integer = 0
                        For Each kv In pendentesSB1
                            idxCad += 1
                            lblStatusSync.Text = $"Cadastrando produto {kv.Key} na SB1010 ({idxCad}/{pendentesSB1.Count})..."
                            Application.DoEvents()
                            CadastrarProdutoSB1(kv.Key, kv.Value.Descricao, kv.Value.TipoArq, token)
                            _produtosSB1(kv.Key) = New ProdutoSB1Info() With {
                                .Codigo = kv.Key,
                                .Descricao = kv.Value.Descricao,
                                .Tipo = "PI",
                                .UM = If(kv.Value.TipoArq = "ASM", "CJ", "PC")
                            }
                        Next
                    Else
                        selecionados = selecionados.Where(Function(x) x.Acao = "EXCLUIR" OrElse (_produtosSB1.ContainsKey(x.CodigoPai) AndAlso _produtosSB1.ContainsKey(x.CodigoFilho))).ToList()
                    End If
                End If

                If selecionados.Count = 0 Then
                    MessageBox.Show("Nenhum item restante elegível para gravação após ignorar os não cadastrados.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Exit Sub
                End If

                ' 2. Agrupa por Conjunto Pai e ordena Bottom-Up (maior Nível primeiro até a raiz)
                Dim gruposPai = selecionados _
                    .GroupBy(Function(x) x.CodigoPai, StringComparer.OrdinalIgnoreCase) _
                    .OrderByDescending(Function(g) g.Max(Function(i) i.Nivel)) _
                    .ThenBy(Function(g) g.Key) _
                    .ToList()

                Dim totalGrupos As Integer = gruposPai.Count
                Dim gravadosComSucesso As Integer = 0
                Dim componentesGravados As Integer = 0
                Dim errosPorPai As New List(Of String)()

                For idxGrupo As Integer = 0 To totalGrupos - 1
                    Dim grupo = gruposPai(idxGrupo)
                    Dim codPai As String = grupo.Key
                    pgbSync.Value = Math.Min(98, 20 + CInt(((idxGrupo + 1) / Math.Max(1, totalGrupos)) * 75))
                    lblStatusSync.Text = $"Gravando estrutura de {codPai} ({idxGrupo + 1}/{totalGrupos})..."
                    Application.DoEvents()

                    Dim erpPai As Dictionary(Of String, ItemSG1ERP) = If(_estruturaERP.ContainsKey(codPai), _estruturaERP(codPai), Nothing)
                    Dim tinhaEstruturaNoBanco As Boolean = (erpPai IsNot Nothing AndAlso erpPai.Count > 0)
                    Dim noper As Integer = If(tinhaEstruturaNoBanco, 4, 3)

                    Dim arrEstrutura As New JArray()
                    For Each item In grupo
                        Dim existeNoERP As Boolean = (erpPai IsNot Nothing AndAlso erpPai.ContainsKey(item.CodigoFilho))
                        Dim opcaoEnvio As String

                        If item.Acao = "EXCLUIR" Then
                            If Not existeNoERP Then Continue For
                            opcaoEnvio = "EXCLUIR"
                        ElseIf existeNoERP Then
                            opcaoEnvio = "ALTERAR"
                        Else
                            opcaoEnvio = "INCLUIR"
                        End If

                        Dim nivStr As String = item.Nivel.ToString("D2")
                        Dim objItem As New JObject()
                        objItem("G1_COD") = codPai
                        objItem("G1_COMP") = item.CodigoFilho
                        objItem("G1_TRT") = If(existeNoERP, item.TrtERP, "   ")
                        objItem("G1_QUANT") = If(opcaoEnvio = "EXCLUIR", item.QtdERP, item.QtdGravar)
                        objItem("G1_PERDA") = If(existeNoERP, item.PerdaERP, 0)
                        objItem("G1_INI") = If(existeNoERP, item.IniERP, "19000101")
                        objItem("G1_FIM") = If(existeNoERP, item.FimERP, "20491231")
                        objItem("G1_NIV") = nivStr
                        objItem("G1_NIVINV") = CalcularNivelInversoSG1(nivStr)
                        objItem("OPCAO") = opcaoEnvio
                        arrEstrutura.Add(objItem)
                    Next

                    If arrEstrutura.Count = 0 Then Continue For

                    Dim root As New JObject()
                    Dim dataObj As New JObject()
                    dataObj("NOPER") = noper
                    dataObj("EMPRESA") = "01"
                    dataObj("CFILANT") = "0101"
                    dataObj("G1_COD") = codPai
                    dataObj("G1_QUANT") = 1.0
                    dataObj("AUTOREV") = False
                    dataObj("estrutura") = arrEstrutura
                    root("data") = dataObj

                    Try
                        EnviarPostApi($"{_apiBase}/estrutura-produtos/editar", root.ToString(Formatting.None), token)
                        gravadosComSucesso += 1
                        componentesGravados += arrEstrutura.Count
                    Catch exGrupo As Exception
                        errosPorPai.Add($"{codPai}: {exGrupo.Message}")
                    End Try
                Next

                pgbSync.Value = 100
                If errosPorPai.Count = 0 Then
                    MessageBox.Show(
                        $"✅ Sincronização concluída com sucesso!" & vbCrLf & vbCrLf &
                        $"• Conjuntos atualizados na SG1010: {gravadosComSucesso}" & vbCrLf &
                        $"• Movimentos de componentes aplicados: {componentesGravados}",
                        "BOM → Protheus Concluído", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Me.DialogResult = DialogResult.OK
                    Me.Close()
                Else
                    Dim msgResumo = $"Conjuntos gravados: {gravadosComSucesso} ({componentesGravados} componente(s))" & vbCrLf &
                                    $"Conjuntos com erro ({errosPorPai.Count}):" & vbCrLf & vbCrLf &
                                    String.Join(vbCrLf, errosPorPai.Take(6))
                    MessageBox.Show(msgResumo, "Sincronização Parcial", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    If gravadosComSucesso > 0 Then
                        Me.DialogResult = DialogResult.OK
                        Me.Close()
                    End If
                End If
            Catch ex As Exception
                MessageBox.Show("Erro ao aplicar sincronização no Protheus: " & ex.Message, "Erro Protheus", MessageBoxButtons.OK, MessageBoxIcon.Error)
                lblStatusSync.Text = "Erro durante a sincronização."
            Finally
                Me.Cursor = Cursors.Default
                btnAplicar.Enabled = True
                btnCancelar.Enabled = True
                pgbSync.Visible = False
                pgbSync.Value = 0
            End Try
        End Sub

        Private Sub CadastrarProdutoSB1(codigo As String, descricao As String, tipoArq As String, token As String)
            Dim descLimpa As String = If(descricao, "").Trim()
            If String.IsNullOrEmpty(descLimpa) Then descLimpa = codigo
            If descLimpa.Length > 60 Then descLimpa = descLimpa.Substring(0, 60)

            Dim grupoInferido As String = "MT6"
            Dim partes = codigo.Split("-"c)
            If partes.Length > 1 AndAlso partes(0).Trim().Length >= 2 AndAlso partes(0).Trim().Length <= 4 Then
                grupoInferido = partes(0).Trim().ToUpper()
            End If

            Dim payloadObj As New JObject()
            payloadObj("b1_cod") = codigo
            payloadObj("b1_desc") = descLimpa
            payloadObj("b1_tipo") = "PI"
            payloadObj("b1_um") = If(tipoArq = "ASM", "CJ", "PC")
            payloadObj("b1_grupo") = grupoInferido
            payloadObj("b1_peso") = 0
            payloadObj("b1_xblkc") = 0
            payloadObj("b1_xblkl") = 0
            payloadObj("b1_xesp") = 0
            payloadObj("b1_xrevm") = "00"
            payloadObj("b1_xrevc") = ""
            payloadObj("b1_posipi") = "00000000"
            payloadObj("b1_xcoddes") = If(codigo.Length > 30, codigo.Substring(0, 30), codigo)

            EnviarPostApi($"{_apiBase}/produtos/create", payloadObj.ToString(Formatting.None), token)
        End Sub
    End Class

End Class
