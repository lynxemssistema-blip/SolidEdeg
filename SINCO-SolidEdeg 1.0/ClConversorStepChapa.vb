Imports System.Globalization
Imports System.IO
Imports System.Security.Cryptography
Imports System.Text

''' <summary>
''' 3D Inteligente: converte um STEP/IGES importado no Solid Edge (peça avulsa ou conjunto) em chapa
''' nativa (.psm), reaproveita peças repetidas e reconstrói a montagem (.asm) com a mesma árvore de
''' conjuntos e subconjuntos do original, cada ocorrência na posição original.
''' Nomes gerados: preserva o nome original de cada peça ([NOME_PECA].psm | [NOME_PECA].par) e
''' montagens ([NOME_MONTAGEM].asm) | [CODIGO]_LOG.txt
''' </summary>
Public Class ClConversorStepChapa

    ''' <summary>Fator K (Neutral Factor) padrão para dobra CNC.</summary>
    Public Const FATOR_K As Double = 0.48

    ' Abaixo desta relação (raiz da área da maior face ÷ espessura) o corpo é tratado como bloco, não chapa
    Private Const RELACAO_MINIMA_FACE_ESPESSURA As Double = 3.0

    Public Class ResultadoPeca
        Public Property Sequencial As Integer
        Public Property ArquivoOrigem As String = ""
        Public Property ArquivoDestino As String = ""
        Public Property Convertida As Boolean
        Public Property EspessuraMm As Double
        Public Property Ocorrencias As Integer
        Public Property Mensagem As String = ""
    End Class

    ''' <summary>Peça ou subconjunto inserido num conjunto, com a matriz relativa ao conjunto pai.</summary>
    Private Class ItemOcorrencia
        Public Nome As String
        Public ArquivoOrigem As String
        Public Documento As Object
        Public Matriz As Double()
        Public SubConjunto As NoConjunto      ' Nothing = peça
        Public Resultado As ResultadoPeca     ' peça: arquivo convertido
    End Class

    ''' <summary>Definição de conjunto (principal ou subconjunto); subconjuntos repetidos compartilham o nó.</summary>
    Private Class NoConjunto
        Public ArquivoOrigem As String
        Public ReadOnly Itens As New List(Of ItemOcorrencia)
        Public ArquivoDestino As String = ""
    End Class

    Private ReadOnly seApp As SolidEdgeFramework.Application
    Private ReadOnly pastaDestino As String
    Private ReadOnly codigoBase As String
    Private ReadOnly progresso As Action(Of String, Integer)

    ' Cache do lote: mesmo arquivo de origem ou mesma geometria → reaproveita o arquivo já convertido
    Private ReadOnly cachePorArquivo As New Dictionary(Of String, ResultadoPeca)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly cachePorGeometria As New Dictionary(Of String, ResultadoPeca)(StringComparer.Ordinal)
    Private ReadOnly conjuntos As New Dictionary(Of String, NoConjunto)(StringComparer.OrdinalIgnoreCase)
    Private raiz As NoConjunto
    Private conjuntosMontados As Integer = 0
    Private ReadOnly historico As New StringBuilder()
    Private sequencial As Integer = 0
    Private pastaTemp As String = ""

    Public ReadOnly Property Resultados As New List(Of ResultadoPeca)
    Public Property ArquivoMontagem As String = ""
    Public Property ArquivoLog As String = ""

    Public ReadOnly Property TotalNaoConvertidas As Integer
        Get
            Return Resultados.Where(Function(r) Not r.Convertida).Count()
        End Get
    End Property

    Public Sub New(seApp As SolidEdgeFramework.Application, pastaDestino As String, codigoBase As String,
                   Optional progresso As Action(Of String, Integer) = Nothing)
        Me.seApp = seApp
        Me.pastaDestino = pastaDestino
        Me.codigoBase = codigoBase
        Me.progresso = progresso
    End Sub

    ''' <summary>
    ''' Ponto de entrada: processa o documento ativo do Solid Edge (peça ou conjunto importado).
    ''' </summary>
    Public Sub ProcessarArquivoAtivo()
        If seApp Is Nothing OrElse seApp.Documents.Count = 0 Then
            Throw New InvalidOperationException("Nenhum documento aberto no Solid Edge.")
        End If

        Dim docAtivo As Object = seApp.ActiveDocument
        Dim nomeAtivo As String = CStr(docAtivo.FullName)
        Dim tipo As SolidEdgeFramework.DocumentTypeConstants = CType(docAtivo.Type, SolidEdgeFramework.DocumentTypeConstants)

        Directory.CreateDirectory(pastaDestino)
        pastaTemp = Path.Combine(Path.GetTempPath(), "SINCO_3D_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(pastaTemp)
        Registrar($"Início: {nomeAtivo} ({tipo}) → {pastaDestino}")

        Dim alertas As Boolean = True
        Try : alertas = seApp.DisplayAlerts : Catch : End Try
        ' A transformação em chapa só funciona em modo síncrono, e o Parasolid importado abre no modo do
        ' ambiente inicial: força síncrono durante o lote e restaura a preferência do usuário no fim.
        Dim ambienteInicial As Object = Nothing
        Try : seApp.GetGlobalParameter(SolidEdgeFramework.ApplicationGlobalConstants.seApplicationGlobalStartEnvironmentSyncOrOrdered, ambienteInicial) : Catch : End Try
        Try
            seApp.DisplayAlerts = False
            seApp.SetGlobalParameter(SolidEdgeFramework.ApplicationGlobalConstants.seApplicationGlobalStartEnvironmentSyncOrOrdered,
                                     CInt(SolidEdgePart.ModelingModeConstants.seModelingModeSynchronous))

            Select Case tipo
                Case SolidEdgeFramework.DocumentTypeConstants.igAssemblyDocument,
                     SolidEdgeFramework.DocumentTypeConstants.igSyncAssemblyDocument
                    Informar("Lendo a estrutura do conjunto...", 0)
                    raiz = ColetarEstrutura(CType(docAtivo, SolidEdgeAssembly.AssemblyDocument), If(nomeAtivo = "", "(principal)", nomeAtivo), 0)
                    Dim pecas As New List(Of ItemOcorrencia)
                    ListarPecas(raiz, pecas)
                    If pecas.Count = 0 Then
                        Throw New InvalidOperationException("O conjunto não possui peças carregadas.")
                    End If
                    Registrar($"Estrutura: {conjuntos.Count} conjunto(s) distinto(s), {pecas.Count} ocorrência(s) de peça")

                    For i As Integer = 0 To pecas.Count - 1
                        Dim item = pecas(i)
                        Informar($"Peça {i + 1}/{pecas.Count}: {item.Nome}", 5 + CInt(85 * i / pecas.Count))
                        item.Resultado = ObterOuConverter(item)
                    Next

                    Informar("Reconstruindo a montagem nativa...", 90)
                    ReconstruirMontagem()

                Case SolidEdgeFramework.DocumentTypeConstants.igPartDocument,
                     SolidEdgeFramework.DocumentTypeConstants.igSyncPartDocument,
                     SolidEdgeFramework.DocumentTypeConstants.igSheetMetalDocument,
                     SolidEdgeFramework.DocumentTypeConstants.igSyncSheetMetalDocument
                    Informar("Convertendo peça para chapa...", 20)
                    Dim nomeBase As String = ExtrairNomeOriginal(nomeAtivo)
                    If String.IsNullOrWhiteSpace(nomeBase) Then nomeBase = ExtrairNomeOriginal(codigoBase)
                    Dim r = ConverterParaSheetMetal(docAtivo, nomeAtivo, manterAberto:=True, nomeSugerido:=nomeBase)
                    r.Ocorrencias = 1

                Case Else
                    Throw New InvalidOperationException("O documento ativo não é peça nem conjunto. Abra o arquivo STEP/IGES do cliente no Solid Edge.")
            End Select

            Informar("Concluído.", 100)
        Finally
            Try : seApp.DisplayAlerts = alertas : Catch : End Try
            If ambienteInicial IsNot Nothing Then
                Try : seApp.SetGlobalParameter(SolidEdgeFramework.ApplicationGlobalConstants.seApplicationGlobalStartEnvironmentSyncOrOrdered, ambienteInicial) : Catch : End Try
            End If
            GravarLog()
            Try : Directory.Delete(pastaTemp, True) : Catch : End Try
        End Try
    End Sub

    ''' <summary>
    ''' Varredura recursiva da árvore: cada conjunto vira um nó com suas peças e subconjuntos, cada um com
    ''' a matriz relativa ao conjunto pai. Subconjuntos repetidos são lidos uma única vez.
    ''' </summary>
    Private Function ColetarEstrutura(asmDoc As SolidEdgeAssembly.AssemblyDocument, arquivo As String, nivel As Integer) As NoConjunto
        Dim no As NoConjunto = Nothing
        If conjuntos.TryGetValue(arquivo, no) Then Return no
        no = New NoConjunto With {.ArquivoOrigem = arquivo}
        conjuntos(arquivo) = no

        If nivel > 30 Then
            Registrar($"Profundidade máxima atingida em '{asmDoc.Name}' — subconjunto ignorado.")
            Return no
        End If

        Dim occs As SolidEdgeAssembly.Occurrences = asmDoc.Occurrences
        For i As Integer = 1 To occs.Count
            Dim nome As String = $"#{i}"
            Try
                Dim occ As SolidEdgeAssembly.Occurrence = occs.Item(i)
                nome = occ.Name

                Dim matriz As Array = New Double(15) {}
                occ.GetMatrix(matriz)

                Dim docFilho As Object = occ.OccurrenceDocument
                If docFilho Is Nothing Then
                    Registrar($"Ocorrência '{nome}' sem documento carregado — ignorada.")
                    Continue For
                End If

                Dim arquivoFilho As String = occ.OccurrenceFileName
                If String.IsNullOrEmpty(arquivoFilho) Then arquivoFilho = nome
                Dim item As New ItemOcorrencia With {
                    .Nome = nome,
                    .ArquivoOrigem = arquivoFilho,
                    .Documento = docFilho,
                    .Matriz = ParaDoubles(matriz, 16)}
                If occ.Subassembly Then
                    item.SubConjunto = ColetarEstrutura(CType(docFilho, SolidEdgeAssembly.AssemblyDocument), arquivoFilho, nivel + 1)
                End If
                no.Itens.Add(item)
            Catch ex As Exception
                Registrar($"Falha lendo ocorrência '{nome}': {ex.Message}")
            End Try
        Next
        Return no
    End Function

    ''' <summary>Todas as ocorrências de peça da árvore, expandindo cada uso de subconjunto repetido.</summary>
    Private Shared Sub ListarPecas(no As NoConjunto, destino As List(Of ItemOcorrencia))
        For Each item In no.Itens
            If item.SubConjunto Is Nothing Then
                destino.Add(item)
            Else
                ListarPecas(item.SubConjunto, destino)
            End If
        Next
    End Sub

    ''' <summary>
    ''' Peça repetida (mesmo arquivo de origem ou mesma geometria) reaproveita o arquivo já convertido;
    ''' só converte quando é uma definição nova no lote.
    ''' Mantém o nome original do arquivo/peça importada.
    ''' </summary>
    Private Function ObterOuConverter(item As ItemOcorrencia) As ResultadoPeca
        Dim r As ResultadoPeca = Nothing
        If cachePorArquivo.TryGetValue(item.ArquivoOrigem, r) Then
            r.Ocorrencias += 1
            Return r
        End If

        Dim assinatura As String = CalcularAssinaturaGeometrica(item.Documento)
        If assinatura <> "" AndAlso cachePorGeometria.TryGetValue(assinatura, r) Then
            Registrar($"'{Path.GetFileName(item.ArquivoOrigem)}' é idêntica a '{Path.GetFileName(r.ArquivoOrigem)}' — reutilizando {Path.GetFileName(r.ArquivoDestino)}")
            cachePorArquivo(item.ArquivoOrigem) = r
            r.Ocorrencias += 1
            Return r
        End If

        Dim nomeSugerido As String = ExtrairNomeOriginal(item.Nome)
        If String.IsNullOrWhiteSpace(nomeSugerido) OrElse nomeSugerido.StartsWith("#") Then
            nomeSugerido = ExtrairNomeOriginal(item.ArquivoOrigem)
        End If

        r = ConverterParaSheetMetal(item.Documento, item.ArquivoOrigem, nomeSugerido:=nomeSugerido)
        r.Ocorrencias = 1
        cachePorArquivo(item.ArquivoOrigem) = r
        If assinatura <> "" Then cachePorGeometria(assinatura) = r
        Return r
    End Function

    ''' <summary>
    ''' Converte uma peça para chapa síncrona (.psm) com raio interno = espessura e fator K = 0,48,
    ''' preservando o nome original de cada peça (sem sequencial numérico forçado).
    ''' Em caso de falha (usinado, bloco, superfície, geometria ruim) salva a peça original como .par.
    ''' </summary>
    Public Function ConverterParaSheetMetal(docOrigem As Object, arquivoOrigem As String,
                                            Optional manterAberto As Boolean = False,
                                            Optional nomeSugerido As String = "") As ResultadoPeca
        sequencial += 1
        Dim r As New ResultadoPeca With {.Sequencial = sequencial, .ArquivoOrigem = arquivoOrigem}
        Resultados.Add(r)

        Dim nomePeca As String = ExtrairNomeOriginal(nomeSugerido)
        If String.IsNullOrWhiteSpace(nomePeca) Then
            nomePeca = ExtrairNomeOriginal(arquivoOrigem)
        End If
        If String.IsNullOrWhiteSpace(nomePeca) Then
            Try
                nomePeca = ExtrairNomeOriginal(CStr(CallByName(docOrigem, "Name", CallType.Get)))
            Catch
            End Try
        End If
        If String.IsNullOrWhiteSpace(nomePeca) Then
            nomePeca = $"Peca_{r.Sequencial:000}"
        End If

        Dim docChapa As SolidEdgePart.SheetMetalDocument = Nothing
        Dim etapa As String = ""
        Try
            ' 1) Leva o corpo para um documento de chapa via Parasolid. O sistema de coordenadas local é
            '    preservado, então a matriz da ocorrência original continua válida para o arquivo convertido.
            etapa = "exportar Parasolid"
            Dim xt As String = Path.Combine(pastaTemp, $"{nomePeca}_{Guid.NewGuid().ToString("N").Substring(0, 6)}.x_t")
            docOrigem.SaveCopyAs(xt)
            etapa = "abrir no ambiente de chapa"
            Dim template As String = seApp.GetDefaultTemplatePath(SolidEdgeFramework.DocumentTypeConstants.igSheetMetalDocument)
            docChapa = TryCast(seApp.Documents.OpenWithTemplate(xt, template), SolidEdgePart.SheetMetalDocument)
            If docChapa Is Nothing Then Throw New InvalidOperationException("Não foi possível abrir o corpo no ambiente de chapa.")
            If docChapa.Models.Count <> 1 Then Throw New InvalidOperationException($"Peça com {docChapa.Models.Count} corpos — esperado 1.")
            If docChapa.ModelingMode <> SolidEdgePart.ModelingModeConstants.seModelingModeSynchronous Then
                Throw New InvalidOperationException("O corpo abriu em modo ordenado; a transformação em chapa exige modo síncrono.")
            End If

            ' 2) Espessura pela geometria (maior face plana × face paralela mais próxima)
            etapa = "medir espessura"
            Dim faceRef As Object = Nothing
            Dim espessura As Double = DetectarEspessura(docChapa, faceRef)

            ' 3) Transformar em chapa síncrona já com raio = espessura e fator K
            etapa = "transformar em chapa"
            Dim larguraAlivio As Double = LerParametroGlobal(docChapa, SolidEdgePart.SheetMetalGlobalConstants.seSheetMetalGlobalReliefWidth, espessura)
            Dim comprimentoAlivio As Double = LerParametroGlobal(docChapa, SolidEdgePart.SheetMetalGlobalConstants.seSheetMetalGlobalReliefLength, espessura)
            Dim arestas As Array = New Object() {}
            docChapa.TransformToSynchronousSheetmetal(faceRef, 0, arestas, Type.Missing, larguraAlivio, comprimentoAlivio, espessura, FATOR_K)
            seApp.DoIdle()

            ' 4) Fixa os padrões no documento (vale para todas as dobras)
            etapa = "aplicar K/raio"
            espessura = AplicarPadroesDobra(docChapa, espessura)

            etapa = "salvar .psm"
            r.EspessuraMm = Math.Round(espessura * 1000.0, 3)

            ' Nome de destino mantendo o nome original da peça
            Dim destinoPsm As String = Path.Combine(pastaDestino, nomePeca & ".psm")
            If File.Exists(destinoPsm) AndAlso Resultados.Any(Function(x) x IsNot r AndAlso x.ArquivoDestino.Equals(destinoPsm, StringComparison.OrdinalIgnoreCase)) Then
                Dim sufixo As Integer = 2
                Do While File.Exists(Path.Combine(pastaDestino, $"{nomePeca}_{sufixo}.psm"))
                    sufixo += 1
                Loop
                destinoPsm = Path.Combine(pastaDestino, $"{nomePeca}_{sufixo}.psm")
            End If

            r.ArquivoDestino = destinoPsm
            ApagarSeExistir(r.ArquivoDestino)
            docChapa.SaveAs(r.ArquivoDestino)
            r.Convertida = True
            Registrar($"[{r.Sequencial:000}] OK      {Path.GetFileName(arquivoOrigem)} → {Path.GetFileName(r.ArquivoDestino)} (esp. {r.EspessuraMm:0.###} mm)")

        Catch ex As Exception
            r.Convertida = False
            r.Mensagem = If(etapa = "", ex.Message, $"{etapa}: {ex.Message}")
            If docChapa IsNot Nothing Then
                Try : docChapa.Close(False) : Catch : End Try
                docChapa = Nothing
            End If
            Try
                r.ArquivoDestino = SalvarNaoConvertida(docOrigem, arquivoOrigem, nomePeca)
                Registrar($"[{r.Sequencial:000}] NAO_OK  {Path.GetFileName(arquivoOrigem)} → {Path.GetFileName(r.ArquivoDestino)}: {ex.Message}")
            Catch ex2 As Exception
                r.ArquivoDestino = ""
                r.Mensagem &= " | Falha ao salvar cópia .par: " & ex2.Message
                Registrar($"[{r.Sequencial:000}] ERRO    {Path.GetFileName(arquivoOrigem)}: {r.Mensagem}")
            End Try
        Finally
            If docChapa IsNot Nothing AndAlso Not manterAberto Then
                Try : docChapa.Close(False) : Catch : End Try
            End If
        End Try
        Return r
    End Function

    ''' <summary>
    ''' Reconstrói a árvore nativa: cada conjunto/subconjunto original vira um .asm com as peças convertidas
    ''' e os subconjuntos reconstruídos, inseridos com a matriz original (posição + rotação) relativa ao pai.
    ''' Mantém o nome original do conjunto e subconjuntos.
    ''' </summary>
    Public Sub ReconstruirMontagem()
        If raiz Is Nothing Then Throw New InvalidOperationException("Estrutura do conjunto não foi lida.")
        conjuntosMontados = 0
        Dim nomePrincipal As String = ExtrairNomeOriginal(codigoBase)
        If String.IsNullOrWhiteSpace(nomePrincipal) Then nomePrincipal = ExtrairNomeOriginal(raiz.ArquivoOrigem)
        If String.IsNullOrWhiteSpace(nomePrincipal) Then nomePrincipal = "Montagem"
        Dim destinoPrincipal As String = Path.Combine(pastaDestino, nomePrincipal & ".asm")
        ArquivoMontagem = MontarConjunto(raiz, destinoPrincipal, manterAberto:=True)
    End Sub

    Private Function MontarConjunto(no As NoConjunto, destino As String, manterAberto As Boolean) As String
        If no.ArquivoDestino <> "" Then Return no.ArquivoDestino

        ' Subconjuntos primeiro: o .asm pai referencia arquivos que já precisam existir
        For Each item In no.Itens
            If item.SubConjunto IsNot Nothing AndAlso item.SubConjunto.ArquivoDestino = "" Then
                Dim nomeSub As String = ExtrairNomeOriginal(item.Nome)
                If String.IsNullOrWhiteSpace(nomeSub) OrElse nomeSub.StartsWith("#") Then
                    nomeSub = ExtrairNomeOriginal(item.ArquivoOrigem)
                End If
                If String.IsNullOrWhiteSpace(nomeSub) Then nomeSub = $"SubConjunto_{sequencial:000}"
                Dim destinoSub As String = Path.Combine(pastaDestino, nomeSub & ".asm")
                If File.Exists(destinoSub) AndAlso conjuntos.Values.Any(Function(c) c IsNot item.SubConjunto AndAlso c.ArquivoDestino.Equals(destinoSub, StringComparison.OrdinalIgnoreCase)) Then
                    Dim sufixo As Integer = 2
                    Do While File.Exists(Path.Combine(pastaDestino, $"{nomeSub}_{sufixo}.asm"))
                        sufixo += 1
                    Loop
                    destinoSub = Path.Combine(pastaDestino, $"{nomeSub}_{sufixo}.asm")
                End If
                MontarConjunto(item.SubConjunto, destinoSub, False)
            End If
        Next

        Informar($"Montando conjunto {conjuntosMontados + 1}/{conjuntos.Count}: {Path.GetFileName(destino)}",
                 90 + CInt(9 * conjuntosMontados / conjuntos.Count))
        Dim asm As SolidEdgeAssembly.AssemblyDocument = NovoConjunto()
        Dim occs As SolidEdgeAssembly.Occurrences = asm.Occurrences

        Dim inseridas As Integer = 0
        For Each item In no.Itens
            Dim arquivo As String = If(item.SubConjunto IsNot Nothing,
                                       item.SubConjunto.ArquivoDestino,
                                       If(item.Resultado Is Nothing, "", item.Resultado.ArquivoDestino))
            If String.IsNullOrEmpty(arquivo) Then
                Registrar($"Ocorrência '{item.Nome}' sem arquivo convertido — não inserida.")
                Continue For
            End If
            If InserirComMatriz(occs, arquivo, item.Matriz, item.Nome) Then inseridas += 1
        Next

        ApagarSeExistir(destino)
        asm.SaveAs(destino)
        no.ArquivoDestino = destino
        conjuntosMontados += 1
        Registrar($"Conjunto salvo: {Path.GetFileName(destino)} ← {Path.GetFileName(no.ArquivoOrigem)} ({inseridas}/{no.Itens.Count} itens)")
        If Not manterAberto Then
            Try : asm.Close(False) : Catch : End Try
        End If
        Return destino
    End Function

    Private Function InserirComMatriz(occs As SolidEdgeAssembly.Occurrences, arquivo As String, matriz As Double(), nome As String) As Boolean
        Dim m As Array = matriz
        Try
            occs.AddWithMatrix(arquivo, m)
            Return True
        Catch
            Try
                ' Alternativa: insere na origem e aplica a matriz em seguida
                Dim occ As SolidEdgeAssembly.Occurrence = occs.AddByFilename(arquivo)
                occ.PutMatrix(m, True)
                Return True
            Catch ex As Exception
                Registrar($"Falha ao inserir '{nome}': {ex.Message}")
                Return False
            End Try
        End Try
    End Function

    Private Function NovoConjunto() As SolidEdgeAssembly.AssemblyDocument
        Dim template As String = ""
        Try : template = seApp.GetDefaultTemplatePath(SolidEdgeFramework.DocumentTypeConstants.igAssemblyDocument) : Catch : End Try
        Dim novo As Object = If(String.IsNullOrEmpty(template),
                                seApp.Documents.Add("SolidEdge.AssemblyDocument"),
                                seApp.Documents.Add("SolidEdge.AssemblyDocument", template))
        Return CType(novo, SolidEdgeAssembly.AssemblyDocument)
    End Function

    Public Function Resumo() As String
        Dim ok As Integer = Resultados.Count - TotalNaoConvertidas
        Dim sb As New StringBuilder()
        sb.AppendLine("Processamento concluído.").AppendLine()
        sb.AppendLine($"  Peças únicas: {Resultados.Count}  (ocorrências: {Resultados.Sum(Function(r) r.Ocorrencias)})")
        sb.AppendLine($"  Convertidas (.psm): {ok}")
        sb.AppendLine($"  Não convertidas (.par): {TotalNaoConvertidas}")
        If ArquivoMontagem <> "" Then
            sb.AppendLine($"  Montagem: {Path.GetFileName(ArquivoMontagem)} + {conjuntosMontados - 1} subconjunto(s) (.asm)")
        End If
        For Each r In Resultados.Where(Function(x) Not x.Convertida).Take(10)
            sb.AppendLine($"    • {Path.GetFileName(r.ArquivoDestino)}: {r.Mensagem}")
        Next
        If ArquivoLog <> "" Then sb.AppendLine().AppendLine("Log: " & ArquivoLog)
        Return sb.ToString()
    End Function

    ''' <summary>
    ''' Extrai o nome limpo original da peça/ocorrência a partir do caminho ou identificação do STEP/IGES,
    ''' removendo índice de instância do Solid Edge (ex: :1), caminhos e extensões de arquivo.
    ''' </summary>
    Public Shared Function ExtrairNomeOriginal(caminhoOuNome As String) As String
        If String.IsNullOrWhiteSpace(caminhoOuNome) Then Return ""
        Dim s As String = caminhoOuNome.Trim()
        If s.Contains("\"c) OrElse s.Contains("/"c) Then
            s = Path.GetFileName(s)
        End If
        Dim ext As String = Path.GetExtension(s)
        If Not String.IsNullOrEmpty(ext) Then
            s = Path.GetFileNameWithoutExtension(s)
        End If
        If s.Contains(":"c) Then
            s = s.Split(":"c)(0).Trim()
        End If
        Return NormalizarCodigo(s)
    End Function

    ''' <summary>Troca caracteres inválidos em nome de arquivo (e espaços) por "_".</summary>
    Public Shared Function NormalizarCodigo(codigo As String) As String
        If String.IsNullOrWhiteSpace(codigo) Then Return ""
        Dim s As String = codigo.Trim()
        For Each c In Path.GetInvalidFileNameChars()
            s = s.Replace(c, "_"c)
        Next
        Return s.Replace(" "c, "_"c)
    End Function

#Region "Geometria"

    ''' <summary>
    ''' Espessura da chapa (m): maior face plana do corpo e a face plana paralela mais próxima.
    ''' Devolve também a maior face, usada como referência da transformação. Lança exceção se o
    ''' corpo não for uma chapa (superfície, bloco, sem faces paralelas).
    ''' </summary>
    Private Shared Function DetectarEspessura(doc As Object, ByRef faceRef As Object) As Double
        faceRef = Nothing
        Dim corpo As SolidEdgeGeometry.Body = ObterCorpo(doc)
        If corpo Is Nothing Then Throw New InvalidOperationException("Corpo sólido não encontrado.")
        If Not corpo.IsSolid Then Throw New InvalidOperationException("O corpo importado não é sólido (superfícies).")

        Dim planos As New List(Of (Face As Object, Area As Double, Normal As Double(), Ponto As Double()))
        Dim faces As SolidEdgeGeometry.Faces = CType(corpo.Faces(SolidEdgeGeometry.FeatureTopologyQueryTypeConstants.igQueryPlane), SolidEdgeGeometry.Faces)
        For i As Integer = 1 To faces.Count
            Try
                Dim face As SolidEdgeGeometry.Face = CType(faces.Item(i), SolidEdgeGeometry.Face)
                Dim plano As SolidEdgeGeometry.Plane = CType(face.Geometry, SolidEdgeGeometry.Plane)
                Dim normal As Array = New Double(2) {}
                Dim ponto As Array = New Double(2) {}
                plano.GetNormalVector(normal)
                plano.GetRootPoint(ponto)
                planos.Add((face, face.Area, Normalizar(ParaDoubles(normal, 3)), ParaDoubles(ponto, 3)))
            Catch
            End Try
        Next
        If planos.Count < 2 Then Throw New InvalidOperationException("Sem faces planas suficientes para medir a espessura.")

        Dim iRef As Integer = 0
        For i As Integer = 1 To planos.Count - 1
            If planos(i).Area > planos(iRef).Area Then iRef = i
        Next
        Dim ref = planos(iRef)

        Dim menor As Double = Double.MaxValue
        For i As Integer = 0 To planos.Count - 1
            If i = iRef Then Continue For
            ' Só faces paralelas; o sentido da normal pode vir invertido conforme a orientação da face
            If Math.Abs(Escalar(ref.Normal, planos(i).Normal)) < 0.9999 Then Continue For
            Dim delta = {planos(i).Ponto(0) - ref.Ponto(0), planos(i).Ponto(1) - ref.Ponto(1), planos(i).Ponto(2) - ref.Ponto(2)}
            Dim d As Double = Math.Abs(Escalar(delta, ref.Normal))
            If d > 0.00001 AndAlso d < menor Then menor = d
        Next
        If menor = Double.MaxValue Then Throw New InvalidOperationException("Nenhuma face paralela à face principal (espessura não constante).")
        If Math.Sqrt(ref.Area) < RELACAO_MINIMA_FACE_ESPESSURA * menor Then
            Throw New InvalidOperationException($"Proporção de bloco sólido (espessura {menor * 1000:0.###} mm), não é chapa.")
        End If

        faceRef = ref.Face
        Return menor
    End Function

    ''' <summary>
    ''' Fixa raio interno de dobra = espessura e fator K = 0,48, e confere a gravação. A espessura reconhecida
    ''' pelo Solid Edge na transformação prevalece sobre a medida geométrica (que pode pegar um degrau ou
    ''' rebaixo como "face oposta"). Devolve a espessura efetiva (m).
    ''' </summary>
    Private Function AplicarPadroesDobra(doc As SolidEdgePart.SheetMetalDocument, espessuraGeometrica As Double) As Double
        Dim espessura As Double = espessuraGeometrica
        Dim espessuraSE As Double = LerParametroGlobal(doc, SolidEdgePart.SheetMetalGlobalConstants.seSheetMetalGlobalMaterialThickness, 0)
        If espessuraSE > 0 Then
            If Math.Abs(espessuraSE - espessuraGeometrica) > espessuraGeometrica * 0.02 Then
                Registrar($"Aviso: espessura do Solid Edge ({espessuraSE * 1000:0.###} mm) difere da medida na geometria ({espessuraGeometrica * 1000:0.###} mm) — usada a do Solid Edge.")
            End If
            espessura = espessuraSE
        End If

        Try : doc.SetGlobalParameter(SolidEdgePart.SheetMetalGlobalConstants.seSheetMetalNeutralFactorFromExcel, False) : Catch : End Try
        Try
            doc.SetGlobalParameter(SolidEdgePart.SheetMetalGlobalConstants.seSheetMetalGlobalBendEquationType,
                                   SolidEdgeConstants.SheetMetalGlobalBendEquationConstants.seSheetMetalGlobalBendEquationStandard)
        Catch
        End Try
        doc.SetGlobalParameter(SolidEdgePart.SheetMetalGlobalConstants.seSheetMetalGlobalBendRadius, espessura)
        doc.SetGlobalParameter(SolidEdgePart.SheetMetalGlobalConstants.seSheetMetalGlobalNeutralFactor, FATOR_K)
        Try : doc.Recompute() : Catch : End Try
        seApp.DoIdle()

        Dim k As Double = LerParametroGlobal(doc, SolidEdgePart.SheetMetalGlobalConstants.seSheetMetalGlobalNeutralFactor, -1)
        Dim raio As Double = LerParametroGlobal(doc, SolidEdgePart.SheetMetalGlobalConstants.seSheetMetalGlobalBendRadius, -1)
        If Math.Abs(k - FATOR_K) > 0.0001 OrElse Math.Abs(raio - espessura) > 0.000001 Then
            Throw New InvalidOperationException($"Não foi possível fixar K={FATOR_K} e raio = espessura (lido K={k:0.###}, R={raio * 1000:0.###} mm).")
        End If
        Return espessura
    End Function

    ''' <summary>
    ''' Assinatura da geometria no sistema de coordenadas LOCAL da peça: volume e caixa envolvente de
    ''' cada face. Só coincide para peças idênticas na mesma orientação — assim a matriz da ocorrência
    ''' continua válida e peças espelhadas não são confundidas. Vazio se não for possível calcular.
    ''' </summary>
    Private Shared Function CalcularAssinaturaGeometrica(doc As Object) As String
        Try
            Dim corpo As SolidEdgeGeometry.Body = ObterCorpo(doc)
            If corpo Is Nothing Then Return ""

            Dim faces As SolidEdgeGeometry.Faces = CType(corpo.Faces(SolidEdgeGeometry.FeatureTopologyQueryTypeConstants.igQueryAll), SolidEdgeGeometry.Faces)
            Dim caixas As New List(Of String)
            For i As Integer = 1 To faces.Count
                Dim face As SolidEdgeGeometry.Face = CType(faces.Item(i), SolidEdgeGeometry.Face)
                Dim minimo As Array = New Double(2) {}
                Dim maximo As Array = New Double(2) {}
                face.GetRange(minimo, maximo)
                caixas.Add(String.Join(",", ParaDoubles(minimo, 3).Concat(ParaDoubles(maximo, 3)).Select(Function(v) EmMm(v))))
            Next
            caixas.Sort(StringComparer.Ordinal)

            Dim volumeMm3 As String = (Math.Round(corpo.Volume * 1000000000.0) + 0.0).ToString("0", CultureInfo.InvariantCulture)
            Dim texto As String = volumeMm3 & "|" & faces.Count & "|" & String.Join(";", caixas)
            Using sha As SHA1 = SHA1.Create()
                Return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(texto))).Replace("-", "")
            End Using
        Catch
            Return ""
        End Try
    End Function

    Private Shared Function ObterCorpo(doc As Object) As SolidEdgeGeometry.Body
        Dim modelos As SolidEdgePart.Models = doc.Models
        If modelos Is Nothing OrElse modelos.Count = 0 Then Return Nothing
        Return TryCast(modelos.Item(1).Body, SolidEdgeGeometry.Body)
    End Function

    Private Shared Function ParaDoubles(arr As Array, n As Integer) As Double()
        Dim r(n - 1) As Double
        Dim inicio As Integer = arr.GetLowerBound(0)
        For i As Integer = 0 To n - 1
            r(i) = Convert.ToDouble(arr.GetValue(inicio + i), CultureInfo.InvariantCulture)
        Next
        Return r
    End Function

    Private Shared Function Escalar(a As Double(), b As Double()) As Double
        Return a(0) * b(0) + a(1) * b(1) + a(2) * b(2)
    End Function

    Private Shared Function Normalizar(v As Double()) As Double()
        Dim n As Double = Math.Sqrt(Escalar(v, v))
        If n = 0 Then Return v
        Return {v(0) / n, v(1) / n, v(2) / n}
    End Function

    ' Metros → mm com 2 casas; "+ 0.0" evita "-0.00" em coordenadas nulas
    Private Shared Function EmMm(v As Double) As String
        Return (Math.Round(v * 1000.0, 2) + 0.0).ToString("0.00", CultureInfo.InvariantCulture)
    End Function

#End Region

#Region "Arquivos e log"

    Private Shared Function LerParametroGlobal(doc As SolidEdgePart.SheetMetalDocument, parametro As SolidEdgePart.SheetMetalGlobalConstants, padrao As Double) As Double
        Try
            Dim valor As Object = Nothing
            doc.GetGlobalParameter(parametro, valor)
            Dim d As Double = Convert.ToDouble(valor, CultureInfo.InvariantCulture)
            Return If(d > 0, d, padrao)
        Catch
            Return padrao
        End Try
    End Function

    Private Function SalvarNaoConvertida(docOrigem As Object, arquivoOrigem As String, nomeBasePeca As String) As String
        Dim destino As String = Path.Combine(pastaDestino, nomeBasePeca & ".par")
        If File.Exists(destino) AndAlso Resultados.Any(Function(x) x.ArquivoDestino.Equals(destino, StringComparison.OrdinalIgnoreCase)) Then
            Dim sufixo As Integer = 2
            Do While File.Exists(Path.Combine(pastaDestino, $"{nomeBasePeca}_{sufixo}.par"))
                sufixo += 1
            Loop
            destino = Path.Combine(pastaDestino, $"{nomeBasePeca}_{sufixo}.par")
        End If
        ApagarSeExistir(destino)
        Try
            docOrigem.SaveCopyAs(destino)
        Catch
            If Not File.Exists(arquivoOrigem) Then Throw
            File.Copy(arquivoOrigem, destino, True)
        End Try
        Return destino
    End Function

    Private Shared Sub ApagarSeExistir(caminho As String)
        If File.Exists(caminho) Then File.Delete(caminho)
    End Sub

    Private Sub Informar(texto As String, percentual As Integer)
        progresso?.Invoke(texto, percentual)
    End Sub

    Private Sub Registrar(mensagem As String)
        historico.AppendLine($"{DateTime.Now:HH:mm:ss} {mensagem}")
        Debug.WriteLine("[3D Inteligente] " & mensagem)
    End Sub

    Private Sub GravarLog()
        Try
            Dim sb As New StringBuilder()
            sb.AppendLine($"SINCO - 3D Inteligente | {DateTime.Now:dd/MM/yyyy HH:mm:ss} | Código: {codigoBase}")
            sb.AppendLine($"Fator K: {FATOR_K.ToString(CultureInfo.InvariantCulture)} | Raio interno = espessura")
            sb.AppendLine()
            sb.AppendLine("SEQ;STATUS;ESPESSURA_MM;OCORRENCIAS;ORIGEM;DESTINO;MENSAGEM")
            For Each r In Resultados
                sb.AppendLine(String.Join(";", r.Sequencial.ToString("000"), If(r.Convertida, "OK", "NAO_OK"),
                                          r.EspessuraMm.ToString("0.###", CultureInfo.InvariantCulture), r.Ocorrencias,
                                          r.ArquivoOrigem, r.ArquivoDestino, r.Mensagem))
            Next
            sb.AppendLine()
            sb.Append(historico)

            ArquivoLog = Path.Combine(pastaDestino, $"{codigoBase}_LOG.txt")
            File.WriteAllText(ArquivoLog, sb.ToString(), Encoding.UTF8)
        Catch ex As Exception
            Debug.WriteLine("Falha ao gravar log do 3D Inteligente: " & ex.Message)
        End Try
    End Sub

#End Region

End Class
