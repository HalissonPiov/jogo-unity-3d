# Rumo à Formatura — roteiro de apresentação

Trabalho de Computação Gráfica, opção 02: aplicação gráfica interativa 2D na Unity.

## 1. Objetivo e funcionamento

Um jogo de plataforma e ação 2D que representa a jornada acadêmica até a formatura.
O jogador escolhe um dos dois personagens (feitos a partir dos retratos pixelizados dos autores), percorre o campus enfrentando matérias em forma de folhas de papel, derrota um chefe por fase, vence o **TCC** numa batalha final e numa **batalha de dança**, e recebe o diploma no auditório.

Tudo isso precisa acontecer em **15 minutos**. Se o relógio zerar, aparece **"GAME OVER — O TEMPO ACABOU ANTES DA FORMATURA!"**. Também se perde quando a vida chega a zero.

## 1.1 Abertura e menu

- **Abertura em letreiro:** ao abrir o jogo, uma frase azul ("Há muito tempo, num campus nem tão distante assim...."), depois o logotipo que se afasta encolhendo e o texto amarelo subindo em perspectiva sobre um campo de estrelas. Ele conta o contexto (o ICEA tomado pelas matérias) e quem você é (Hálisson ou Luana, estudante de Computação). **Segurar Espaço acelera** o texto, e **Enter/Esc pula**. O letreiro é um Canvas em *World Space* inclinado 62° e visto por uma câmera em **perspectiva** criada só para a abertura, por isso o texto encolhe com a distância.
- **Menu:** capa (`capa.png`) desfocada ao fundo, com zoom lento. Logotipo, cartões dos personagens (nome, foto pixelizada, selo "SELECIONADO"), botão principal **JOGAR** e os botões **COMO JOGAR**, **HISTÓRIA** e **SAIR**, cada um com a tecla de atalho em destaque.
- **Visual da interface:** painéis de "vidro" escuro com cantos arredondados (9-slice), moldura fina dourada, brilho no topo e sombra; botões que crescem ao passar o mouse.
- **Pausa e Game Over:** o jogo aparece **desfocado** ao fundo. A câmera é renderizada numa textura, reduzida várias vezes com filtro bilinear e ampliada de volta.

## 2. Principais mecânicas

- **Movimento:** andar, pular com pulo variável (segurar o botão pula mais alto) e "coyote time" (uma pequena tolerância para pular logo depois de sair da borda).
- **Movimento:** andar, pulo com altura variável, **pulo duplo** (para passar por cima de investidas e alcançar plataformas altas) e **agachar** (o colisor do personagem encolhe para quase metade; os inimigos miram na altura do peito, então os tiros passam por cima).
- **Chefes e objetos:** dá para **pular por cima dos chefes** sem tomar dano (só a parte de baixo do corpo machuca). Tiros, seus e dos inimigos, **param em blocos e objetos sólidos**: não dá para atirar através de caixas e paredes.
- **Combate:** golpe corpo a corpo com um livro (J), arremesso de livros (K) e o especial dos **gatinhos** (L). Os gatinhos são arremessados, caem e correm arranhando os inimigos.
- **Pontos:** selos verdes **"+1 PT"** (pontos nas matérias) espalhados pelas fases, muitos em cima das plataformas e dos objetos (nunca dentro deles). Inimigos também podem soltar pontos. Com **10 pontos**, os gatinhos são desbloqueados (com intervalo de 8 s entre usos).
- **Vida:** 5 corações (10 pontos de vida), invencibilidade temporária e empurrão ao receber dano.
- **Máquinas de suco:** com opções visuais Tropical, Uva Branca e Água. Recuperam 2 corações e têm 3 usos (luzes no painel indicam quantos restam).
- **Adilg:** a cada 1 minuto de jogo, um anjo desce do céu com o balão "Siga em frente". Encontrá-la dá **10 s** de velocidade ×1,5 e dano ×2, com aura de brilhos.
- **Relógio global:** não reinicia entre fases, para na pausa e nas cenas não interativas, e é encerrado na vitória.

## 3. Organização das fases

| Etapa | Fundo | Conteúdo |
|---|---|---|
| Fase 1 — Frente | `frente.png` | 15 inimigos (AEDs I, Cálculo I, Discreta) → chefe **AEDs II** |
| Fase 2 — Trás | `trás.png` | 15 inimigos (FTC, PAA, Eletromagnetismo, Discreta) → chefe **Compiladores** |
| Evento especial | `suspensao.png` → `retorno.png` | Personagem flutuando com "Me da prejuízo pra ver..." (5 s), viatura policial o leva embora e o fundo muda suavemente para `retorno.png` (5 s) |
| Fase 3 — Laboratório | `laboratorio.png` | 15 inimigos (Eletrônica, Eletromagnetismo, Cálculo I, AEDs I, PAA) → chefe **Fundamentos Teóricos da Computação** |
| Fase final — TCC | `cantina.png` | Chefe **TCC** (mais vida, ataques mais fortes, novos padrões) assistido por uma **banca examinadora**, depois ressurreição e **batalha de dança** com 12 setas (surpresa: não é mencionada na abertura) |
| Formatura | `auditorio.png` | O diretor entrega o diploma, fogos de artifício, "PARABÉNS! VOCÊ CHEGOU À FORMATURA!" e opção de reiniciar |

Logo no início de cada fase há uma placa do ICEA com o bloco: **Bloco E** (frente), **Bloco D** (trás) e **Bloco H** (laboratório).

Cada fase de exploração tem de 96 a 120 unidades de comprimento (cerca de 3× a largura da foto). A foto fica ao fundo em **paralaxe** e desliza bem mais devagar que o cenário. Ela aparece **inteira** (nada é cortado): o arquivo de fundo é mais largo que 16:9, com a foto completa no centro e as laterais completadas pelo espelho desfocado das bordas da própria foto. Assim não há bordas pretas nem imagem esticada. Por cima dela há chão em mosaico e trechos variados de acordo com o lugar: plataformas flutuantes em degraus, escadas de blocos, muros com degrau de apoio, objetos sólidos (jardineiras, caçambas, bancadas de laboratório, racks de servidores), torres de caixotes, bancos e mesas com computador, além de decoração (árvores, postes, placa do DCC, alambrado, canos, quadro branco, cartazes...).

Os inimigos caem do céu conforme o jogador avança e patrulham o trecho de chão livre entre os obstáculos. Depois dos 15, o jogador segue até a **arena** no fim da fase: a câmera se afasta para enquadrá-la, uma parede fecha a saída e começa a luta contra o chefe.

**Modo covarde:** no Game Over, além de reiniciar do zero, há a opção **"SÓ ESTA FASE, COVARDE (C)"**. Ela recomeça da fase em que o jogador perdeu, com os pontos que ele tinha ao entrar nela, vida cheia e pelo menos 3 minutos no relógio. Em troca, o jogo provoca: aparece o banner "MODO COVARDE", o HUD mostra "COVARDE xN" e a tela de vitória registra quantas vezes ele amarelou.

## 4. Personagens e inimigos

- **Jogadores 1 e 2:** personagens de corpo inteiro feitos a partir das fotos em `characters/originals/`. A cabeça (cabelo, rosto e barba) é recortada da foto por um contorno, reduzida para cerca de 22 a 25 px e quantizada em 14 cores. O corpo é desenhado por um esqueleto (ombro, cotovelo, mão, quadril, joelho e pé) com ângulos por pose, com as roupas da foto: jaqueta bege sobre camiseta preta e jeans (jogador 1), gola alta bordô e cabelo cacheado comprido (jogador 2). Animações: parado (respirando), correndo (4 quadros), pulo, queda, golpe com livro, arremesso, dano, agachado, dança, **rebolado** (4 quadros, ao completar cada fase: joelhos dobrados, mãos nos joelhos e o quadril indo de um lado a outro) e formatura (com capelo).
- **Adilg:** foto `professora.jpg`, com túnica branca, asas que batem e auréola.
- **Personagem do evento especial:** foto `louco.jpg` (só aparece para falar no balão e ser levado pela polícia), de jaqueta esportiva preta.
- **Inimigos comuns:** folhas de caderno com o nome da matéria na faixa colorida, olhos bravos e perninhas. Quando viram para a esquerda, usam uma versão espelhada em que o texto continua legível. Há três comportamentos simples:
  - *Andarilho* (AEDs I, PAA, Eletrônica): patrulha, persegue e dá uma investida.
  - *Saltador* (FTC, Discreta): pula na direção do jogador.
  - *Atirador* (Cálculo I, Eletromagnetismo): mantém distância e atira integrais ou raios.
- **Chefes intermediários:** pilhas de folhas maiores, com nota "0.0" em vermelho. Padrões: andar, investida, leque de projéteis, salto com onda de choque e chuva de provas. Abaixo de 50% de vida ficam "furiosos" (mais rápidos e com mais projéteis).
- **Banca examinadora:** o diretor (`diretor.jpg`) e a professora (`professora.jpg`, aqui sem a fantasia de anjo, com o colete jeans da foto) sentados atrás de uma mesa com toalha "BANCA EXAMINADORA", papéis, garrafinhas de água e notebook. Ficam ao fundo da cantina anotando, comemoram a cada golpe acertado no TCC e vibram na aprovação.
- **TCC:** um volume encadernado azul com espiral e olhos vermelhos. Também invoca matérias. Ao morrer, ressuscita como fantasma roxo para a dança.
- **Quem entrega o diploma:** o diretor do ICEA, feito a partir da foto `diretor.jpg`, corpulento e de óculos, com a camiseta listrada bordô da foto e uma faixa dourada de formatura.

## 5. Principais scripts

| Script | Responsabilidade |
|---|---|
| `GameManager` | Estados (menu, jogando, pausa, cena, game over, vitória), configurações, pontuação e reinício |
| `TimerManager` | Contador regressivo global |
| `StageManager` | Monta os cenários e conduz a progressão das fases |
| `CameraController` | Câmera ortográfica: acompanhar o jogador ou enquadrar uma área no modo *cover* (sem bordas), além do tremor de tela |
| `ParallaxBackground` | Foto de fundo que sempre cobre a tela (escala uniforme) e desliza em paralaxe pela fase |
| `PlayerController` / `PlayerCombat` / `PlayerHealth` | Movimento, ataques e bônus, vida |
| `EnemyBase` / `EnemyController` / `BossController` | Inimigos, chefes e TCC |
| `Projectile` / `CatAttack` | Projéteis e gatinhos |
| `Collectible` / `JuiceMachine` | Pontos e cura |
| `AdilgManager` / `AdilgAngel` | Aparição periódica e bônus |
| `SuspensionEvent` / `DanceBattle` / `GraduationScene` | Evento especial, minijogo rítmico e encerramento |
| `UIManager` | Toda a interface (HUD, menus, banners, fade) |
| `SpriteAnimator` / `FX` | Animação quadro a quadro e efeitos de partículas |

## 6. Conceitos de Computação Gráfica utilizados

- **Projeção ortográfica:** a câmera não tem perspectiva. O `orthographicSize` define meia altura visível em unidades do mundo, e a largura vem da razão de aspecto da tela (`largura = altura × aspect`). Para enquadrar uma área sem bordas pretas (modo *cover*), usamos `size = min(altura/2, largura/(2·aspect))`: a visão fica sempre dentro da área e o excesso é cortado, em vez de sobrar faixa vazia.
- **Sistemas de coordenadas e transformações:** cada objeto tem posição, rotação e escala (`Transform`). Os fundos são **escalados** para 18 unidades de altura mantendo a proporção. Inimigos derrotados giram e encolhem (rotação + escala). O jogador derrotado gira 90°.
- **Pixels por unidade e pivô:** todos os sprites usam 48 px por unidade. Personagens têm o pivô nos pés, então `transform.position` é o ponto de apoio no chão.
- **Filtragem de texturas:** o pixel art usa filtro *Point* (vizinho mais próximo), sem *mipmaps* e sem compressão, para preservar os pixels nítidos ao ampliar. As fotos dos fundos usam filtro *Bilinear*, para preservar a aparência original.
- **Canal alfa e composição:** PNGs com transparência. A ordem de desenho é feita por `sortingOrder` (fundo → plataformas → itens → inimigos → jogador → projéteis → efeitos → balões). O *crossfade* do evento especial interpola o alfa de dois sprites sobrepostos, e o *fade* entre fases interpola o alfa de uma imagem preta na interface.
- **Interpolação:** a câmera segue o alvo com interpolação exponencial (`1 - e^(-k·dt)`), independente da taxa de quadros. Há interpolação linear (lerp) para zoom, cores e trajetórias, e *smoothstep* no crossfade. O salto do chefe é uma parábola `4h·t(1−t)`.
- **Animação quadro a quadro (flipbook):** troca de sprites a uma taxa fixa (`SpriteAnimator`). O espelhamento horizontal (`flipX`) reaproveita os quadros para os dois sentidos.
- **Sistemas de partículas:** `ParticleSystem` configurado por código para impactos, papel rasgado, cura, brilhos da Adilg e fogos de artifício. Usa emissão em rajada, velocidade e tamanho aleatórios, gravidade e cor que desvanece com o tempo de vida.
- **Detecção de colisão:** `Rigidbody2D` e `BoxCollider2D` (caixas alinhadas aos eixos, AABB) para o jogador, o chão e as paredes. Plataformas de passagem por baixo usam `PlatformEffector2D`. Golpes, projéteis e contatos usam consultas de sobreposição (`OverlapBox`, `OverlapCircle`) e interseção de *bounds*.
- **Arte procedural:** sprites desenhados por código (formas geométricas rasterizadas, contorno gerado por dilatação da máscara alfa, redução de paleta por *median cut*) e sons sintetizados por ondas quadradas, triangulares, dente de serra e ruído.

## 6.1 Remasterização gráfica (iluminação e sombras)

Tudo segue um padrão único, para que nenhum elemento destoe dos demais:

- **Mesma luz para todo o pixel art:** um único passe de iluminação, vindo de cima, é aplicado a personagens, inimigos, chefes, itens e objetos de cenário. Ele inclui um gradiente vertical, realce quente na borda de cima, sombra na borda de baixo, laterais levemente escurecidas (volume) e **contorno seletivo** (o contorno escuro pega um pouco da cor vizinha). A luz é simétrica na horizontal, então o personagem fica igual virado para os dois lados, e o gradiente usa a altura do quadro inteiro, então não pisca entre os quadros de animação.
- **Texturas novas:** blocos de calçada, tijolos e concreto com chanfro (luz em cima/esquerda, sombra embaixo/direita), grama em três tons, asfalto com rachaduras, piso vinílico e xadrez vitrificado, metal escovado, e oclusão pontilhada escurecendo o chão para baixo.
- **Fundo realçado:** as fotos recebem contraste automático suave, cor um pouco mais viva e nitidez leve. Uma neblina de profundidade só na parte de baixo da tela separa a foto da jogabilidade sem apagá-la.
- **Iluminação em tempo real:** sprites com mistura **aditiva** (shader próprio `Rumo/SpriteAdditive`) para raios de sol/luz de teto que balançam devagar, brilho e cone de luz dos postes, telas de computador, LEDs dos servidores, bancadas, máquina de suco e o brilho pulsante dos pontos.
- **Sombras:** sombra de contato suave sob jogador, inimigos e chefes, que encolhe e clareia com a altura do pulo e acompanha plataformas e caixas. Objetos, blocos e máquinas têm sombra no chão, e plataformas flutuantes projetam uma sombra fraca no piso.
- **Atmosfera:** partículas no ar por cenário (pólen na frente, poeira atrás e no laboratório, faíscas douradas na formatura), **vinheta** suave nas bordas da tela e sombra projetada nos painéis da interface.

## 7. Sprites, animações, câmera e colisões (resumo técnico)

- **Sprites:** PNGs em `Assets/Resources/Sprites`, importados como *Sprite* pelo `.meta` e pelo `PixelArtImporter`.
- **Animações:** o jogador tem os estados parado, correndo, pulo, queda, ataque, arremesso, dano, dança e formatura. Inimigos andam, atacam, recebem dano e são derrotados (papel amassando). Chefes ficam parados, atacam, recebem dano, são derrotados e o TCC ainda tem fantasma e dança. Há também asas da Adilg, giroflex e rodas da viatura, brilho dos selos de ponto e corrida e arranhão dos gatinhos.
- **Câmera e fundo:** a câmera acompanha o jogador com antecipação na direção do olhar, limitada à área da fase. A foto de fundo usa escala uniforme `s = max(visão_h/foto_h, visão_w/foto_w)`, o que nunca deixa borda e nunca estica a imagem. Como o arquivo é mais largo que a tela (foto inteira + laterais desfocadas), a sobra horizontal é usada para a paralaxe: a posição da foto é `câmera + (0,5 − progresso) × (largura_foto − largura_visão)`, onde progresso vai de 0 a 1 ao longo da fase. No chefe, a câmera faz zoom out para enquadrar a arena. Treme em impactos.
- **Colisões:** chão em mosaico com colisor, paredes nas pontas, blocos e objetos sólidos (`BoxCollider2D`) e plataformas de mão única (`PlatformEffector2D`). O jogador usa `Rigidbody2D` dinâmico. Inimigos usam `Rigidbody2D` cinemático com *trigger*, então não empurram o jogador, mas causam dano ao encostar.

## 8. Recursos visuais e sonoros

- Interface pixelizada: corações, ícone de gatinho e cadeado, relógio piscando no último minuto, barra de vida do chefe, banners animados e logotipo em fonte pixel própria.
- Balões de fala em pixel art ("SIGA EM FRENTE", "ME DA PREJUÍZO PRA VER...", "PARABÉNS, FORMANDO(A)!").
- Efeitos: partículas de impacto, papel picado, cura verde, brilhos dourados, aura do bônus, onda de choque, arranhões e fogos de artifício.
- Sons: passos, pulo, golpe, disparo, dano, derrota de inimigo, moeda, cura, aparição da Adilg, miado e arranhão, rugido e golpe do chefe, acerto e erro na dança, sirene, fogos, vitória e game over. Há músicas próprias para menu, fase, chefe, dança e formatura, todas sintetizadas pelo gerador.
