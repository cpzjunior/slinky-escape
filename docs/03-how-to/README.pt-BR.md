| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 3. Receitas

Guias passo a passo para as mudanças mais comuns, com os arquivos que cada uma toca. Os
comentários no código continuam em inglês, como o resto do projeto.

## Adicionar uma tela (cena)

1. Crie `Scenes/MyScene.cs`, derivando de `Scene`.
2. Monte um `Menu` no construtor e receba a tela para onde voltar.
3. Implemente `Update` (chamando `_menu.Update(Input, Services.Audio)`) e `Draw`.
4. Abra a tela a partir de outra: `Services.Scenes.Switch(new MyScene(Services, this));`

```csharp
/// <summary>Example screen with a single button.</summary>
public sealed class MyScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    public MyScene(GameServices services, IScene back)
        : base(services)
    {
        _menu = new Menu { OnBack = () => Services.Scenes.Switch(back) }
            .Add(new ButtonItem(() => Text.Get("options.back"), () => Services.Scenes.Switch(back)));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds) => _menu.Update(Input, Services.Audio);

    /// <inheritdoc />
    public override void Draw(Renderer renderer) => _menu.Draw(renderer);
}
```

A troca acontece no começo do próximo update (`SceneManager`), então uma tela pode pedir uma
troca no meio do próprio `Update` com segurança.

## Adicionar um texto traduzido

Todos os textos ficam em **um** lugar: a tabela de `scripts/generate-texts.cs`, com os cinco
idiomas lado a lado.

1. Adicione uma linha: `("my.key", "English", "Português", "Español", "Italiano", "Deutsch"),`.
2. Rode `dotnet run scripts/generate-texts.cs` na raiz do repositório. Ele reescreve
   `src/SlinkyEscape/Content/Lang/*.json`.
3. Use o texto: `Text.Get("my.key")`, ou `Text.Format("my.key", valor)` para os marcadores
   `{0}`.
4. Rode `dotnet test`. Ele falha se faltar uma chave em algum idioma, se os marcadores forem
   diferentes entre os idiomas, se faltar uma chave montada a partir dos dados do jogo (por
   exemplo `stage.{Stage}` para uma fase nova) ou se um texto usar um caractere que as fontes
   não desenham (só o Latin-1 está incluído).

Mantenha os textos curtos: as linhas de menu têm largura fixa. Textos longos (história,
dicas) são desenhados com `Renderer.DrawWrapped`, que os quebra em linhas.

## Adicionar um idioma

1. Adicione uma coluna à tabela de `scripts/generate-texts.cs` e o código em `codes`.
2. Registre o idioma em `Localization/LanguageCatalog.cs` (`All` e, se quiser,
   `FromCulture`).
3. Se o idioma precisar de caracteres além do Latin-1, adicione uma `CharacterRegion` aos
   arquivos `.spritefont` em `Content/Fonts/` e use uma fonte que os tenha.

## Adicionar uma opção

1. Adicione a propriedade em `Settings/GameSettings.cs` e limite o valor em `Sanitize`.
2. Adicione um método em `Scenes/GameServices.cs` que altera, aplica e salva.
3. Adicione uma linha em `Scenes/OptionsScene.cs` (`ChoiceItem`, `SliderItem` ou
   `ButtonItem`).
4. Adicione o rótulo à tabela de textos e gere de novo.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261222-091718.png" alt="Opções"><br><sub>Opções</sub></td>
</tr>
</table>

## Adicionar uma fase

Uma fase é um dado em `Core/Stages/StageCatalog.cs`:

1. Adicione um valor a `StageId`, na ordem da história.
2. Adicione uma `StageDefinition`: 16 textos de 32 caracteres (o mapa), as regras
   (`EscapeRules` alterado com `with`) e as estrelas necessárias para abri-la.
3. Adicione os textos: `stage.{Id}`, `stage.{Id}.description`, `stage.{Id}.help`,
   `intro.{Id}`, `outro.{Id}`.
4. Dê cores a ela em `Rendering/StagePalettes.cs`.
5. Rode os testes e a simulação de equilíbrio (abaixo).

A legenda do mapa:

| Caractere | Piso | Observações |
|---|---|---|
| `#` | Parede | Bloqueia todos. A borda inteira precisa ser parede ou saída |
| `T` | Móvel | Bloqueia todos; aparece como móvel, árvore ou barraca, conforme a fase |
| `A` | Terrário | Bloqueia todos |
| `.` | Chão | |
| `~` | Escorregadio | A cobra não consegue virar nele; desliza reto |
| `^` | Perigo | Boca de fogão, roseira ou bueiro aberto; liga e desliga com `HazardPeriodSeconds` |
| `w` | Irrigador / água | Deixa todos lentos enquanto está molhado (`SprinklerPeriodSeconds`) |
| `=` | Rua | Cada linha com rua é uma faixa de trânsito; as faixas alternam de sentido |
| `E` | Saída | Na borda; fechada até o medidor de fome encher |
| `S` | Início da cobra | No chão; a cobra começa virada para a direita, então deixe espaço à frente |
| `O`, `D`, `C` | Dono, cachorro, agente | No chão |
| `p` | Pedestre | Anda para lá e para cá na sua linha |

`StageTests` confere todos os mapas: tamanho, borda fechada, saída na borda, tudo alcançável
a partir do início, espaço à frente da cobra. Um erro de digitação vira um teste quebrado, não
uma fase estranha.

```text
################################
#AAA........#..................#
#AAA........#..................#
#..S........#.......TTTT.......#
#...........#.......TTTT.......#
#..........................T...#
#.....TT...................T...#
#.....TT.......................E
#..............................E
#.........TTT..................#
#.........TTT.........###......#
#.....................#........#
#.......T.............#....TT..#
#.......T.....O.......#....TT..#
#..............................#
################################
```

*A sala: o terrário (`A`) no canto superior esquerdo, a cobra (`S`) ao lado, o dono (`O`)
embaixo e a porta (`E`) à direita.*

## Adicionar um perseguidor

1. Adicione um valor a `ChaserKind` em `Core/Chasers/ChaserProfile.cs`.
2. Adicione o perfil dele em `ChaserCatalog`: velocidade, raio, alcance, tempo de reação,
   antecipação, ritmo de descanso e se vigia a saída. Uma personalidade nova é uma linha
   nova, não um `if` novo.
3. Dê a ele um caractere no mapa: um valor em `Spawn` e um caso em `StageMap.Parse` e
   `ChaserCatalog.FromSpawn`.
4. Desenhe-o em `ArenaArt.DrawChasers` e adicione `escape.woke.{Kind}` e
   `result.caught.{Kind}`.

## Adicionar um item especial

1. Adicione um valor a `SpecialKind` (`Core/Pickups.cs`).
2. Aplique o efeito em `EscapeRun.ApplySpecial`; para um efeito com duração, adicione um
   cronômetro como `_shield` e atualize-o em `UpdateTimers`.
3. Desenhe-o em `ArenaArt.DrawSpecial` e adicione `special.{Kind}`, `special.{Kind}.eaten` (a
   faixa ao comer) e `special.{Kind}.help` (a linha dele na legenda da introdução da fase).
4. Cubra com um teste em `EscapeTests` (veja
   `The_pepper_makes_the_snake_faster_for_a_while`).

## Adicionar um visual

1. Adicione um valor ao enum em `Core/Shop/Cosmetics.cs` (por exemplo `Hat.Wizard`).
2. Dê um preço em `ShopCatalog`. O teste `The_whole_shop_takes_about_two_hours_of_play`
   vigia o total.
3. Desenhe-o em `Rendering/SnakeArt.cs`.
4. Adicione `item.{Category}.{Name}` à tabela de textos.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261222-091734.png" alt="Loja: olhos"><br><sub>Loja: olhos</sub></td>
<td align="center"><img src="../media/images/screenshot-20261222-091740.png" alt="Loja: chapéus"><br><sub>Loja: chapéus</sub></td>
</tr>
</table>

## Ajustar a dificuldade

Não ajuste só no feeling. Como uma fuga é C# puro, `BalanceSimulator` joga centenas de fugas
com três cobras do computador (`BotProfile.Weak`, `Medium`, `Strong`) em poucos segundos:

```csharp
var report = BalanceSimulator.Measure(StageCatalog.Get(StageId.Kitchen), BotProfile.Medium, runs: 200);
Console.WriteLine($"{report.EscapeRate:P0} escaped, {report.Caught} caught, {report.Crashed} crashed");
```

O jeito mais rápido de rodar é um teste, ou um pequeno projeto de console que referencia o
projeto do jogo. Os ajustes, do mais suave ao mais forte:

- `ChaserAimError` e `ChaserSpeedFactor` nas regras da fase;
- `FoodGoal` e `ParSeconds` (fugas mais longas são mais arriscadas);
- o próprio mapa: corredores mais largos são mais fáceis;
- os perfis dos perseguidores em `ChaserCatalog` (afetam todas as fases).

Os números atuais e as metas estão no
[capítulo 4](../04-stages-and-shop/README.pt-BR.md#equilíbrio-por-simulação). `BalanceTests`
protege o formato da curva com rodadas rápidas de 30 fugas.

## Adicionar um efeito sonoro

1. Adicione um valor a `SoundCue` em `Audio/AudioService.cs`.
2. Sintetize-o no construtor de `AudioService` com `ToneGenerator.Generate`.
3. Toque-o onde fizer sentido, normalmente num tratador de evento de `EscapeScene`:
   `Services.Audio.Play(SoundCue.MyCue);`

## Mudar a música

`Audio/Music/MenuTheme.cs` é a partitura: acordes, melodia, baixo e bateria como listas de
notas. Mude as notas, rode o jogo e escute. `MusicTests` protegem as regras de conforto
(nada acima de G5, melodia na escala pentatônica de mi menor, um loop completo de 16
compassos).

## Mudar o ícone

O ícone é desenhado no código por `scripts/make-icon.cs`. Mude as formas e rode
`dotnet run scripts/make-icon.cs` na raiz do repositório: ele reescreve
`src/SlinkyEscape/Icon.ico` (vários tamanhos, para o Windows) e `Icon.bmp` (o ícone da
janela).

## Capturar tela e vídeo

Ambos funcionam nos builds de Debug e de Release. As capturas vão para
`Pictures/Slinky Escape/` e os vídeos para `Videos/Slinky Escape/` (ou para a pasta pessoal,
onde essas pastas não existem).

- **F2** salva um PNG da tela virtual de 1280x720, sem as barras pretas, qualquer que seja o
  tamanho da janela.
- **F3** começa e termina uma gravação em MP4 (H.264, 60 fps). Um ponto vermelho piscando
  aparece na janela durante a gravação; ele não entra no vídeo.

Uma mensagem curta no rodapé da janela confirma que cada captura foi salva, ou explica uma
falha (ffmpeg não encontrado, arquivo não salvo). Como o ponto vermelho, ela é desenhada só na
janela e nunca aparece nas capturas nem nos vídeos.

A gravação precisa do [ffmpeg](https://ffmpeg.org) no `PATH` (no Windows:
`winget install Gyan.FFmpeg`, depois reabra o terminal ou a IDE). Sem ele, o F3 só mostra uma
mensagem.

Como funciona (`Rendering/FrameCapture.cs`): depois de `Renderer.EndFrame`, o quadro continua
no `RenderTarget2D` do renderer. A captura de tela chama `SaveAsPng` nele; o gravador copia o
quadro com `GetData` e escreve os pixels crus na entrada padrão de um processo `ffmpeg`, que
os codifica. Bom saber:

- O vídeo é mudo: o MonoGame não expõe o áudio mixado. Use o
  [OBS Studio](https://obsproject.com) quando um trailer precisar de som.
- Ler a GPU a cada quadro custa alguns milissegundos, e o jogo espera se o ffmpeg ficar para
  trás. Nenhum quadro é perdido, mas uma máquina lenta roda mais devagar durante a gravação.
- Fechar o jogo encerra a gravação e ainda deixa um arquivo que toca. Parar o jogo com o botão
  Stop do depurador mata o processo e pode deixar um arquivo quebrado: pare com F3 antes.

> **Nota:** os vídeos não têm som. O MonoGame não expõe a mixagem de áudio, então o gravador do jogo (F3) captura só a imagem.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261222-091716.png" alt="Menu principal"><br><sub>Menu principal</sub></td>
<td align="center"><a href="../media/videos/video-20261222-092034.mp4"><img src="../media/images/screenshot-20261222-091958.png" alt="História: fuga da sala"></a><br><sub>▶ História: fuga da sala</sub></td>
</tr>
</table>

## Gerar as versões de navegador e Android

As duas compilam os mesmos arquivos do jogo de desktop; cada projeto só acrescenta um ponto de
entrada e uma classe de plataforma. Elas não estão na solution, porque precisam de ferramentas
extras e o jogo de desktop não.

### Navegador

**Usa:** o projeto `src/SlinkyEscape.Web`, o .NET compilado para WebAssembly e uma prévia do
MonoGame, a primeira com suporte à web.

**Instale**, só uma vez (o `dotnet-serve` é um pequeno servidor web para testar):

```bash
dotnet workload restore src/SlinkyEscape.Web/SlinkyEscape.Web.csproj
dotnet tool install -g dotnet-serve
```

**Gere e teste:**

```bash
dotnet publish src/SlinkyEscape.Web -c Release -o artifacts/web
dotnet serve -d artifacts/web/wwwroot -p 8080
```

Abra `http://localhost:8080`. Abrir o `index.html` direto do disco não funciona. Para publicar,
envie o conteúdo de `artifacts/web/wwwroot` para o itch.io ou o GitHub Pages como está. Os saves
ficam no navegador do jogador.

### Android

**Usa:** o projeto `src/SlinkyEscape.Android`, o MonoGame estável, o Android SDK e um JDK. O Visual
Studio não é necessário.

**Instale**, só uma vez. O segundo comando baixa o Android SDK e o JDK para `C:\android` e aceita
as licenças do Android; os dois últimos dizem ao build onde eles estão. No Linux e no macOS, troque
as pastas e defina as duas variáveis no seu shell.

```powershell
dotnet workload install android
dotnet build src/SlinkyEscape.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:\android\sdk" "-p:JavaSdkDirectory=C:\android\jdk" -p:AcceptAndroidSDKLicenses=True
[Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\android\sdk', 'User')
[Environment]::SetEnvironmentVariable('JAVA_HOME', 'C:\android\jdk', 'User')
```

Depois, abra um novo terminal. Se você usa o Visual Studio, a carga de trabalho "Desenvolvimento de
interface do usuário de aplicativo multiplataforma do .NET" substitui este passo.

**Gere e teste**, com um celular conectado (depuração USB ligada) ou um emulador aberto:

```bash
dotnet build src/SlinkyEscape.Android -t:Run
```

Para ter um `.apk` e copiar para o celular, use `./scripts/publish.ps1 -Android`
([Publicar uma versão](#publicar-uma-versão)).

Para atender outro sistema, implemente `Platform/IGamePlatform.cs` em um projeto como esses.

## Publicar uma versão

`scripts/publish.ps1` gera os pacotes que os jogadores baixam. Ele roda no PowerShell 7.4+
(Windows, Linux ou macOS):

1. Mude a versão em **dois** lugares: `<Version>` no `SlinkyEscape.csproj` e
   `GameInfo.Version` (mostrada no menu). O script para se os dois não baterem.
2. Rode `./scripts/publish.ps1` na raiz do repositório. Ele roda os testes, publica um build
   Release autocontido por sistema (o jogador não precisa do .NET) e empacota cada um em
   `artifacts/release/<versão>/`.
3. Crie a tag `v<versão>` (por exemplo `v1.1.0`) no GitHub e anexe os pacotes na release.

O padrão são todos os sistemas desktop que o MonoGame suporta: Windows, Linux e macOS, cada um
em x64 e ARM64. Escolha menos com `-Runtimes win-x64, linux-x64`. Builds Release não têm as
teclas de debug (F9/F10). Os pacotes de Windows são `.zip`; os de Linux e macOS são `.tar.gz`,
que guarda a permissão de executar o jogo. O build de macOS não é notarizado pela Apple, então
na primeira abertura o jogador precisa autorizá-lo nos ajustes de privacidade e segurança do
sistema.

O script vem da skill e encontra sozinho o projeto, o nome e a versão. `-Web` acrescenta a
versão de navegador em `.zip` e `-Android` acrescenta um `.apk`, assinado com a chave de debug
do computador que o gera: o celular só atualiza o jogo se o `.apk` novo tiver a mesma chave.

Anterior: [2. Movimento e perseguição](../02-movement-and-chase/README.pt-BR.md) · Próximo: [4. Fases, estrelas e a loja](../04-stages-and-shop/README.pt-BR.md)
