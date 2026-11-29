<h1 align="center">Rumo à Formatura</h1>

<p align="center">
  <img src="docs/img/banner.png" alt="Rumo à Formatura: Hálisson e Luana enfrentando AEDs I e o TCC no campus" width="100%">
</p>

<h3 align="center">⏰ 15 minutos. 🗺️ 4 fases. 🎓 1 diploma.<br>Você consegue se formar antes que o tempo acabe?</h3>

<p align="center">
  <a href="https://halissonpiov.github.io/jogo-unity-3d/" target="_blank" rel="noopener noreferrer">
    <img src="docs/img/botao-jogar.png" alt="Jogar agora no navegador, grátis" width="360">
  </a>
</p>

<p align="center">
  <b>Sem instalar nada:</b> clique no botão e jogue direto no navegador.<br>
  <a href="#-como-jogar">Como jogar</a> ·
  <a href="#-elenco">Elenco</a> ·
  <a href="#-para-desenvolvedores">Rodar na Unity</a>
</p>

---

## 🎓 O semestre está acabando...

As **matérias ganharam vida**. AEDs, Cálculo, FTC, Eletromagnetismo e companhia viraram folhas de papel furiosas e tomaram os blocos do ICEA. Você é **Hálisson** ou **Luana**, estudante de Computação, e tem uma única missão: **chegar à formatura antes que o relógio zere**.

Atravesse o campus a pulos e livradas, derrote os **chefes de cada etapa**, sobreviva a um evento que ninguém esperava e encare o temido **TCC** na cantina, diante de uma **banca examinadora** que não perdoa. No fim, o auditório e o diploma esperam por você. 🎉

<p align="center">
  <img src="docs/img/gameplay.gif" alt="Animação: o estudante corre, derrota AEDs I com um livro e rebola com o APROVADO!" width="720">
</p>

## ✨ Por que você vai querer jogar

- 🧑‍🎓 **Você é o personagem.** Os heróis são os próprios autores, em pixel art de corpo inteiro feita a partir das fotos deles.
- 📚 **Vilões que você conhece bem.** Cada inimigo é uma matéria da grade, e cada etapa termina com um chefe: AEDs II, Compiladores, Fundamentos Teóricos da Computação... e o TCC.
- ⏱️ **Corrida contra o tempo.** São 15 minutos para o curso inteiro. Zerou o relógio? *"GAME OVER: o tempo acabou antes da formatura!"*
- 🐱 **Gatinhos de combate.** Junte 10 pontos "+1 PT" e solte gatinhos que arranham tudo pela frente.
- 😇 **A bênção da Adilg.** A professora anjo aparece a cada minuto e dobra sua velocidade e seu dano.
- 🧃 **Máquina de suco.** Tropical, uva branca ou água: escolha seu sabor para recuperar vida.
- 🐔 **Modo covarde.** Perdeu? Recomece só da fase onde parou... mas o jogo não vai deixar você esquecer disso.
- 💃 **Rebolado da vitória** a cada matéria aprovada.
- 🌅 **Visual caprichado:** fotos reais do campus ao fundo em paralaxe, luzes, sombras, partículas e uma abertura em letreiro, estilo cinema espacial.

## 🦸 Elenco

<p align="center">
  <img src="docs/img/herois.png" alt="Heróis: Hálisson, Luana, Adilg, o diretor e os gatinhos" width="100%">
</p>
<p align="center">
  <img src="docs/img/viloes.png" alt="Vilões: AEDs I, Cálculo I, FTC, AEDs II, Compiladores, Fundamentos Teóricos da Computação e TCC" width="100%">
</p>

---

## 🎮 Como jogar

**Objetivo:** derrote 15 matérias em cada fase, vença o chefe no fim do cenário e chegue à formatura antes que os **15 minutos** acabem.

| Tecla | Ação |
|---|---|
| **A / D** ou **← →** | Mover |
| **Espaço** ou **W** | Pular (segure para ir mais alto). Aperte de novo no ar para o **pulo duplo** |
| **S** ou **↓** | **Agachar**: os tiros passam por cima |
| **J** | Golpe com livro |
| **K** | Atirar livros |
| **L** | Especial: gatinhos (com 10 pontos) |
| **E** | Usar a máquina de suco |
| **ESC** ou **P** | Pausar (no navegador, use **P**) |
| **Enter / R / M** | Começar · Reiniciar · Menu |
| **C** | No Game Over: recomeçar só desta fase (modo covarde) |
| **1 / 2** | Escolher o personagem no menu |
| **H / T** | Menu: como jogar · rever a história |
| **Espaço** (segurar) · **Enter / Esc** | Abertura: acelerar o letreiro · pular |

### 💡 Dicas

- Dá para **pular por cima dos chefes** sem tomar dano: só a parte de baixo do corpo deles machuca.
- Caixas, muros e objetos **bloqueiam tiros**, os seus e os dos inimigos. Use-os como escudo.
- Os pontos "+1 PT" ficam em cima das plataformas e dos objetos. Explore!
- Quando a Adilg aparecer, aproveite os 10 segundos de bônus para limpar a tela.
- No desafio final... mantenha o ritmo. 😉

### 🗺️ A jornada

| Etapa | Onde | Chefe |
|---|---|---|
| Fase 1 | Frente do ICEA, **Bloco E** | AEDs II |
| Fase 2 | Atrás do prédio, **Bloco D** | Compiladores |
| Evento especial | ??? | Ninguém sai ileso da suspensão... |
| Fase 3 | Laboratório, **Bloco H** | Fundamentos Teóricos da Computação |
| Fase final | Cantina, diante da banca | **TCC** |
| Formatura | Auditório | O diploma é seu! 🎓 |

---

## 🛠 Para desenvolvedores

<details>
<summary><b>Requisitos da atividade (Computação Gráfica, opção 02)</b></summary>

| Requisito | Como foi atendido |
|---|---|
| Obstáculos são componentes curriculares | Inimigos de papel com os nomes AEDs I, Cálculo I, FTC, Eletromagnetismo, PAA, Discreta e Eletrônica; chefes AEDs II, Compiladores, Fundamentos Teóricos da Computação e TCC |
| Limite de tempo com Game Over | Relógio regressivo global de 15 min (configurável). Se ele zerar, aparece "GAME OVER — O TEMPO ACABOU ANTES DA FORMATURA!" |
| Personagem é uma imagem pixelizada do autor | As fotos em `characters/originals/` viraram personagens de corpo inteiro em pixel art: o rosto é pixelizado da foto e o corpo (roupas com as cores da foto) é animado por um esqueleto simples |

**Integrantes:** Hálisson Piovezana e Luana Ferreira

</details>

### Requisitos para executar

- **Unity 2022.3 LTS** (recomendado). Unity 6 também é compatível.
- Nenhum pacote extra: só o uGUI e os módulos nativos (`Packages/manifest.json`).
- Opcional, apenas para regenerar a arte e os sons: Python 3 com Pillow e numpy.

### Instalando a Unity no Linux (Ubuntu/Debian)

1. Adicione o repositório oficial do Unity Hub e instale-o:

   ```bash
   wget -qO - https://hub.unity3d.com/linux/keys/public | gpg --dearmor | sudo tee /usr/share/keyrings/Unity_Technologies_ApS.gpg > /dev/null
   sudo sh -c 'echo "deb [signed-by=/usr/share/keyrings/Unity_Technologies_ApS.gpg] https://hub.unity3d.com/linux/repos/deb stable main" > /etc/apt/sources.list.d/unityhub.list'
   sudo apt update
   sudo apt install unityhub
   ```

2. Abra o **Unity Hub**, entre com uma conta Unity e ative a licença gratuita **Personal** (Preferences → Licenses → Add).
3. Em **Installs → Install Editor**, escolha a versão **2022.3 LTS** mais recente (a aba *Official releases* mostra as LTS). Nos módulos, o padrão basta: *Linux Build Support (Mono)* já vem incluído.
4. Espaço necessário: cerca de 10 GB para o editor e mais ~1 GB para a pasta `Library/` do projeto, criada na primeira abertura.

### Como abrir na Unity

1. No **Unity Hub**, clique em **Add → Add project from disk** e selecione esta pasta (a que contém `Assets/` e `ProjectSettings/`).
2. Se o Hub pedir uma versão, escolha uma 2022.3.x instalada (ou Unity 6) e confirme a conversão.
3. Espere a primeira importação terminar (os sprites são importados com filtro *Point* automaticamente).
4. Abra a cena **`Assets/Scenes/Main.unity`** e aperte **Play**.
   - Na verdade, o jogo funciona em qualquer cena: se não houver um `GameManager`, o `GameBootstrap` cria um automaticamente.
5. Para gerar um executável, use **File → Build Settings → Build** ou o menu **Rumo à Formatura → Gerar build Linux**. A cena `Main` já está na lista.
   - Também dá para gerar pelo terminal, com o editor fechado:

     ```bash
     ~/Unity/Hub/Editor/2022.3.50f1/Editor/Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildLinux -buildPath Build/RumoAFormatura.x86_64
     ```

### Publicar no GitHub Pages (jogar no navegador)

1. Instale o módulo **WebGL Build Support** (Unity Hub → Installs → engrenagem da 2022.3.50f1 → Add modules).
   - **No Linux, instale também o ffmpeg** (`sudo apt install ffmpeg`). A Unity usa o ffmpeg para converter os sons para o formato da web (AAC); sem ele, o jogo no navegador fica **sem som**. Se a Unity já estava aberta, clique com o botão direito em `Assets/Resources/Audio` → **Reimport** depois de instalar.
2. Na Unity, use o menu **Rumo à Formatura → Gerar build WebGL (GitHub Pages)**. A build sai em `Build/WebGL`, já sem compressão, como o GitHub Pages exige.
3. Publique no branch `gh-pages`:

   ```bash
   tools/publicar_github_pages.sh
   ```

   Com `--build`, o script gera a build antes de publicar (a Unity precisa estar fechada).
4. Só na primeira vez: no GitHub, abra **Settings → Pages**, escolha **Deploy from a branch**, branch `gh-pages`, pasta `/ (root)`, e salve.
5. O jogo fica em `https://halissonpiov.github.io/jogo-unity-3d/`. Para atualizar depois, repita os passos 2 e 3.

No navegador, a pausa é na tecla **P** (o ESC sai da tela cheia) e o botão **SAIR** não aparece.

### Configurações no Inspector

Selecione o objeto **Game** na cena `Main` para ajustar o componente `GameManager`:

| Campo | Padrão | Descrição |
|---|---|---|
| `Time Limit Seconds` | 900 | Tempo total da partida (15 min) |
| `Timer Runs During Cutscenes` | desligado | Se o relógio corre durante as cenas não interativas |
| `Player Max Health` | 10 | Vida (cada coração = 2 pontos) |
| `Points To Unlock Special` | 10 | Pontos para liberar os gatinhos |
| `Enemies Per Stage` | 15 | Inimigos por fase antes do chefe |
| `Start Stage` | 1 | Fase inicial (1–4), útil para testar as fases finais |
| `Adilg Interval` / `Buff Duration` | 60 / 10 | Aparição da Adilg e duração do bônus |
| `Coward Min Time Seconds` | 180 | Tempo mínimo no relógio ao recomeçar da fase pelo modo covarde |

### Estrutura

```
Assets/
  Scenes/Main.unity          cena principal (objeto Game + GameManager)
  Scripts/                   código C# organizado por responsabilidade
  Editor/                    importador de pixel art e builds (Linux / WebGL)
  Resources/Backgrounds/     fotos dos cenários (geradas a partir de img/)
  Resources/Sprites/         pixel art gerada (personagens, inimigos, itens, UI)
  Resources/Audio/           efeitos e músicas sintetizados (WAV)
  Resources/Shaders/         shader aditivo das luzes
characters/originals/, img/  fotos originais fornecidas
tools/generate_assets.py     gerador dos sprites e sons
tools/characters.py          personagens de corpo inteiro a partir das fotos
tools/readme_art.py          artes de divulgação deste README (docs/img/)
tools/publicar_github_pages.sh  publica a build WebGL no GitHub Pages
apresentacao.md              roteiro para a apresentação
docs/contexto-e-arquitetura.md  documentação técnica para desenvolvedores
```

Para regenerar as artes do jogo e do README:

```bash
python3 tools/generate_assets.py && python3 tools/readme_art.py
```

### Créditos dos recursos

- Fotos dos personagens e dos cenários: fornecidas pelos autores (`characters/originals/` e `img/`).
- Personagens: `tools/characters.py` (rosto pixelizado da foto + corpo animado).
- Inimigos, chefes, itens, objetos de cenário, interface, sons e músicas: gerados proceduralmente por `tools/generate_assets.py`. São originais e não usam recursos de terceiros.
- Fonte da interface: fonte padrão embutida na Unity (LegacyRuntime/Arial).
