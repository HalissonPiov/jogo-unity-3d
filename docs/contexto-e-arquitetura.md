# Contexto e arquitetura

Documentação técnica de **Rumo à Formatura** para quem for manter ou estender o jogo.

## Contexto

Jogo 2D de obstáculos feito para a disciplina de Computação Gráfica (opção 02 do trabalho Unity).
Requisitos obrigatórios: obstáculos são componentes curriculares, há um limite de tempo com Game Over ("O TEMPO ACABOU ANTES DA FORMATURA!") e o personagem é um retrato pixelizado do autor.
O escopo é intencionalmente pequeno: mecânicas simples, sem IA complexa e com pouca configuração manual no Editor.

## Tecnologias

- Unity 2022.3 LTS (compatível com Unity 6), projeto 2D, C#.
- Componentes nativos: `SpriteRenderer`, `Rigidbody2D`, `BoxCollider2D`, `PlatformEffector2D`, `ParticleSystem`, `AudioSource`, `Camera` ortográfica, `Canvas` com uGUI (`Text`, `Image`, `Button`), `TextMesh`.
- Entrada: `Input` clássico. Se o projeto estiver configurado só com o novo Input System, o `GameInput` usa `Keyboard.current` automaticamente.
- Python 3 (Pillow + numpy) apenas para gerar os assets (`tools/generate_assets.py`).

## Decisão principal: o jogo é montado por código

A cena `Assets/Scenes/Main.unity` contém só um objeto **Game** com o componente `GameManager`.
Todo o resto é criado em tempo de execução: câmera, interface, cenários, jogador, inimigos e efeitos. Os sprites e sons são carregados de `Resources/`.

Por que essa abordagem:
- Não há prefabs nem cenas complexas para quebrar referências.
- O projeto abre e roda sem configuração no Inspector.
- Toda a lógica fica legível em C#.

O `GameBootstrap` (`RuntimeInitializeOnLoadMethod` + `SceneManager.sceneLoaded`) cria o `GameManager` caso ele não exista. Assim o Play funciona até numa cena vazia.

Pelo mesmo motivo:
- **Animações** usam o `SpriteAnimator` (flipbook por código) em vez de `AnimatorController`.
- **Colisões de combate** usam consultas de sobreposição em vez de camadas e tags personalizadas, que exigiriam editar o `TagManager`.

## Organização dos arquivos

```
Assets/
  Editor/PixelArtImporter.cs     AssetPostprocessor: Sprite, Point, sem compressão, 48 PPU, pivôs
  Resources/
    Backgrounds/*.png            fotos dos cenários (filtro Bilinear, 100 PPU)
    Sprites/<categoria>/*.png    pixel art (Player, Enemies, Bosses, NPC, Cats, Items, Projectiles, FX, UI)
    Audio/*.wav                  efeitos e músicas
  Scenes/Main.unity
  Scripts/
    Core/     GameManager, GameBootstrap, TimerManager, AudioManager, Art, GameInput, PhysicsUtil, SolidGround
    Player/   PlayerController, PlayerCombat, PlayerHealth
    Combat/   Projectile, CatAttack
    Enemies/  EnemyBase, EnemyController, BossController (+ BossDef)
    Stage/    StageManager (+ StageDef), CameraController, Collectible, JuiceMachine
    Events/   AdilgManager, AdilgAngel, SuspensionEvent, DanceBattle, GraduationScene
    UI/       UIManager
    FX/       SpriteAnimator, FX, FloatAway
tools/generate_assets.py         gera sprites, .meta e sons
```

Convenções:
- `Art.Get("Categoria/nome")` carrega `Resources/Sprites/Categoria/nome.png`.
- `Art.Frames("Categoria/prefixo", n)` carrega `prefixo0` a `prefixo(n-1)`.
- `Art.Clip("nome")` carrega um som.
- A ordem de desenho fica centralizada na classe `Layers` (`Art.cs`).

## Funcionamento dos principais scripts

### GameManager
Singleton (`GameManager.I`) que cria os gerenciadores no `Awake`.

- **Estados** (`GameState`): `Menu`, `Playing`, `Cutscene`, `Paused`, `GameOver`, `Victory`.
- **Pausa:** `Pause()` e `Resume()` usam `Time.timeScale = 0`.
- **Fim de jogo:** `GameOver(timeUp)` interrompe o `StageManager` e mostra a tela. `Victory()` encerra o relógio.
- **Modo covarde (recomeçar da fase):**
  - `StageManager` chama `SaveCheckpoint(fase)` no início de cada fase (1 a 4), guardando pontos, matérias derrotadas e o relógio;
  - no Game Over, `RestartFromStage()` (botão ou tecla C) copia o checkpoint para o campo estático `cowardResume` e recarrega a cena;
  - em `Start()`, a partida volta a partir dele, com o relógio em `max(tempo salvo, cowardMinTimeSeconds)`, e incrementa `CowardCount`;
  - `CowardTaunt` mostra o banner "MODO COVARDE", o HUD exibe "COVARDE xN" (`UI.SetCoward`) e a vitória registra a contagem;
  - `Restart()` e `BackToMenu()` zeram tudo.
- **Cenas não interativas:** `SetCutscene(bool)` marca os trechos em que o jogador não joga.
- **Reinício:** `Restart()` guarda o personagem escolhido num campo estático e recarrega a cena, pulando o menu. `BackToMenu()` recarrega a cena e volta ao menu.
- **Pontos:** `AddPoint()` avisa quando o especial é desbloqueado.

### TimerManager
Decrementa `Remaining` apenas quando `State == Playing`, ou também em `Cutscene` se `timerRunsDuringCutscenes` estiver ligado. Como depende de `Time.deltaTime`, para sozinho na pausa. Ao zerar, chama `GameOver(true)`.

### StageManager
- `RunGame` é uma corrotina com a sequência: Fase 1 → Fase 2 → `SuspensionEvent` → Fase 3 → `PlayFinal` → `GraduationScene`.
- `PlayStage(i)` segue estes passos:
  1. Fade para preto e montagem do cenário (`BuildStage`).
  2. Câmera em modo *Follow* e fade de volta.
  3. Loop de exploração (`UpdateSpawning`) até `StageKills == enemiesPerStage`.
  4. Espera o jogador entrar na arena (`ArenaRect`, os últimos 22 m da fase) e `LockArena()` cria uma parede atrás dele (`MinX = ArenaRect.xMin`).
  5. `BossFight`: câmera enquadra a arena (`ShowRect`, modo *cover*).
  6. `StageClear`: fogos e destruição do chefe.
- `BuildStage` coloca os elementos do cenário:
  - comprimento da fase em `StageDef.length` (96, 108 e 120; a final tem só a arena de 22);
  - foto em `ParallaxBackground` com `travel = LevelRect` (sem folga extra: a largura sobressalente vem do próprio arquivo de fundo);
  - chão em `GroundY = 0` desenhado com `SpriteRenderer` em modo *Tiled* (`<tema>_top` + `<tema>_fill`) e paredes nas pontas;
  - `GenerateLevel` percorre a fase com `System.Random(seed)` (layout fixo por fase), alternando trechos: `ChunkFloating`, `ChunkStairs`, `ChunkWall`, `ChunkSolidProp`, `ChunkLowPlatforms` e `ChunkTower`, com espaços livres de 4,5 a 7,5 m entre eles. Alturas respeitam o pulo (≈2,9): degraus de +1 a +1,9, muros de no máximo 2,4;
  - o `Theme` de cada fase escolhe os sprites de chão, parede, plataforma, móvel baixo, objetos sólidos e decoração;
  - `PropSurface` diz se um objeto é sólido ou plataforma de mão única e onde fica a superfície (pixels abaixo do topo do sprite);
  - pontos ("+1 PT") sobre as plataformas, duas máquinas de suco e decoração (`Decorate`) em camadas `DecorFar`/`DecorNear`.
- **Pontos fora dos objetos:** durante a montagem (`building`), `SpawnPoint` só guarda as posições; ao final, `FlushPendingPoints` resolve todas, depois que todos os objetos (inclusive caixotes empilhados depois) já existem, e descarta pontos que acabaram no mesmo lugar.
- **Detalhe:** blocos, objetos e plataformas registram a área do sprite em `occupied`. `SpawnPoint` passa por `FreePointPosition`, que sobe o ponto para cima de qualquer área que ele tocaria (inclusive pontos soltos por inimigos).
- **Chão livre:** cada obstáculo sólido apoiado no chão é registrado em `solids`. `FreeZone(x)` devolve o trecho livre que contém x e `NearestFree` procura o trecho livre mais próximo com largura mínima.
- **Surgimento dos inimigos:** no máximo 4 vivos ao mesmo tempo. Um inimigo aparece quando o jogador chega a menos de 11 unidades da sua posição. Ele cai num trecho livre e `EnemyController.SetBounds` o limita a esse trecho (não atravessa os obstáculos).
- `Halt()` interrompe tudo (Game Over).

### CameraController
- `Follow(alvo, limites, tamanho)` segue o jogador com antecipação na direção do olhar, limitada à foto.
- `ShowRect(retângulo)` enquadra no modo *cover*: `size = min(h/2, w/(2·aspect))`. A visão fica dentro do retângulo, então uma foto que o ocupa cobre a tela sem bordas. O tamanho é recalculado a cada quadro (a janela pode mudar).
- `CoverView(retângulo)` devolve a parte visível; as cenas (suspensão, formatura) posicionam os personagens por ela.

### ParallaxBackground
- Roda depois da câmera (`[DefaultExecutionOrder(100)]`).
- Escala uniforme `s = max(visão_h/foto_h, visão_w/foto_w) × overscan`, ou seja, nunca estica nem deixa borda.
- Posição `câmera + (0,5 − progresso) × (tamanho_foto − tamanho_visão)` nos dois eixos; progresso vai de 0 a 1 conforme a câmera atravessa `travel`. A foto anda devagar e chega à borda exatamente no fim da fase.
- `Shake(dur, amp)` faz o tremor de tela.
- `ViewRect()` devolve a área visível no momento.

### Jogador
- `PlayerController`:
  - `Rigidbody2D` dinâmico (gravidade 3,2, sem atrito) com velocidade horizontal definida a cada `FixedUpdate`;
  - pulo com *buffer* e *coyote time*;
  - detecção de chão com `OverlapBoxAll` sob os pés, aceitando só colisores com o componente `SolidGround`;
  - escolha da animação conforme o estado.
- `PlayerCombat`:
  - J: hitbox `OverlapBoxAll` à frente;
  - K: `Projectile` (livro);
  - L: três `CatAttack`;
  - também guarda o bônus da Adilg (`DamageMultiplier` e `SpeedMultiplier`).
- `PlayerController.SetCelebrating`: o personagem rebola (`shake0..3`, 9 quadros/s) enquanto estiver no chão. É ligado em `StageClear` e na aprovação do TCC, e desligado em `Teleport`.
- `BancaExaminadora` (`Events/`): sprite `NPC/banca0/1` (anotando) e `NPC/banca_cheer` (comemorando), colocado por `BuildFinalArena`. `BossFight` chama `Cheer()` quando o HP do TCC cai.
- `Projectile`: antes de testar acertos, verifica se tocou um `SolidGround` que não seja o piso nem plataforma de mão única; se tocou, o tiro some.
- `EnemyBase.contactHeightFraction`: só a parte de baixo do corpo causa dano de contato (chefes: 55%, TCC: 45%), para o jogador poder pular por cima.
- `PlayerController`: pulo duplo (`airJumps`, só com um novo aperto no ar, para não gastar o buffer de pouso) e agachar (`CrouchHeld`: colisor de 1,55 → 0,8 de altura; os inimigos miram em `AimPoint`, a 1,35 do chão).
- `PlayerHealth`: dano com 1 s de invencibilidade (piscando), empurrão, cura e derrota (chama Game Over).

### Inimigos
- `EnemyBase`:
  - vida, piscar vermelho, número de dano flutuante e evento `Died`;
  - dano de contato por `Bounds.Intersects` com o jogador;
  - corpo `Rigidbody2D` cinemático com `BoxCollider2D` *trigger*.
- `EnemyController`:
  - entra caindo do céu;
  - comportamentos *Walker*, *Hopper* e *Shooter* (máquinas de estado simples);
  - catálogo em `GetEnemyType(key)`;
  - ao morrer, solta um ponto com 25% de chance.
- `BossController`:
  - corrotina `Brain` que sorteia padrões (`walk`, `dash`, `jump`, `shoot`, `rain`, `summon`) evitando repetir o anterior;
  - entra na fase 2 com 50% da vida;
  - `Wait()` respeita pausa e Game Over;
  - `Crumble()` faz a destruição, `ReviveAsGhost()` e `Dance()` servem ao TCC.

### Combate
- `Projectile`: move-se por código e verifica acertos com `OverlapCircleAll`.
  - `fromPlayer = true` atinge `EnemyBase`; caso contrário, atinge `PlayerHealth`.
  - É destruído ao tocar o chão ou ao fim do tempo de vida.
- `CatAttack`:
  - arco balístico até o chão, depois corrida para frente;
  - arranha (dano) a cada 0,2 s, no máximo 4 vezes por gatinho.

### Eventos
- `AdilgManager` acumula tempo de jogo efetivo e, a cada `adilgInterval`, cria uma `AdilgAngel` perto do jogador. Ela desce com brilho, mostra o balão, concede o bônus ao contato ou vai embora depois de 10 s.
- `SuspensionEvent`:
  1. fundo `suspensao`;
  2. personagem flutuando com o balão por 5 s;
  3. viatura com sirene chega, recolhe o personagem e sai;
  4. crossfade de alfa para `retorno` e 5 s de espera.
- `DanceBattle`:
  - 12 notas com tempos fixos que sobem até os alvos (`travelTime` 1,6 s);
  - janelas de acerto: ±0,09 s (PERFEITO) e ±0,2 s (BOM);
  - mínimo de 9 acertos; se não alcançar, repete a sequência.
- `GraduationScene`: atores próprios (não o jogador físico), entrega do diploma, fogos em loop e painel de vitória.

### UIManager
Cria o `Canvas` (Screen Space Overlay, referência 1920×1080) e o `EventSystem`, com o módulo de entrada correto para cada sistema de input.

- **Telas:** menu (escolha de personagem e controles), HUD, barra do chefe, banners, aviso de interação (`SetPrompt` / `ClearPrompt`, com dono), pausa, Game Over, vitória e o `Fade()`.
- **Fábricas estáticas:** `MakePanel`, `MakeText`, `MakeImage` e `MakeButton`, reutilizadas pela `DanceBattle`.

## Recursos gráficos e sonoros

- **Pixel art:** 48 px por unidade. Pivô nos pés para Player, Enemies, Bosses, NPC, `Items/juice*` e objetos de `Props/`; pivô central para mosaicos (`*_top`, `*_fill`, `wall_*`, `ledge`), plataformas (`plat_*`) e o restante. A regra está em `Art.UsesBottomPivot`, usada também pelo `PixelArtImporter`.
  - Os `.meta` são gerados pelo script Python.
  - O `PixelArtImporter` reaplica as regras sempre que uma textura é importada, o que protege contra `.meta` apagados.
- **Fundos:** gerados a partir de `img/` com nomes ASCII (`trás.png` → `tras.png`), filtro Bilinear e tamanho máximo 4096. `extend_background` garante a proporção mínima de 16:9 × 1,15 (≈2,04): a foto inteira fica no centro, na altura total (no máximo 1440 px), e as laterais recebem o espelho das bordas, desfocado e escurecido, com transição suave. Por isso, em telas 16:9 a foto nunca é cortada nem esticada. Converter para SVG não resolveria: o corte vem da diferença de proporção entre foto e tela, não do formato, e a Unity não importa SVG sem o pacote Vector Graphics.
- **Sons:** WAV mono 22 kHz, importados com as configurações padrão. As músicas tocam em loop no `AudioManager`.
- **Regerar tudo:** `python3 tools/generate_assets.py`. O script sobrescreve os PNG, WAV e `.meta` em `Assets/Resources`.

### Texto legível nos sprites virados
- `save_readable` grava cada sprite com texto (inimigos, chefes, TCC) e uma versão `_m`: a arte sem texto espelhada, com os pixels do texto original colados na posição espelhada (`readable_mirror`).
- `SpriteAnimator.SetFacingLeft` troca para a versão `_m` (via `Art.MirrorOf`) em vez de usar `flipX`; sem versão `_m`, usa `flipX`.

### Fontes da arte
- Personagens (`tools/characters.py`):
  - a cabeça é recortada da foto em `characters/originals/<nome>.jpg` por um polígono em `HEADS` (coordenadas na foto reduzida para 600 px de altura);
  - ela é reduzida para 22 a 28 px de largura, com cor e contraste ajustados, quantizada em 14 cores e com a máscara erodida em 1 px para tirar a franja do fundo da foto;
  - o corpo é um esqueleto 2D: coxa, canela, braço e antebraço são segmentos com espessura, cujos ângulos vêm de `POSES` (ombro/cotovelo e quadril/joelho, para o lado da frente e o de trás, mais `bob` e `lean`);
  - roupas e proporções vêm de `Spec`: camisa, jaqueta, calça, sapato, beca, `girth` (corpulência), `tall` e `chin` (quanto o cabelo comprido desce pelos ombros);
  - o lado de trás é desenhado mais escuro, para dar profundidade, e o contorno de 1 px é gerado pela dilatação do alfa;
  - `professor.jpg` é quem entrega o diploma (`NPC/dean*`); `louco.jpg` é o personagem do evento da polícia; `professora.jpg` é a Adilg.
- Objetos de cenário (`gen_tiles`, `gen_props`): mosaicos de chão por tema, paredes (tijolo, concreto, metal), plataformas e objetos desenhados por retângulos, com sombreamento e contorno.
- Textos nos sprites: fonte pixel 3×5 própria, com acentos (`draw_text` no gerador).

## Abertura, menu e interface

- **`IntroCrawl`** (`Events/`): o estado `GameState.Intro` bloqueia as teclas do menu. Cria uma câmera em perspectiva (`depth` 50, x = 5000, longe do cenário), estrelas (`Soft/stars`), uma camada de UI própria (`sortingOrder` 300) com degradê preto no alto e a dica de teclas, e o letreiro: Canvas *World Space* inclinado 62° que anda ao longo do próprio `up`. Segurar Espaço/↓/S multiplica a velocidade por 5 (com suavização); Enter/Esc chamam `Skip()`. Só roda na primeira abertura (`introSeen`) ou pelo botão/tecla **T** do menu.
- **`UIManager`:**
  - `AddBorder(go, accent)` aplica o estilo padrão: `Round()` (9-slice de `Soft/ui_panel`, via `Art.Sliced`), filho "Brilho" (`Soft/ui_sheen`), filho "Moldura" (`Soft/ui_frame`) e `Shadow`;
  - `MakeButton(..., hotkey, primary)` cria o botão com a etiqueta da tecla e o componente `UIButtonFx` (escala ao passar o mouse/clicar, moldura dourada);
  - `UIKenBurns` dá o zoom lento da capa; `UIFloat` faz a flutuação do logotipo;
  - o painel "Como jogar" (`ShowHelp`) abre pelo menu ou pela pausa (tecla **H**).
- **Desfoque da pausa/Game Over:** `CaptureBlur()` renderiza a `Camera.main` numa RenderTexture com metade da resolução, reduz 3 vezes com `Graphics.Blit` (bilinear), amplia 2 vezes e mostra numa `RawImage` atrás dos painéis. A interface (overlay) não entra na captura.
- **Capa:** `gen_menu_art()` gera `Backgrounds/capa_blur.png` (foto inteira, laterais completadas, ampliada para 1920 px e com desfoque gaussiano), os sprites arredondados da UI e o campo de estrelas.

## Iluminação e sombras (remasterização)

- **Gerador:** `relight()` é aplicado em `save()` para as pastas de `LIT_PREFIXES` (Player, NPC, Enemies, Bosses, Items, Cats, Props, Projectiles). Os mosaicos (`*_top`, `*_fill`, `wall_*`, `ledge`, `fence`) ficam de fora porque têm chanfro desenhado à mão. A luz vem de cima e é simétrica na horizontal (funciona com `flipX` e com as versões `_m`), e o gradiente é medido na altura do quadro, para não variar entre poses.
- **Texturas suaves:** `gen_soft()` gera `Sprites/Soft/` (shadow, glow, ray, haze, vignette, mote) com filtro Bilinear. O `PixelArtImporter` e o `Art` tratam essa pasta à parte.
- **Fotos:** `enhance_photo()` (autocontraste 0,6%, cor ×1,14, contraste ×1,05, *unsharp mask*) roda antes de `extend_background()`.
- **Shader:** `Assets/Resources/Shaders/SpriteAdditive.shader` (`Blend SrcAlpha One`). Ele fica em `Resources/` para entrar no build. `Art.AdditiveMaterial` carrega o shader e, se ele não existir, devolve null (as luzes caem para a mistura normal).
- **`Lighting.cs`:**
  - `BlobShadow`: sombra de contato. Faz *raycast* para baixo até um `SolidGround` que não seja o próprio colisor. Fica atrás dos objetos quando está no piso (`SolidGround.isFloor`) e sobre eles quando está em caixas ou plataformas. `OnFloor(y)` serve para as cenas sem colisores.
  - `Glow`: luz radial aditiva com pulso/tremulação.
  - `Atmosphere`: presa à câmera (`DefaultExecutionOrder(110)`), com neblina de profundidade, raios de luz e partículas. Os valores de cada cenário ficam em `Build(key)`.
- **`StageManager`:** `ContactShadow` (sombras estáticas), `AddPropLights` (luzes por tipo de objeto), `SpawnJuice` (máquina + brilho), `Atmosphere.Create(theme)`.
- **Ordem de desenho:** fundo (−100) → neblina (−90) → raios (−80) → decoração distante (−60) e suas luzes → decoração próxima (−30) → partículas (−25) → chão (−20) → sombras no piso (−19) → objetos/plataformas (−10) → sombras sobre eles e luzes de objetos (−9/−8) → itens, personagens, efeitos.

## Ferramentas de desenvolvimento

- `BuildScript.BuildLinux` gera o executável por linha de comando:

  ```bash
  Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildLinux -buildPath Build/RumoAFormatura.x86_64
  ```

- `DevCapture`: com `-autoshot <pasta>`, o executável passa pelo menu e pelas fases salvando capturas e fecha sozinho. Sem esse argumento ele não faz nada.

## Como adicionar coisas

### Nova matéria (inimigo)
1. No gerador, acrescente `("chave", "NOME", (r, g, b))` em `COURSES` e rode o script. Isso cria `Enemies/chave_walk0`, `walk1`, `attack` e `hurt`.
2. Em `EnemyController.GetEnemyType`, adicione um `case "chave"` com o comportamento, a velocidade, a vida e o projétil.
3. Coloque a chave na lista `enemies` de alguma `StageDef` (`StageManager.BuildStages`).

### Nova fase
1. Copie a imagem para `Assets/Resources/Backgrounds/nome.png`. O `PixelArtImporter` configura a importação.
2. Em `StageManager.BuildStages`, adicione uma `StageDef` com `title`, `background`, `enemies` e um `BossDef`.
3. Ajuste `RunGame` para incluir a fase na sequência (o laço atual cobre os índices 0–2, e a final é o índice 3).

### Novo chefe ou padrão de ataque
- Crie os sprites `prefixo_idle0`, `idle1`, `attack` e `hurt` e preencha um `BossDef`.
- Para um padrão novo, escreva uma corrotina em `BossController` (use `Wait()` e verifique `Running` nos loops), adicione um `case` em `Brain` e coloque o nome em `BossDef.patterns`.

### Novo efeito ou som
- Partículas: `FX.Burst`, `FX.Sparkle`, `FX.Firework` ou `FX.Aura`.
- Textos flutuantes: `FX.FloatText`.
- Sons: coloque um `.wav` em `Resources/Audio` e chame `GameManager.I.Audio.Play("nome")`.

### Ajustes de balanceamento
- Inspector do `GameManager`: tempo, vida, inimigos por fase, pontos para o especial, Adilg e fase inicial.
- Campos públicos de `PlayerController` e `PlayerCombat`: velocidade, pulo, dano e recargas.
- `BossDef`: vida, velocidade e dano dos chefes.

## Limitações conhecidas

- Não existe sistema de salvamento: a partida reinicia do zero.
- O ritmo da batalha de dança segue tempos fixos e não é sincronizado com a amostra de áudio.
- A interface usa a fonte embutida da Unity. Só os textos desenhados nos sprites usam a fonte pixel própria.
