Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Runtime.InteropServices
Imports System.Text
Imports SolidEdgeAssembly
Imports SolidEdgeDraft
Imports SolidEdgeFramework
Imports SolidEdgeFrameworkSupport

Public Class InfoConjuntoArvore
    Public Property CaminhoAsm As String = ""
    Public Property NomeConjunto As String = ""
    Public Property Nivel As Integer = 0
    Public Property CaminhoDft As String = ""
    Public Property QuantidadeOcorrenciasNaArvore As Integer = 1
    Public Property TemDftExistente As Boolean = False
    Public Property JaTemFolhaExplodida As Boolean = False
    Public Property FolhaExplodidaExistente As String = ""
    Public Property StatusExecucao As String = "Pendente"
    Public Property PaginasCriadas As Integer = 0
    Public Property ConfiguracaoExplodidaUsada As String = ""
    Public Property CaminhoPdf As String = ""
    Public Property PdfGerado As Boolean = False
    Public Property Detalhe As String = ""
End Class

Public Class ItemComponenteTopo
    Public Property CaminhoArquivo As String = ""
    Public Property NomeExibicao As String = ""
    Public Property EhSubmontagem As Boolean = False
    Public Property Quantidade As Integer = 1
    Public Property VolumeEstimado As Double = 0.0
    Public Property NomesOcorrencias As New List(Of String)()
End Class

Public Class EtapaManual
    Public Property NumeroEtapa As Integer = 1
    Public Property TotalEtapas As Integer = 1
    Public Property Titulo As String = ""
    Public Property ItensDaEtapa As New List(Of ItemComponenteTopo)()
    Public Property ItensAnteriores As New List(Of ItemComponenteTopo)()
End Class

Public Class ResultadoManualExplodido
    Public Property ConjuntosAnalisados As New List(Of InfoConjuntoArvore)()
    Public Property TotalConjuntosUnicos As Integer = 0
    Public Property TotalGerados As Integer = 0
    Public Property TotalPulados As Integer = 0
    Public Property TotalPaginasCriadas As Integer = 0
    Public Property TotalPdfsGerados As Integer = 0
    Public Property Erros As New List(Of String)()
    Public Property LogLinhas As New List(Of String)()
End Class

''' <summary>
''' Gera manuais de montagem com vistas explodidas no Solid Edge para o conjunto ativo e suas submontagens.
''' </summary>
Public Class ClManualExplodidoSolidEdge

    Private Const NomeConfigPadrao As String = "SINCO_EXPLODIDA"
    Private Const CmdAmbienteExplodido As Integer = 33079 ' AssemblyEnvironmentsExplodedView
    Private Const CmdColapsarExplosao As Integer = 65069 ' ExplodeExplodedViewCollapse
    Private Const LimiteNomeFolha As Integer = 31

    ''' <summary>
    ''' Verifica se o nome da folha indica um desenho já explodido ou manual de montagem.
    ''' </summary>
    Public Shared Function EhNomeFolhaExplodida(nomeFolha As String) As Boolean
        If String.IsNullOrWhiteSpace(nomeFolha) Then Return False
        Dim normalizado As String = RemoverAcentos(nomeFolha).ToLowerInvariant()
        Return normalizado.Contains("explod") OrElse normalizado.Contains("manual")
    End Function

    ''' <summary>
    ''' Planeja etapas sequenciais progressivas para montagens complexas; retorna lista vazia para montagens simples.
    ''' </summary>
    Public Shared Function PlanejarEtapasManual(itensTopo As List(Of ItemComponenteTopo),
                                                Optional limiarComplexidadeItens As Integer = 12,
                                                Optional maxItensPorEtapa As Integer = 7,
                                                Optional maxEtapas As Integer = 4) As List(Of EtapaManual)
        Dim resultado As New List(Of EtapaManual)()
        If itensTopo Is Nothing OrElse itensTopo.Count = 0 Then Return resultado

        Dim totalOcorrencias As Integer = itensTopo.Sum(Function(x) Math.Max(1, x.Quantidade))
        If itensTopo.Count <= limiarComplexidadeItens AndAlso (totalOcorrencias <= 16 OrElse itensTopo.Count < 4) Then
            Return resultado
        End If

        Dim maxEtapasSeguras As Integer = Math.Max(2, maxEtapas)
        Dim volumesPecas As List(Of Double) = itensTopo _
            .Where(Function(x) Not x.EhSubmontagem) _
            .Select(Function(x) x.VolumeEstimado) _
            .OrderBy(Function(v) v) _
            .ToList()
        If volumesPecas.Count = 0 Then
            volumesPecas = itensTopo.Select(Function(x) x.VolumeEstimado).OrderBy(Function(v) v).ToList()
        End If
        Dim medianaVolume As Double = If(volumesPecas.Count > 0, volumesPecas(volumesPecas.Count \ 2), 0.0)

        Dim ordenados As List(Of ItemComponenteTopo) = itensTopo _
            .OrderBy(Function(x)
                         If Not x.EhSubmontagem AndAlso x.VolumeEstimado > medianaVolume Then Return 1
                         If x.EhSubmontagem Then Return 2
                         Return 3
                     End Function) _
            .ThenByDescending(Function(x) x.VolumeEstimado) _
            .ThenBy(Function(x) x.NomeExibicao, StringComparer.OrdinalIgnoreCase) _
            .ToList()

        Dim limitePorEtapa As Integer = Math.Max(Math.Max(2, maxItensPorEtapa), CInt(Math.Ceiling(ordenados.Count / CDbl(maxEtapasSeguras))))

        Dim blocos As New List(Of List(Of ItemComponenteTopo))()
        For i As Integer = 0 To ordenados.Count - 1 Step limitePorEtapa
            blocos.Add(ordenados.Skip(i).Take(limitePorEtapa).ToList())
        Next

        ' Evita etapa final isolada com apenas 1 item.
        If blocos.Count >= 2 AndAlso blocos(blocos.Count - 1).Count = 1 Then
            blocos(blocos.Count - 2).AddRange(blocos(blocos.Count - 1))
            blocos.RemoveAt(blocos.Count - 1)
        End If

        Dim acumulados As New List(Of ItemComponenteTopo)()
        Dim totalEtapas As Integer = blocos.Count
        For idx As Integer = 0 To totalEtapas - 1
            Dim blocoAtual As List(Of ItemComponenteTopo) = blocos(idx)
            Dim etapa As New EtapaManual() With {
                .NumeroEtapa = idx + 1,
                .TotalEtapas = totalEtapas,
                .Titulo = DefinirTituloEtapa(blocoAtual, idx, totalEtapas, medianaVolume),
                .ItensDaEtapa = New List(Of ItemComponenteTopo)(blocoAtual),
                .ItensAnteriores = New List(Of ItemComponenteTopo)(acumulados)
            }
            resultado.Add(etapa)
            acumulados.AddRange(blocoAtual)
        Next

        Return resultado
    End Function

    ''' <summary>
    ''' Gera um nome de folha único dentro do conjunto de nomes existentes, evitando colisões e excesso de tamanho.
    ''' </summary>
    Public Shared Function GerarNomeFolhaUnico(nomesExistentes As IEnumerable(Of String), nomeBase As String) As String
        Dim conjunto As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        If nomesExistentes IsNot Nothing Then
            For Each n In nomesExistentes
                If Not String.IsNullOrWhiteSpace(n) Then conjunto.Add(n.Trim())
            Next
        End If

        Dim baseLimpa As String = If(String.IsNullOrWhiteSpace(nomeBase), "Explodida", nomeBase.Trim())
        If baseLimpa.Length > LimiteNomeFolha Then
            baseLimpa = baseLimpa.Substring(0, LimiteNomeFolha).Trim()
        End If

        If Not conjunto.Contains(baseLimpa) Then Return baseLimpa

        Dim contador As Integer = 2
        While True
            Dim sufixo As String = $" ({contador})"
            Dim maxBase As Integer = Math.Max(1, LimiteNomeFolha - sufixo.Length)
            Dim prefixo As String = If(baseLimpa.Length > maxBase, baseLimpa.Substring(0, maxBase).Trim(), baseLimpa)
            Dim candidato As String = prefixo & sufixo
            If Not conjunto.Contains(candidato) Then Return candidato
            contador += 1
        End While

        Return baseLimpa
    End Function

    ''' <summary>
    ''' Percorre recursivamente a montagem ativa e todas as submontagens únicas, verificando quais já possuem folha explodida.
    ''' </summary>
    Public Shared Function ColetarArvoreConjuntos(seApp As SolidEdgeFramework.Application,
                                                  asmRaiz As SolidEdgeAssembly.AssemblyDocument,
                                                  docsJaAbertos As HashSet(Of String),
                                                  Optional onProgresso As Action(Of String) = Nothing) As List(Of InfoConjuntoArvore)
        If seApp Is Nothing Then Throw New ArgumentNullException(NameOf(seApp))
        If asmRaiz Is Nothing Then Throw New ArgumentNullException(NameOf(asmRaiz))

        Dim mapa As New Dictionary(Of String, InfoConjuntoArvore)(StringComparer.OrdinalIgnoreCase)
        Dim visitadosRecursao As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        Dim caminhoRaiz As String = NormalizarCaminho(asmRaiz.FullName)
        If Not String.IsNullOrWhiteSpace(caminhoRaiz) Then
            mapa(caminhoRaiz) = CriarInfoConjunto(caminhoRaiz, 0)
            visitadosRecursao.Add(caminhoRaiz)
        End If

        Reportar(onProgresso, $"Lendo estrutura de: {System.IO.Path.GetFileName(caminhoRaiz)}")

        Try
            If asmRaiz.Occurrences IsNot Nothing Then
                For i As Integer = 1 To asmRaiz.Occurrences.Count
                    Dim occ As Occurrence = Nothing
                    Try
                        occ = asmRaiz.Occurrences.Item(i)
                    Catch
                        Continue For
                    End Try
                    If occ Is Nothing Then Continue For

                    Dim ehSub As Boolean = False
                    Try : ehSub = occ.Subassembly : Catch : ehSub = False : End Try
                    If Not ehSub Then Continue For

                    Dim arqSub As String = ""
                    Try : arqSub = NormalizarCaminho(occ.OccurrenceFileName) : Catch : arqSub = "" : End Try
                    If Not EhArquivoMontagemValido(arqSub) Then Continue For

                    RegistrarSubmontagemRecursiva(arqSub, 1, occ, mapa, visitadosRecursao, onProgresso)
                Next
            End If
        Catch
        End Try

        Dim listaOrdenada As List(Of InfoConjuntoArvore) = mapa.Values _
            .OrderBy(Function(c) c.Nivel) _
            .ThenBy(Function(c) c.NomeConjunto, StringComparer.OrdinalIgnoreCase) _
            .ToList()

        Dim prevScreen As Boolean = True
        Dim prevInteractive As Boolean = True
        PausarRenderizacaoCOM(seApp, prevScreen, prevInteractive)
        Try
            Dim idx As Integer = 0
            For Each info In listaOrdenada
                idx += 1
                If info.TemDftExistente Then
                    Reportar(onProgresso, $"Verificando detalhamento ({idx}/{listaOrdenada.Count}): {System.IO.Path.GetFileName(info.CaminhoDft)}")
                    InspecionarFolhaExplodidaNoDft(seApp, info, docsJaAbertos)
                Else
                    Reportar(onProgresso, $"Mapeado ({idx}/{listaOrdenada.Count}): {info.NomeConjunto} (sem .dft)")
                End If
            Next
        Finally
            RestaurarRenderizacaoCOM(seApp, prevScreen, prevInteractive)
        End Try

        Return listaOrdenada
    End Function

    ''' <summary>
    ''' Executa a criação da configuração explodida 3D e das páginas dinâmicas no .dft de cada montagem elegível.
    ''' </summary>
    Public Shared Function GerarManualCompleto(seApp As SolidEdgeFramework.Application,
                                               asmRaiz As SolidEdgeAssembly.AssemblyDocument,
                                               conjuntos As List(Of InfoConjuntoArvore),
                                               docsJaAbertos As HashSet(Of String),
                                               Optional onProgresso As Action(Of Integer, Integer, String) = Nothing) As ResultadoManualExplodido
        Dim res As New ResultadoManualExplodido()
        If conjuntos Is Nothing Then Return res

        res.ConjuntosAnalisados = conjuntos
        res.TotalConjuntosUnicos = conjuntos.Count
        res.LogLinhas.Add($"SINCO - Manual de Montagem / Vista Explodida | {DateTime.Now:dd/MM/yyyy HH:mm:ss}")
        res.LogLinhas.Add($"Montagem principal: {asmRaiz?.FullName}")
        res.LogLinhas.Add($"Conjuntos únicos na árvore: {conjuntos.Count}")
        res.LogLinhas.Add("")

        Dim caminhoRaiz As String = If(asmRaiz IsNot Nothing, NormalizarCaminho(asmRaiz.FullName), "")
        Dim caminhoDftRaiz As String = If(Not String.IsNullOrWhiteSpace(caminhoRaiz), System.IO.Path.ChangeExtension(caminhoRaiz, ".dft"), "")

        Dim prevScreen As Boolean = True
        Dim prevInteractive As Boolean = True
        Dim prevDelay As Boolean = False
        Try : prevDelay = seApp.DelayCompute : Catch : prevDelay = False : End Try
        PausarRenderizacaoCOM(seApp, prevScreen, prevInteractive)

        Dim total As Integer = conjuntos.Count
        Try
            For i As Integer = 0 To total - 1
                Dim info As InfoConjuntoArvore = conjuntos(i)
                Dim prefixo As String = $"[{i + 1}/{total}] {info.NomeConjunto}"
                onProgresso?.Invoke(i + 1, total, $"{prefixo}: Abrindo montagem...")

                If info.JaTemFolhaExplodida Then
                    info.StatusExecucao = "Pulado (já explodido)"
                    info.Detalhe = $"Folha existente: {info.FolhaExplodidaExistente}"
                    res.TotalPulados += 1
                    res.LogLinhas.Add($"[PULADO] Nível {info.Nivel} | {info.NomeConjunto} | {info.Detalhe}")
                    Continue For
                End If

                Dim asmDoc As AssemblyDocument = Nothing
                Dim abriuAsmAgora As Boolean = False
                Dim draftDoc As DraftDocument = Nothing
                Dim abriuDftAgora As Boolean = False
                Dim dftEraNovo As Boolean = False

                Try
                    asmDoc = ObterOuAbrirMontagem(seApp, info.CaminhoAsm, docsJaAbertos, abriuAsmAgora)
                    If asmDoc Is Nothing Then
                        Throw New InvalidOperationException($"Não foi possível abrir a montagem '{info.CaminhoAsm}'.")
                    End If

                    onProgresso?.Invoke(i + 1, total, $"{prefixo}: Gerando configuração explodida 3D...")
                    Dim detalheConfig As String = ""
                    Dim nomeConfig As String = GarantirConfiguracaoExplodida(seApp, asmDoc, detalheConfig)
                    info.ConfiguracaoExplodidaUsada = nomeConfig

                    Dim escalaEstimada As Double = CalcularEscalaInicialEstimada(asmDoc, 0.25, 0.20)
                    Dim itensTopo As List(Of ItemComponenteTopo) = ColetarItensTopo(asmDoc)
                    Dim etapas As List(Of EtapaManual) = PlanejarEtapasManual(itensTopo)
                    onProgresso?.Invoke(i + 1, total, $"{prefixo}: Lendo componentes ({itensTopo.Count})...")

                    onProgresso?.Invoke(i + 1, total, $"{prefixo}: Abrindo/criando .dft...")
                    draftDoc = AbrirOuCriarDraft(seApp, info.CaminhoDft, info.TemDftExistente, docsJaAbertos, abriuDftAgora, dftEraNovo)
                    If draftDoc Is Nothing Then
                        Throw New InvalidOperationException($"Não foi possível abrir ou criar o detalhamento '{info.CaminhoDft}'.")
                    End If

                    Dim nomesExistentes As HashSet(Of String) = ObterNomesFolhasTrabalho(draftDoc)
                    Dim folhasAntes As Integer = ContarFolhasTrabalho(draftDoc)
                    Dim bgReferencia As Sheet = ObterFolhaFundoReferencia(draftDoc)
                    Dim bgNome As String = ObterNomeFolha(bgReferencia)

                    Dim modelLink As ModelLink = ObterOuAdicionarModelLink(draftDoc, info.CaminhoAsm)
                    Dim folhaGeral As Sheet = Nothing

                    If dftEraNovo Then
                        folhaGeral = ObterPrimeiraFolhaTrabalho(draftDoc)
                        If folhaGeral Is Nothing Then
                            folhaGeral = CriarNovaFolhaTrabalho(draftDoc, GerarNomeFolhaUnico(nomesExistentes, "Explodida - Geral"), bgReferencia)
                        Else
                            Dim nomeOriginal As String = ObterNomeFolha(folhaGeral)
                            Dim novoNome As String = GerarNomeFolhaUnico(nomesExistentes.Where(Function(n) Not n.Equals(nomeOriginal, StringComparison.OrdinalIgnoreCase)), "Explodida - Geral")
                            folhaGeral.Name = novoNome
                            If bgReferencia IsNot Nothing Then
                                Try
                                    folhaGeral.Background = bgReferencia
                                    folhaGeral.BackgroundVisible = True
                                Catch
                                End Try
                            End If
                        End If
                    Else
                        Dim nomeGeral As String = GerarNomeFolhaUnico(nomesExistentes, "Explodida - Geral")
                        folhaGeral = CriarNovaFolhaTrabalho(draftDoc, nomeGeral, bgReferencia)
                    End If

                    nomesExistentes.Add(ObterNomeFolha(folhaGeral))
                    Dim indiceAtual As Integer = i + 1
                    onProgresso?.Invoke(indiceAtual, total, $"{prefixo}: Criando vista explodida geral...")
                    PreencherFolhaGeralExplodida(draftDoc, folhaGeral, modelLink, info, nomeConfig, bgNome, escalaEstimada,
                                                 Sub() onProgresso?.Invoke(indiceAtual, total, $"{prefixo}: Gerando balões e Lista de Peças..."))

                    For Each etapa In etapas
                        onProgresso?.Invoke(i + 1, total, $"{prefixo}: Criando etapa {etapa.NumeroEtapa}/{etapas.Count}...")
                        Dim nomeBaseEtapa As String = $"Explodida - Etapa {etapa.NumeroEtapa}"
                        Dim nomeFolhaEtapa As String = GerarNomeFolhaUnico(nomesExistentes, nomeBaseEtapa)
                        nomesExistentes.Add(nomeFolhaEtapa)

                        Dim folhaEtapa As Sheet = CriarNovaFolhaTrabalho(draftDoc, nomeFolhaEtapa, bgReferencia)
                        PreencherFolhaEtapaExplodida(seApp, draftDoc, folhaEtapa, modelLink, info, nomeConfig, etapa, itensTopo, escalaEstimada)
                    Next

                    Dim folhasDepois As Integer = ContarFolhasTrabalho(draftDoc)
                    Dim paginasNovas As Integer = If(dftEraNovo, Math.Max(1, folhasDepois), Math.Max(1, folhasDepois - folhasAntes))

                    onProgresso?.Invoke(i + 1, total, $"{prefixo}: Salvando .dft...")
                    If dftEraNovo Then
                        draftDoc.SaveAs(info.CaminhoDft)
                        info.TemDftExistente = True
                    Else
                        draftDoc.Save()
                    End If

                    ' Exporta automaticamente o PDF completo (.pdf) logo após salvar o detalhamento.
                    onProgresso?.Invoke(i + 1, total, $"{prefixo}: Exportando PDF...")
                    Dim caminhoPdfDestino As String = System.IO.Path.ChangeExtension(info.CaminhoDft, ".pdf")
                    Dim erroPdf As String = ""
                    If ExportarDraftAbertoParaPdf(seApp, draftDoc, info.NomeConjunto, caminhoPdfDestino, erroPdf) Then
                        info.CaminhoPdf = caminhoPdfDestino
                        info.PdfGerado = True
                        res.TotalPdfsGerados += 1
                    Else
                        info.CaminhoPdf = caminhoPdfDestino
                        info.PdfGerado = False
                        res.Erros.Add($"{info.NomeConjunto} (PDF): {erroPdf}")
                    End If

                    If folhaGeral IsNot Nothing AndAlso info.CaminhoDft.Equals(caminhoDftRaiz, StringComparison.OrdinalIgnoreCase) Then
                        Try : folhaGeral.Activate() : Catch : End Try
                    End If

                    info.PaginasCriadas = paginasNovas
                    info.StatusExecucao = If(dftEraNovo, "Gerado (novo .dft)", "Atualizado (.dft existente)")
                    Dim statusPdf As String = If(info.PdfGerado, "PDF: OK", $"PDF: Falha ({erroPdf})")
                    info.Detalhe = If(String.IsNullOrWhiteSpace(detalheConfig),
                                      $"{paginasNovas} página(s) | Etapas: {etapas.Count} | {statusPdf}",
                                      $"{paginasNovas} página(s) | Etapas: {etapas.Count} | {statusPdf} | {detalheConfig}")

                    res.TotalGerados += 1
                    res.TotalPaginasCriadas += paginasNovas
                    res.LogLinhas.Add($"[OK] Nível {info.Nivel} | {info.NomeConjunto} | {info.StatusExecucao} | {info.Detalhe} | Config: {If(String.IsNullOrWhiteSpace(nomeConfig), "(Padrão)", nomeConfig)} | {info.CaminhoDft}" &
                                      If(info.PdfGerado, $" | {info.CaminhoPdf}", ""))
                Catch ex As Exception
                    info.StatusExecucao = "Erro"
                    info.Detalhe = ex.Message
                    Dim msgErro As String = $"{info.NomeConjunto} ({info.CaminhoAsm}): {ex.Message}"
                    res.Erros.Add(msgErro)
                    res.LogLinhas.Add($"[ERRO] {msgErro}")
                Finally
                    ' Mantém o .dft da montagem principal aberto para conferência; fecha auxiliares abertos durante o lote.
                    Dim manterDftPrincipalAberto As Boolean = info.CaminhoDft.Equals(caminhoDftRaiz, StringComparison.OrdinalIgnoreCase) AndAlso info.StatusExecucao <> "Erro"
                    If draftDoc IsNot Nothing AndAlso Not manterDftPrincipalAberto AndAlso (abriuDftAgora OrElse dftEraNovo) Then
                        FecharDocumentoSemSalvar(draftDoc)
                    End If
                    If asmDoc IsNot Nothing AndAlso abriuAsmAgora AndAlso Not info.CaminhoAsm.Equals(caminhoRaiz, StringComparison.OrdinalIgnoreCase) Then
                        FecharDocumentoSemSalvar(asmDoc)
                    End If
                    Try : seApp.DoIdle() : Catch : End Try
                End Try
            Next
        Finally
            Try : seApp.DelayCompute = prevDelay : Catch : End Try
            RestaurarRenderizacaoCOM(seApp, prevScreen, prevInteractive)
        End Try

        ' Garante montagem principal ativa caso nenhum .dft principal tenha permanecido aberto.
        Try
            If Not String.IsNullOrWhiteSpace(caminhoDftRaiz) AndAlso File.Exists(caminhoDftRaiz) Then
                Dim docPrincipal As DraftDocument = TryCast(BuscarDocumentoAberto(seApp, caminhoDftRaiz), DraftDocument)
                If docPrincipal IsNot Nothing Then
                    docPrincipal.Activate()
                End If
            End If
        Catch
        End Try

        Return res
    End Function

    ''' <summary>
    ''' Garante a existência de uma configuração explodida salva no arquivo .asm e retorna seu nome.
    ''' </summary>
    Public Shared Function GarantirConfiguracaoExplodida(seApp As SolidEdgeFramework.Application,
                                                        asmDoc As SolidEdgeAssembly.AssemblyDocument,
                                                        ByRef detalhe As String) As String
        detalhe = ""
        If asmDoc Is Nothing Then Return ""

        Dim nomeExistente As String = ProcurarConfiguracaoExplodidaExistente(asmDoc)
        If Not String.IsNullOrWhiteSpace(nomeExistente) Then
            Return nomeExistente
        End If

        Dim cfgAnterior As String = ""
        Try : cfgAnterior = asmDoc.ActiveConfiguration : Catch : cfgAnterior = "" : End Try

        Try : asmDoc.Activate() : Catch : End Try

        Dim erroExplode As String = ""
        Dim explodiu As Boolean = False
        Dim entrouNoEra As Boolean = False

        Try
            asmDoc.AutoExplode(AutoExplodeSelectionTypeConstants.seTopLevelAssembly, True, AutoExplodeTechniqueConstants.seBySubassemblyLevel, erroExplode)
            explodiu = String.IsNullOrWhiteSpace(erroExplode)
        Catch
            explodiu = False
        End Try

        If Not explodiu Then
            Try
                entrouNoEra = True
                seApp.StartCommand(CType(CmdAmbienteExplodido, SolidEdgeFramework.SolidEdgeCommandConstants))
                seApp.DoIdle()
                erroExplode = ""
                asmDoc.AutoExplode(AutoExplodeSelectionTypeConstants.seTopLevelAssembly, True, AutoExplodeTechniqueConstants.seBySubassemblyLevel, erroExplode)
                explodiu = String.IsNullOrWhiteSpace(erroExplode)
            Catch ex As Exception
                detalhe = "Explosão automática indisponível (" & ex.Message & "); aplicada vista isométrica padrão."
            End Try
        End If

        If Not explodiu Then
            If String.IsNullOrWhiteSpace(detalhe) Then
                detalhe = If(String.IsNullOrWhiteSpace(erroExplode),
                             "AutoExplode sem deslocamento disponível; aplicada vista isométrica padrão.",
                             $"AutoExplode ({erroExplode}); aplicada vista isométrica padrão.")
            End If
            TentarRestaurarEstadoMontagem(seApp, asmDoc, cfgAnterior, entrouNoEra)
            Return ""
        End If

        Dim nomeCriado As String = NomeConfigPadrao
        Try
            Dim cfgAlvo As Configuration = BuscarConfiguracaoPorNome(asmDoc, nomeCriado)
            If cfgAlvo IsNot Nothing Then
                cfgAlvo.Update()
                cfgAlvo.Save()
            Else
                cfgAlvo = asmDoc.Configurations.Add(nomeCriado)
                cfgAlvo.Save()
            End If
        Catch ex As Exception
            detalhe = "Falha ao salvar configuração explodida (" & ex.Message & ")."
            nomeCriado = ""
        End Try

        TentarRestaurarEstadoMontagem(seApp, asmDoc, cfgAnterior, entrouNoEra)
        Try : asmDoc.Save() : Catch : End Try
        Return nomeCriado
    End Function

    Private Shared Sub RegistrarSubmontagemRecursiva(caminhoAsm As String,
                                                      nivel As Integer,
                                                      noAtual As Object,
                                                      mapa As Dictionary(Of String, InfoConjuntoArvore),
                                                      visitadosRecursao As HashSet(Of String),
                                                      onProgresso As Action(Of String))
        Dim existente As InfoConjuntoArvore = Nothing
        If mapa.TryGetValue(caminhoAsm, existente) Then
            existente.QuantidadeOcorrenciasNaArvore += 1
            If nivel < existente.Nivel Then existente.Nivel = nivel
        Else
            existente = CriarInfoConjunto(caminhoAsm, nivel)
            mapa(caminhoAsm) = existente
            Reportar(onProgresso, $"Mapeando árvore ({mapa.Count}): {existente.NomeConjunto} (nível {nivel})")
        End If

        If visitadosRecursao.Contains(caminhoAsm) Then Exit Sub
        visitadosRecursao.Add(caminhoAsm)

        Try
            Dim subOccs As SubOccurrences = ObterSubOccurrences(noAtual)
            If subOccs IsNot Nothing AndAlso subOccs.Count > 0 Then
                For i As Integer = 1 To subOccs.Count
                    Dim subOcc As SubOccurrence = Nothing
                    Try
                        subOcc = subOccs.Item(i)
                    Catch
                        Continue For
                    End Try
                    If subOcc Is Nothing Then Continue For

                    Dim ehSub As Boolean = False
                    Try : ehSub = subOcc.Subassembly : Catch : ehSub = False : End Try
                    If Not ehSub Then Continue For

                    Dim arqFilho As String = ""
                    Try : arqFilho = NormalizarCaminho(subOcc.SubOccurrenceFileName) : Catch : arqFilho = "" : End Try
                    If Not EhArquivoMontagemValido(arqFilho) Then Continue For

                    RegistrarSubmontagemRecursiva(arqFilho, nivel + 1, subOcc, mapa, visitadosRecursao, onProgresso)
                Next
            Else
                Dim docSub As AssemblyDocument = ObterDocumentoSubmontagemSeCarregado(noAtual)
                If docSub IsNot Nothing AndAlso docSub.Occurrences IsNot Nothing Then
                    For i As Integer = 1 To docSub.Occurrences.Count
                        Dim occFilho As Occurrence = Nothing
                        Try
                            occFilho = docSub.Occurrences.Item(i)
                        Catch
                            Continue For
                        End Try
                        If occFilho Is Nothing Then Continue For

                        Dim ehSub As Boolean = False
                        Try : ehSub = occFilho.Subassembly : Catch : ehSub = False : End Try
                        If Not ehSub Then Continue For

                        Dim arqFilho As String = ""
                        Try : arqFilho = NormalizarCaminho(occFilho.OccurrenceFileName) : Catch : arqFilho = "" : End Try
                        If Not EhArquivoMontagemValido(arqFilho) Then Continue For

                        RegistrarSubmontagemRecursiva(arqFilho, nivel + 1, occFilho, mapa, visitadosRecursao, onProgresso)
                    Next
                End If
            End If
        Catch
        End Try
    End Sub

    Private Shared Function ObterSubOccurrences(noAtual As Object) As SubOccurrences
        Try
            If TypeOf noAtual Is Occurrence Then
                Return DirectCast(noAtual, Occurrence).SubOccurrences
            ElseIf TypeOf noAtual Is SubOccurrence Then
                Return DirectCast(noAtual, SubOccurrence).SubOccurrences
            End If
        Catch
        End Try
        Return Nothing
    End Function

    Private Shared Function ObterDocumentoSubmontagemSeCarregado(noAtual As Object) As AssemblyDocument
        Try
            If TypeOf noAtual Is Occurrence Then
                Return TryCast(DirectCast(noAtual, Occurrence).OccurrenceDocument, AssemblyDocument)
            ElseIf TypeOf noAtual Is SubOccurrence Then
                Return TryCast(DirectCast(noAtual, SubOccurrence).SubOccurrenceDocument, AssemblyDocument)
            End If
        Catch
        End Try
        Return Nothing
    End Function

    Private Shared Sub InspecionarFolhaExplodidaNoDft(seApp As SolidEdgeFramework.Application,
                                                       info As InfoConjuntoArvore,
                                                       docsJaAbertos As HashSet(Of String))
        If String.IsNullOrWhiteSpace(info.CaminhoDft) OrElse Not File.Exists(info.CaminhoDft) Then Exit Sub

        Dim draftDoc As DraftDocument = Nothing
        Dim jaEstavaAberto As Boolean = (docsJaAbertos IsNot Nothing AndAlso docsJaAbertos.Contains(info.CaminhoDft))

        Try
            draftDoc = TryCast(BuscarDocumentoAberto(seApp, info.CaminhoDft), DraftDocument)
            If draftDoc Is Nothing Then
                draftDoc = TryCast(seApp.Documents.Open(info.CaminhoDft), DraftDocument)
            Else
                jaEstavaAberto = True
            End If

            If draftDoc Is Nothing Then Exit Sub

            For Each folha As Sheet In EnumerarFolhasTrabalho(draftDoc)
                Dim nome As String = ObterNomeFolha(folha)
                If EhNomeFolhaExplodida(nome) Then
                    info.JaTemFolhaExplodida = True
                    info.FolhaExplodidaExistente = nome
                    info.StatusExecucao = "Pulado (já explodido)"
                    Exit For
                End If
            Next
        Catch ex As Exception
            info.Detalhe = "Aviso ao inspecionar .dft existente: " & ex.Message
        Finally
            If draftDoc IsNot Nothing AndAlso Not jaEstavaAberto Then
                FecharDocumentoSemSalvar(draftDoc)
            End If
        End Try
    End Sub

    Private Shared Function ColetarItensTopo(asmDoc As SolidEdgeAssembly.AssemblyDocument) As List(Of ItemComponenteTopo)
        Dim mapa As New Dictionary(Of String, ItemComponenteTopo)(StringComparer.OrdinalIgnoreCase)
        If asmDoc Is Nothing OrElse asmDoc.Occurrences Is Nothing Then Return New List(Of ItemComponenteTopo)()

        For i As Integer = 1 To asmDoc.Occurrences.Count
            Dim occ As Occurrence = Nothing
            Try : occ = asmDoc.Occurrences.Item(i) : Catch : Continue For : End Try
            If occ Is Nothing Then Continue For

            Dim visivel As Boolean = True
            Try : visivel = occ.Visible : Catch : visivel = True : End Try
            If Not visivel Then Continue For

            Dim refOnly As Boolean = False
            Try : refOnly = occ.ReferenceOnly : Catch : refOnly = False : End Try
            If refOnly Then Continue For

            Dim incBom As Boolean = True
            Try : incBom = occ.IncludeInBom : Catch : incBom = True : End Try
            If Not incBom Then Continue For

            Dim caminhoArq As String = ""
            Try : caminhoArq = NormalizarCaminho(occ.OccurrenceFileName) : Catch : caminhoArq = "" : End Try
            Dim chave As String = If(Not String.IsNullOrWhiteSpace(caminhoArq), caminhoArq, occ.Name)
            If String.IsNullOrWhiteSpace(chave) Then Continue For

            Dim nomeOcc As String = ""
            Try : nomeOcc = occ.Name : Catch : nomeOcc = "" : End Try

            Dim ehSub As Boolean = False
            Try : ehSub = occ.Subassembly : Catch : ehSub = False : End Try

            Dim item As ItemComponenteTopo = Nothing
            If Not mapa.TryGetValue(chave, item) Then
                ' Calcula o bounding box apenas na primeira ocorrência do mesmo arquivo para reduzir chamadas COM.
                Dim volume As Double = CalcularVolumeOcorrencia(occ)
                item = New ItemComponenteTopo() With {
                    .CaminhoArquivo = caminhoArq,
                    .NomeExibicao = If(Not String.IsNullOrWhiteSpace(caminhoArq), System.IO.Path.GetFileNameWithoutExtension(caminhoArq), chave),
                    .EhSubmontagem = ehSub,
                    .Quantidade = 1,
                    .VolumeEstimado = volume
                }
                If Not String.IsNullOrWhiteSpace(nomeOcc) Then item.NomesOcorrencias.Add(nomeOcc)
                mapa(chave) = item
            Else
                item.Quantidade += 1
                If Not String.IsNullOrWhiteSpace(nomeOcc) AndAlso Not item.NomesOcorrencias.Contains(nomeOcc) Then
                    item.NomesOcorrencias.Add(nomeOcc)
                End If
            End If
        Next

        Return mapa.Values.ToList()
    End Function

    Private Shared Function CalcularVolumeOcorrencia(occ As Occurrence) As Double
        Try
            Dim xMin As Double, yMin As Double, zMin As Double
            Dim xMax As Double, yMax As Double, zMax As Double
            occ.Range(xMin, yMin, zMin, xMax, yMax, zMax)
            Dim vol As Double = Math.Abs(xMax - xMin) * Math.Abs(yMax - yMin) * Math.Abs(zMax - zMin)
            If vol > 0 Then Return vol
        Catch
        End Try
        Return 0.0
    End Function

    Private Shared Function CalcularEscalaInicialEstimada(asmDoc As AssemblyDocument,
                                                          areaLargura As Double,
                                                          areaAltura As Double) As Double
        Const escalaFallback As Double = 0.1
        If asmDoc?.Occurrences Is Nothing OrElse asmDoc.Occurrences.Count = 0 Then Return escalaFallback

        Dim minX As Double = Double.MaxValue, minY As Double = Double.MaxValue, minZ As Double = Double.MaxValue
        Dim maxX As Double = Double.MinValue, maxY As Double = Double.MinValue, maxZ As Double = Double.MinValue
        Dim achou As Boolean = False

        Try
            For i As Integer = 1 To asmDoc.Occurrences.Count
                Dim occ As Occurrence = Nothing
                Try : occ = asmDoc.Occurrences.Item(i) : Catch : Continue For : End Try
                If occ Is Nothing Then Continue For
                Try
                    If Not occ.Visible OrElse occ.ReferenceOnly Then Continue For
                    Dim x1 As Double, y1 As Double, z1 As Double, x2 As Double, y2 As Double, z2 As Double
                    occ.Range(x1, y1, z1, x2, y2, z2)
                    If x1 < minX Then minX = x1
                    If y1 < minY Then minY = y1
                    If z1 < minZ Then minZ = z1
                    If x2 > maxX Then maxX = x2
                    If y2 > maxY Then maxY = y2
                    If z2 > maxZ Then maxZ = z2
                    achou = True
                Catch
                End Try
            Next
        Catch
        End Try

        If Not achou Then Return escalaFallback
        Dim dx As Double = Math.Max(0.0, maxX - minX)
        Dim dy As Double = Math.Max(0.0, maxY - minY)
        Dim dz As Double = Math.Max(0.0, maxZ - minZ)
        Dim diagonal3D As Double = Math.Sqrt(dx * dx + dy * dy + dz * dz)
        If diagonal3D <= 0.001 Then Return escalaFallback

        Dim escala As Double = (Math.Min(areaLargura, areaAltura) * 0.72) / diagonal3D
        Return Math.Max(0.005, Math.Min(1.0, escala))
    End Function

    Private Shared Sub PreencherFolhaGeralExplodida(draftDoc As DraftDocument,
                                                    folha As Sheet,
                                                    modelLink As ModelLink,
                                                    info As InfoConjuntoArvore,
                                                    nomeConfigExplodida As String,
                                                    bgNome As String,
                                                    escalaInicial As Double,
                                                    Optional onAntesPartsList As Action = Nothing)
        folha.Activate()

        Dim sheetW As Double = 0.42
        Dim sheetH As Double = 0.297
        ObterDimensoesFolha(folha, sheetW, sheetH)

        Dim areaVistaMinX As Double = 0.025
        Dim areaVistaMaxX As Double = sheetW * 0.65
        Dim areaVistaMinY As Double = 0.058
        Dim areaVistaMaxY As Double = sheetH - 0.032

        Dim xCentro As Double = (areaVistaMinX + areaVistaMaxX) / 2.0
        Dim yCentro As Double = (areaVistaMinY + areaVistaMaxY) / 2.0

        Dim configViaPropriedade As Boolean = False
        Dim vista As DrawingView = CriarVistaExplodidaNaFolha(folha, modelLink, nomeConfigExplodida, escalaInicial, xCentro, yCentro, configViaPropriedade)
        ConfigurarEstiloVista(vista, "VISTA EXPLODIDA GERAL")
        AjustarEscalaEPosicaoVista(vista, areaVistaMinX, areaVistaMinY, areaVistaMaxX, areaVistaMaxY, configViaPropriedade)

        AdicionarTituloFolha(folha, 0.02, sheetH - 0.016, $"MANUAL DE MONTAGEM — {info.NomeConjunto} (VISTA EXPLODIDA GERAL)")

        onAntesPartsList?.Invoke()
        Try
            Dim pl As PartsList = draftDoc.PartsLists.Add(vista, "", 1, 1)
            If pl IsNot Nothing Then
                Try : pl.ListType = PartsListType.igTopLevel : Catch : End Try
                Try : pl.AnchorPoint = TableAnchorPoint.igUpperRight : Catch : End Try
                Try : pl.MaximumHeightFirstPage = sheetH * 0.56 : Catch : End Try
                Try : pl.MaximumHeightAdditionalPages = sheetH * 0.72 : Catch : End Try
                Try : pl.CreateNewSheetsForTable = True : Catch : End Try
                Try : pl.MaintainSheetsWithTableSize = True : Catch : End Try
                Try
                    If Not String.IsNullOrWhiteSpace(bgNome) Then
                        pl.ShowSheetBackground = True
                        pl.FirstSheetBackgroundName = bgNome
                        pl.AdditionalSheetsBackgroundName = bgNome
                    End If
                Catch
                End Try
                Try : pl.SetOrigin(sheetW - 0.015, sheetH - 0.018) : Catch : End Try
                Try : pl.Update() : Catch : End Try
            End If
        Catch
            ' Algumas configurações ou templates customizados não aceitam todas as opções da PartsList; garante ao menos os balões.
            Try
                draftDoc.PartsLists.Add(vista, "", 1, 0)
            Catch
            End Try
        End Try
    End Sub

    Private Shared Sub PreencherFolhaEtapaExplodida(seApp As SolidEdgeFramework.Application,
                                                    draftDoc As DraftDocument,
                                                    folha As Sheet,
                                                    modelLink As ModelLink,
                                                    info As InfoConjuntoArvore,
                                                    nomeConfigExplodida As String,
                                                    etapa As EtapaManual,
                                                    todosItensTopo As List(Of ItemComponenteTopo),
                                                    escalaInicial As Double)
        folha.Activate()

        Dim sheetW As Double = 0.42
        Dim sheetH As Double = 0.297
        ObterDimensoesFolha(folha, sheetW, sheetH)

        Dim areaVistaMinX As Double = 0.025
        Dim areaVistaMaxX As Double = sheetW * 0.65
        Dim areaVistaMinY As Double = 0.058
        Dim areaVistaMaxY As Double = sheetH - 0.032

        Dim xCentro As Double = (areaVistaMinX + areaVistaMaxX) / 2.0
        Dim yCentro As Double = (areaVistaMinY + areaVistaMaxY) / 2.0

        Dim configViaPropriedade As Boolean = False
        Dim vista As DrawingView = CriarVistaExplodidaNaFolha(folha, modelLink, nomeConfigExplodida, escalaInicial, xCentro, yCentro, configViaPropriedade)
        AplicarVisibilidadeEtapa(seApp, vista, etapa, todosItensTopo)
        ConfigurarEstiloVista(vista, $"ETAPA {etapa.NumeroEtapa}/{etapa.TotalEtapas} — {etapa.Titulo.ToUpperInvariant()}")
        AjustarEscalaEPosicaoVista(vista, areaVistaMinX, areaVistaMinY, areaVistaMaxX, areaVistaMaxY, executarUpdateFinal:=True)

        AdicionarTituloFolha(folha, 0.02, sheetH - 0.016, $"MANUAL DE MONTAGEM — {info.NomeConjunto} (ETAPA {etapa.NumeroEtapa}/{etapa.TotalEtapas}: {etapa.Titulo.ToUpperInvariant()})")

        Dim sb As New StringBuilder()
        sb.AppendLine($"ETAPA {etapa.NumeroEtapa}/{etapa.TotalEtapas} — {etapa.Titulo}")
        sb.AppendLine("Itens adicionados nesta etapa:")
        For Each item In etapa.ItensDaEtapa
            Dim tipoTxt As String = If(item.EhSubmontagem, "[SUB] ", "")
            sb.AppendLine($"• {item.Quantidade}x {tipoTxt}{item.NomeExibicao}")
        Next
        If etapa.ItensAnteriores.Count > 0 Then
            sb.AppendLine("")
            sb.AppendLine($"Contexto anterior em referência: {etapa.ItensAnteriores.Count} item(ns)")
        End If

        AdicionarQuadroTexto(folha, sheetW * 0.67, sheetH - 0.035, sheetW - 0.015, 0.075, sb.ToString())
    End Sub

    Private Shared Function CriarVistaExplodidaNaFolha(folha As Sheet,
                                                       modelLink As ModelLink,
                                                       nomeConfigExplodida As String,
                                                       escalaInicial As Double,
                                                       xCentro As Double,
                                                       yCentro As Double,
                                                       ByRef configViaPropriedade As Boolean) As DrawingView
        configViaPropriedade = False
        Dim views As DrawingViews = folha.DrawingViews
        If Not String.IsNullOrWhiteSpace(nomeConfigExplodida) Then
            Try
                Return views.AddAssemblyView(modelLink,
                                             ViewOrientationConstants.igTopFrontRightView,
                                             escalaInicial,
                                             xCentro,
                                             yCentro,
                                             AssemblyDrawingViewTypeConstants.seAssemblyDesignedView,
                                             nomeConfigExplodida,
                                             False,
                                             0)
            Catch
            End Try
        End If

        Dim vista As DrawingView = views.Add(modelLink, ViewOrientationConstants.igTopFrontRightView, escalaInicial, xCentro, yCentro)
        If Not String.IsNullOrWhiteSpace(nomeConfigExplodida) Then
            Try
                vista.Configuration = nomeConfigExplodida
                configViaPropriedade = True
            Catch
            End Try
        End If
        Return vista
    End Function

    Private Shared Sub AplicarVisibilidadeEtapa(seApp As SolidEdgeFramework.Application,
                                                vista As DrawingView,
                                                etapa As EtapaManual,
                                                todosItensTopo As List(Of ItemComponenteTopo))
        If vista Is Nothing OrElse vista.ModelMembers Is Nothing Then Exit Sub

        Dim chavesTopo As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim ocorrenciasTopo As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each it In todosItensTopo
            If Not String.IsNullOrWhiteSpace(it.CaminhoArquivo) Then chavesTopo.Add(it.CaminhoArquivo)
            For Each n In it.NomesOcorrencias
                ocorrenciasTopo.Add(n)
            Next
        Next

        Dim chavesAtuais As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim ocorrenciasAtuais As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each it In etapa.ItensDaEtapa
            If Not String.IsNullOrWhiteSpace(it.CaminhoArquivo) Then chavesAtuais.Add(it.CaminhoArquivo)
            For Each n In it.NomesOcorrencias
                ocorrenciasAtuais.Add(n)
            Next
        Next

        Dim chavesAnteriores As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim ocorrenciasAnteriores As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each it In etapa.ItensAnteriores
            If Not String.IsNullOrWhiteSpace(it.CaminhoArquivo) Then chavesAnteriores.Add(it.CaminhoArquivo)
            For Each n In it.NomesOcorrencias
                ocorrenciasAnteriores.Add(n)
            Next
        Next

        Dim prevDelay As Boolean = False
        If seApp IsNot Nothing Then
            Try : prevDelay = seApp.DelayCompute : Catch : prevDelay = False : End Try
            Try : seApp.DelayCompute = True : Catch : End Try
        End If

        Try
            For Each mm As ModelMember In vista.ModelMembers
                Dim mmArq As String = ""
                Dim mmComp As String = ""
                Try : mmArq = NormalizarCaminho(mm.FileName) : Catch : mmArq = "" : End Try
                Try : mmComp = mm.ComponentName : Catch : mmComp = "" : End Try

                Dim pertenceTopo As Boolean = (Not String.IsNullOrWhiteSpace(mmArq) AndAlso chavesTopo.Contains(mmArq)) OrElse
                                              (Not String.IsNullOrWhiteSpace(mmComp) AndAlso ocorrenciasTopo.Contains(mmComp))
                If Not pertenceTopo Then Continue For

                Dim ehAtual As Boolean = (Not String.IsNullOrWhiteSpace(mmArq) AndAlso chavesAtuais.Contains(mmArq)) OrElse
                                         (Not String.IsNullOrWhiteSpace(mmComp) AndAlso ocorrenciasAtuais.Contains(mmComp))
                If ehAtual Then
                    Try : mm.DisplayPart = True : Catch : End Try
                    Try : mm.DisplayAsReference = False : Catch : End Try
                    Continue For
                End If

                Dim ehAnterior As Boolean = (Not String.IsNullOrWhiteSpace(mmArq) AndAlso chavesAnteriores.Contains(mmArq)) OrElse
                                            (Not String.IsNullOrWhiteSpace(mmComp) AndAlso ocorrenciasAnteriores.Contains(mmComp))
                If ehAnterior Then
                    Try : mm.DisplayPart = True : Catch : End Try
                    Try : mm.DisplayAsReference = True : Catch : End Try
                Else
                    Try : mm.DisplayPart = False : Catch : End Try
                End If
            Next
        Catch
        Finally
            If seApp IsNot Nothing Then
                Try : seApp.DelayCompute = prevDelay : Catch : End Try
            End If
        End Try
    End Sub

    Private Shared Sub ConfigurarEstiloVista(vista As DrawingView, legenda As String)
        If vista Is Nothing Then Exit Sub
        Try : vista.Defaults_ShowHiddenEdges = False : Catch : End Try
        Try : vista.ShowEdgesHiddenByOtherParts = False : Catch : End Try
        Try : vista.Defaults_ShowTangentEdges = False : Catch : End Try
        Try : vista.Shading = True : Catch : End Try
        Try : vista.ShadingShowVisibleEdges = True : Catch : End Try
        Try : vista.ShadingQuality = DrawingViewShadingQualityConstants.igShadingQualityLevel2 : Catch : End Try
        Try
            vista.Caption = legenda
            vista.DisplayCaption = True
        Catch
        End Try
    End Sub

    Private Shared Sub AjustarEscalaEPosicaoVista(vista As DrawingView,
                                                  areaMinX As Double,
                                                  areaMinY As Double,
                                                  areaMaxX As Double,
                                                  areaMaxY As Double,
                                                  Optional executarUpdateFinal As Boolean = False)
        If vista Is Nothing Then Exit Sub

        Try
            Dim x1 As Double, y1 As Double, x2 As Double, y2 As Double
            vista.Range(x1, y1, x2, y2)

            Dim larguraAtual As Double = Math.Abs(x2 - x1)
            Dim alturaAtual As Double = Math.Abs(y2 - y1)
            If larguraAtual <= 0.0001 OrElse alturaAtual <= 0.0001 Then
                vista.Update()
                vista.Range(x1, y1, x2, y2)
                larguraAtual = Math.Abs(x2 - x1)
                alturaAtual = Math.Abs(y2 - y1)
            End If

            Dim larguraDisp As Double = Math.Max(0.05, areaMaxX - areaMinX)
            Dim alturaDisp As Double = Math.Max(0.05, areaMaxY - areaMinY)

            If larguraAtual > 0.0001 AndAlso alturaAtual > 0.0001 Then
                Dim escalaAtual As Double = vista.ScaleFactor
                Dim fatorW As Double = (larguraDisp * 0.88) / larguraAtual
                Dim fatorH As Double = (alturaDisp * 0.88) / alturaAtual
                Dim novaEscala As Double = Math.Max(0.002, escalaAtual * Math.Min(fatorW, fatorH))
                Dim razao As Double = If(escalaAtual > 0.00001, novaEscala / escalaAtual, 1.0)
                vista.ScaleFactor = novaEscala

                Dim centroAtualX As Double = (x1 + x2) / 2.0
                Dim centroAtualY As Double = (y1 + y2) / 2.0
                Dim origX As Double, origY As Double
                vista.GetOrigin(origX, origY)

                Dim centroEscaladoX As Double = origX + (centroAtualX - origX) * razao
                Dim centroEscaladoY As Double = origY + (centroAtualY - origY) * razao
                Dim alvoX As Double = (areaMinX + areaMaxX) / 2.0
                Dim alvoY As Double = (areaMinY + areaMaxY) / 2.0

                vista.SetOrigin(origX + (alvoX - centroEscaladoX), origY + (alvoY - centroEscaladoY))
            End If

            If executarUpdateFinal Then
                vista.Update()
            End If
        Catch
        End Try
    End Sub

    Private Shared Sub AdicionarTituloFolha(folha As Sheet, x As Double, y As Double, texto As String)
        Try
            Dim tbs As TextBoxes = TryCast(folha.TextBoxes, TextBoxes)
            If tbs Is Nothing Then Exit Sub
            Dim tb As TextBox = tbs.Add(x, y, 0.0)
            If tb Is Nothing Then Exit Sub
            tb.Edit.TextSize = 0.0045
            tb.Edit.Bold = True
            tb.Edit.Characters = texto
        Catch
        End Try
    End Sub

    Private Shared Sub AdicionarQuadroTexto(folha As Sheet, x1 As Double, y1 As Double, x2 As Double, y2 As Double, texto As String)
        Try
            Dim tbs As TextBoxes = TryCast(folha.TextBoxes, TextBoxes)
            If tbs Is Nothing Then Exit Sub
            Dim tb As TextBox = tbs.AddByTwoPoints(x1, y1, 0.0, x2, y2, 0.0)
            If tb Is Nothing Then Exit Sub
            tb.Edit.TextSize = 0.0028
            tb.Edit.Characters = texto
        Catch
        End Try
    End Sub

    Private Shared Function DefinirTituloEtapa(bloco As List(Of ItemComponenteTopo),
                                               indiceEtapa As Integer,
                                               totalEtapas As Integer,
                                               medianaVolume As Double) As String
        Dim qtdSubs As Integer = bloco.Where(Function(x) x.EhSubmontagem).Count()
        Dim qtdEstruturais As Integer = bloco.Where(Function(x) Not x.EhSubmontagem AndAlso x.VolumeEstimado > medianaVolume).Count()

        If indiceEtapa = 0 AndAlso qtdEstruturais >= qtdSubs Then
            Return "Estrutura Base"
        ElseIf qtdSubs >= (bloco.Count / 2.0) Then
            Return "Subconjuntos Principais"
        ElseIf indiceEtapa = totalEtapas - 1 Then
            Return "Componentes Finais e Fixação"
        End If
        Return "Conjunto de Componentes"
    End Function

    Private Shared Function ProcurarConfiguracaoExplodidaExistente(asmDoc As AssemblyDocument) As String
        Try
            If asmDoc.Configurations Is Nothing Then Return ""
            Dim nomeFallback As String = ""
            For i As Integer = 1 To asmDoc.Configurations.Count
                Dim cfg As Configuration = Nothing
                Try : cfg = asmDoc.Configurations.Item(i) : Catch : Continue For : End Try
                If cfg Is Nothing Then Continue For

                Dim nome As String = ""
                Try : nome = cfg.Name : Catch : nome = "" : End Try
                If nome.Equals(NomeConfigPadrao, StringComparison.OrdinalIgnoreCase) Then Return nome

                Try
                    If cfg.ConfigurationType = ConfigurationTypeConstants.seConfigurationType_Explode Then
                        If String.IsNullOrWhiteSpace(nomeFallback) Then nomeFallback = nome
                    End If
                Catch
                End Try

                If String.IsNullOrWhiteSpace(nomeFallback) AndAlso RemoverAcentos(nome).ToLowerInvariant().Contains("explod") Then
                    nomeFallback = nome
                End If
            Next
            Return nomeFallback
        Catch
            Return ""
        End Try
    End Function

    Private Shared Function BuscarConfiguracaoPorNome(asmDoc As AssemblyDocument, nome As String) As Configuration
        Try
            If asmDoc?.Configurations Is Nothing Then Return Nothing
            For i As Integer = 1 To asmDoc.Configurations.Count
                Dim cfg As Configuration = asmDoc.Configurations.Item(i)
                If cfg IsNot Nothing AndAlso cfg.Name.Equals(nome, StringComparison.OrdinalIgnoreCase) Then
                    Return cfg
                End If
            Next
        Catch
        End Try
        Return Nothing
    End Function

    Private Shared Sub PausarRenderizacaoCOM(seApp As SolidEdgeFramework.Application,
                                              ByRef prevScreen As Boolean,
                                              ByRef prevInteractive As Boolean)
        prevScreen = True
        prevInteractive = True
        If seApp Is Nothing Then Exit Sub
        Try : prevScreen = seApp.ScreenUpdating : Catch : prevScreen = True : End Try
        Try : prevInteractive = seApp.Interactive : Catch : prevInteractive = True : End Try
        Try : seApp.ScreenUpdating = False : Catch : End Try
        Try : seApp.Interactive = False : Catch : End Try
    End Sub

    Private Shared Sub RestaurarRenderizacaoCOM(seApp As SolidEdgeFramework.Application,
                                                  prevScreen As Boolean,
                                                  prevInteractive As Boolean)
        If seApp Is Nothing Then Exit Sub
        Try : seApp.Interactive = prevInteractive : Catch : End Try
        Try : seApp.ScreenUpdating = prevScreen : Catch : End Try
    End Sub

    Private Shared Sub TentarRestaurarEstadoMontagem(seApp As SolidEdgeFramework.Application,
                                                      asmDoc As AssemblyDocument,
                                                      cfgAnterior As String,
                                                      entrouNoEra As Boolean)
        If entrouNoEra Then
            Try
                seApp.StartCommand(CType(CmdColapsarExplosao, SolidEdgeFramework.SolidEdgeCommandConstants))
                seApp.DoIdle()
            Catch
            End Try
        End If
        If Not String.IsNullOrWhiteSpace(cfgAnterior) Then
            Try
                Dim cfg As Configuration = BuscarConfiguracaoPorNome(asmDoc, cfgAnterior)
                If cfg IsNot Nothing Then cfg.Apply()
            Catch
            End Try
        End If
    End Sub

    Private Shared Function ObterOuAbrirMontagem(seApp As SolidEdgeFramework.Application,
                                                 caminhoAsm As String,
                                                 docsJaAbertos As HashSet(Of String),
                                                 ByRef abriuAgora As Boolean) As AssemblyDocument
        abriuAgora = False
        Dim docAberto As AssemblyDocument = TryCast(BuscarDocumentoAberto(seApp, caminhoAsm), AssemblyDocument)
        If docAberto IsNot Nothing Then Return docAberto

        abriuAgora = True
        Return TryCast(seApp.Documents.Open(caminhoAsm), AssemblyDocument)
    End Function

    Private Shared Function AbrirOuCriarDraft(seApp As SolidEdgeFramework.Application,
                                              caminhoDft As String,
                                              temDftExistente As Boolean,
                                              docsJaAbertos As HashSet(Of String),
                                              ByRef abriuAgora As Boolean,
                                              ByRef eraNovo As Boolean) As DraftDocument
        abriuAgora = False
        eraNovo = False

        If temDftExistente AndAlso File.Exists(caminhoDft) Then
            Dim docAberto As DraftDocument = TryCast(BuscarDocumentoAberto(seApp, caminhoDft), DraftDocument)
            If docAberto IsNot Nothing Then Return docAberto

            abriuAgora = True
            Return TryCast(seApp.Documents.Open(caminhoDft), DraftDocument)
        End If

        eraNovo = True
        abriuAgora = True
        Return TryCast(seApp.Documents.Add("SolidEdge.DraftDocument"), DraftDocument)
    End Function

    Private Shared Function BuscarDocumentoAberto(seApp As SolidEdgeFramework.Application, caminho As String) As Object
        Try
            If seApp?.Documents Is Nothing OrElse String.IsNullOrWhiteSpace(caminho) Then Return Nothing
            Dim alvo As String = NormalizarCaminho(caminho)
            For i As Integer = 1 To seApp.Documents.Count
                Dim doc As Object = Nothing
                Try : doc = seApp.Documents.Item(i) : Catch : Continue For : End Try
                If doc Is Nothing Then Continue For
                Dim fn As String = ""
                Try : fn = NormalizarCaminho(CStr(CallByName(doc, "FullName", CallType.Get))) : Catch : fn = "" : End Try
                If Not String.IsNullOrWhiteSpace(fn) AndAlso fn.Equals(alvo, StringComparison.OrdinalIgnoreCase) Then
                    Return doc
                End If
            Next
        Catch
        End Try
        Return Nothing
    End Function

    Private Shared Function ObterOuAdicionarModelLink(draftDoc As DraftDocument, caminhoAsm As String) As ModelLink
        Dim alvo As String = NormalizarCaminho(caminhoAsm)
        Try
            If draftDoc.ModelLinks IsNot Nothing Then
                For i As Integer = 1 To draftDoc.ModelLinks.Count
                    Dim ml As ModelLink = draftDoc.ModelLinks.Item(i)
                    If ml IsNot Nothing AndAlso NormalizarCaminho(ml.FileName).Equals(alvo, StringComparison.OrdinalIgnoreCase) Then
                        Return ml
                    End If
                Next
            End If
        Catch
        End Try
        Return draftDoc.ModelLinks.Add(caminhoAsm)
    End Function

    Private Shared Function EnumerarFolhasTrabalho(draftDoc As DraftDocument) As List(Of Sheet)
        Dim lista As New List(Of Sheet)()
        If draftDoc Is Nothing Then Return lista

        Try
            If draftDoc.Sections IsNot Nothing AndAlso draftDoc.Sections.WorkingSection IsNot Nothing Then
                Dim ws As Section = draftDoc.Sections.WorkingSection
                For i As Integer = 1 To ws.Sheets.Count
                    lista.Add(ws.Sheets.Item(i))
                Next
                Return lista
            End If
        Catch
        End Try

        Try
            For i As Integer = 1 To draftDoc.Sheets.Count
                Dim s As Sheet = draftDoc.Sheets.Item(i)
                If s IsNot Nothing AndAlso s.SectionType = SheetSectionTypeConstants.igWorkingSection Then
                    lista.Add(s)
                End If
            Next
        Catch
        End Try

        Return lista
    End Function

    Private Shared Function ContarFolhasTrabalho(draftDoc As DraftDocument) As Integer
        Return EnumerarFolhasTrabalho(draftDoc).Count
    End Function

    Private Shared Function ObterNomesFolhasTrabalho(draftDoc As DraftDocument) As HashSet(Of String)
        Dim nomes As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each s In EnumerarFolhasTrabalho(draftDoc)
            Dim n As String = ObterNomeFolha(s)
            If Not String.IsNullOrWhiteSpace(n) Then nomes.Add(n)
        Next
        Return nomes
    End Function

    Private Shared Function ObterPrimeiraFolhaTrabalho(draftDoc As DraftDocument) As Sheet
        Dim folhas As List(Of Sheet) = EnumerarFolhasTrabalho(draftDoc)
        Return If(folhas.Count > 0, folhas(0), Nothing)
    End Function

    Private Shared Function ObterFolhaFundoReferencia(draftDoc As DraftDocument) As Sheet
        Try
            Dim folhas As List(Of Sheet) = EnumerarFolhasTrabalho(draftDoc)
            For i As Integer = folhas.Count - 1 To 0 Step -1
                Try
                    If folhas(i).Background IsNot Nothing Then Return folhas(i).Background
                Catch
                End Try
            Next
        Catch
        End Try

        Try
            If draftDoc.Sections IsNot Nothing AndAlso draftDoc.Sections.BackgroundSection IsNot Nothing Then
                Dim bgSec As Section = draftDoc.Sections.BackgroundSection
                If bgSec.Sheets.Count > 0 Then Return bgSec.Sheets.Item(1)
            End If
        Catch
        End Try

        Return Nothing
    End Function

    Private Shared Function CriarNovaFolhaTrabalho(draftDoc As DraftDocument,
                                                   nomeFolha As String,
                                                   bgReferencia As Sheet) As Sheet
        Dim nomeSecaoTrabalho As Object = Type.Missing
        Try
            If draftDoc.Sections IsNot Nothing AndAlso draftDoc.Sections.WorkingSection IsNot Nothing Then
                nomeSecaoTrabalho = draftDoc.Sections.WorkingSection.Name
            End If
        Catch
        End Try

        Dim nova As Sheet = draftDoc.Sheets.Add(nomeFolha, nomeSecaoTrabalho)
        If bgReferencia IsNot Nothing Then
            Try
                nova.Background = bgReferencia
                nova.BackgroundVisible = True
            Catch
            End Try
        End If
        Return nova
    End Function

    Private Shared Sub ObterDimensoesFolha(folha As Sheet, ByRef largura As Double, ByRef altura As Double)
        largura = 0.42
        altura = 0.297
        If folha Is Nothing Then Exit Sub
        Try
            If folha.SheetSetup IsNot Nothing Then
                If folha.SheetSetup.SheetWidth > 0.05 Then largura = folha.SheetSetup.SheetWidth
                If folha.SheetSetup.SheetHeight > 0.05 Then altura = folha.SheetSetup.SheetHeight
            End If
        Catch
        End Try
    End Sub

    Private Shared Function ObterNomeFolha(folha As Sheet) As String
        If folha Is Nothing Then Return ""
        Try
            Return If(folha.Name, "").Trim()
        Catch
            Return ""
        End Try
    End Function

    Private Shared Function ExportarDraftAbertoParaPdf(seApp As SolidEdgeFramework.Application,
                                                       draftDoc As DraftDocument,
                                                       nomeConjunto As String,
                                                       caminhoPdfDestino As String,
                                                       ByRef erroDetalhe As String) As Boolean
        erroDetalhe = ""
        If draftDoc Is Nothing OrElse String.IsNullOrWhiteSpace(caminhoPdfDestino) Then
            erroDetalhe = "Documento ou caminho de destino inválido para PDF."
            Return False
        End If

        Try
            Dim pastaPdf As String = System.IO.Path.GetDirectoryName(caminhoPdfDestino)
            If Not String.IsNullOrWhiteSpace(pastaPdf) AndAlso Not Directory.Exists(pastaPdf) Then
                Directory.CreateDirectory(pastaPdf)
            End If

            Try
                If File.Exists(caminhoPdfDestino) Then File.Delete(caminhoPdfDestino)
            Catch
            End Try

            Try : seApp.SetGlobalParameter(172, 1) : Catch : End Try
            draftDoc.SaveAs(caminhoPdfDestino)

            If MacroLeituraArquivoAtivo.AguardarArquivoNaoVazio(seApp, caminhoPdfDestino) Then
                Try
                    MacroLeituraArquivoAtivo.SalvarAssocicaoPDFAPI(nomeConjunto, caminhoPdfDestino)
                Catch
                End Try
                Return True
            End If

            erroDetalhe = "O arquivo PDF não foi gravado em disco após SaveAs."
            Return False
        Catch ex As Exception
            erroDetalhe = ex.Message
            Return False
        End Try
    End Function

    Private Shared Sub FecharDocumentoSemSalvar(doc As Object)
        If doc Is Nothing Then Exit Sub
        Try
            DirectCast(doc, SolidEdgeDocument).Close(False)
        Catch
            Try
                CallByName(doc, "Close", CallType.Method, False)
            Catch
            End Try
        End Try
    End Sub

    Private Shared Function CriarInfoConjunto(caminhoAsm As String, nivel As Integer) As InfoConjuntoArvore
        Dim dft As String = System.IO.Path.ChangeExtension(caminhoAsm, ".dft")
        Return New InfoConjuntoArvore() With {
            .CaminhoAsm = caminhoAsm,
            .NomeConjunto = System.IO.Path.GetFileNameWithoutExtension(caminhoAsm),
            .Nivel = nivel,
            .CaminhoDft = dft,
            .QuantidadeOcorrenciasNaArvore = 1,
            .TemDftExistente = File.Exists(dft)
        }
    End Function

    Private Shared Function EhArquivoMontagemValido(caminho As String) As Boolean
        If String.IsNullOrWhiteSpace(caminho) Then Return False
        If Not System.IO.Path.GetExtension(caminho).Equals(".asm", StringComparison.OrdinalIgnoreCase) Then Return False
        Return File.Exists(caminho)
    End Function

    Private Shared Function NormalizarCaminho(caminho As String) As String
        If String.IsNullOrWhiteSpace(caminho) Then Return ""
        Try
            Return System.IO.Path.GetFullPath(caminho.Trim())
        Catch
            Return caminho.Trim()
        End Try
    End Function

    Private Shared Function RemoverAcentos(texto As String) As String
        If String.IsNullOrEmpty(texto) Then Return ""
        Dim formD As String = texto.Normalize(NormalizationForm.FormD)
        Dim sb As New StringBuilder(formD.Length)
        For Each ch In formD
            If CharUnicodeInfo.GetUnicodeCategory(ch) <> UnicodeCategory.NonSpacingMark Then
                sb.Append(ch)
            End If
        Next
        Return sb.ToString().Normalize(NormalizationForm.FormC)
    End Function

    Private Shared Sub Reportar(onProgresso As Action(Of String), msg As String)
        If onProgresso IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(msg) Then
            onProgresso(msg)
        End If
    End Sub

End Class
