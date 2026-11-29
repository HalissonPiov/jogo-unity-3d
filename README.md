# Rumo à Formatura

Jogo 2D de obstáculos em pixel art feito na **Unity** para o trabalho de Computação Gráfica (opção 02).
O estudante atravessa o campus enfrentando **componentes curriculares** (inimigos de papel), derrota um chefe por fase, encara o **TCC** e precisa chegar à **formatura** antes que o **tempo de 15 minutos** acabe.

**Integrantes:** Hálisson Piovezana e Luana Ferreira

## Requisitos da atividade

| Requisito (opção 02) | Como foi atendido |
|---|---|
| Obstáculos são componentes curriculares | Inimigos de papel com os nomes AEDs I, Cálculo I, FTC, Eletromagnetismo, PAA, Discreta e Eletrônica; chefes AEDs II, Compiladores, Fundamentos Teóricos da Computação e TCC |
| Limite de tempo com Game Over | Relógio regressivo global de 15 min (configurável). Se ele zerar, aparece "GAME OVER — O TEMPO ACABOU ANTES DA FORMATURA!" |
| Personagem é uma imagem pixelizada do autor | As fotos em `characters/originals/` viraram personagens de corpo inteiro em pixel art: o rosto é pixelizado da foto e o corpo (roupas com as cores da foto) é animado por um esqueleto simples |

## Requisitos para executar

- **Unity 2022.3 LTS** (recomendado). Unity 6 também é compatível.
- Nenhum pacote extra: só o uGUI e os módulos nativos (`Packages/manifest.json`).
- Opcional, apenas para regenerar a arte e os sons: Python 3 com Pillow e numpy.

## Instalando a Unity no Linux (Ubuntu/Debian)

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

## Como abrir na Unity

1. No **Unity Hub**, clique em **Add → Add project from disk** e selecione esta pasta (a que contém `Assets/` e `ProjectSettings/`).
2. Se o Hub pedir uma versão, escolha uma 2022.3.x instalada (ou Unity 6) e confirme a conversão.
3. Espere a primeira importação terminar (os sprites são importados com filtro *Point* automaticamente).
4. Abra a cena **`Assets/Scenes/Main.unity`** e aperte **Play**.
   - Na verdade, o jogo funciona em qualquer cena: se não houver um `GameManager`, o `GameBootstrap` cria um automaticamente.
5. Para gerar um executável, use **File → Build Settings → Build**. A cena `Main` já está na lista.
   - Também dá para gerar pelo terminal, com o editor fechado:

     ```bash
     ~/Unity/Hub/Editor/2022.3.50f1/Editor/Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildLinux -buildPath Build/RumoAFormatura.x86_64
     ```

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

## Controles

| Tecla | Ação |
|---|---|
| A / D (ou ← →) | Mover |
| Espaço (ou W) | Pular (segure para pular mais alto). Aperte de novo no ar para o **pulo duplo** |
| S (ou ↓) | **Agachar**: os tiros passam por cima (dá para atirar livros agachado) |
| J | Ataque corpo a corpo (livro) |
| K | Atirar livros |
| L | Especial: gatinhos (com 10 pontos) |
| E | Interagir (máquina de suco) |
| ESC (ou P) | Pausar |
| ← ↓ ↑ → (ou WASD) | Batalha de dança |
| Enter / R / M | Começar · Reiniciar · Menu (nas telas de menu, pausa, game over e vitória) |
| C | No Game Over: recomeçar só da fase em que perdeu (o jogo te chama de covarde) |
| 1 / 2 | Escolher o personagem no menu |
| H / T / Q | Menu: como jogar · rever a história · sair |
| Espaço (segurar) · Enter/Esc | Abertura: acelerar o letreiro · pular |

## Estrutura

```
Assets/
  Scenes/Main.unity          cena principal (objeto Game + GameManager)
  Scripts/                   código C# organizado por responsabilidade
  Editor/PixelArtImporter.cs importação automática dos sprites (Point, sem compressão)
  Resources/Backgrounds/     fotos dos cenários (cópias de img/)
  Resources/Sprites/         pixel art gerada (personagens, inimigos, itens, UI)
  Resources/Audio/           efeitos e músicas sintetizados (WAV)
characters/originals/, img/  fotos originais fornecidas
tools/generate_assets.py     gerador dos sprites e sons
tools/characters.py          personagens de corpo inteiro a partir das fotos
apresentacao.md              roteiro para a apresentação
docs/contexto-e-arquitetura.md  documentação técnica para desenvolvedores
```

## Créditos dos recursos

- Fotos dos personagens e dos cenários: fornecidas pelos autores (`characters/originals/` e `img/`).
- Personagens: `tools/characters.py` (rosto pixelizado da foto + corpo animado).
- Inimigos, chefes, itens, objetos de cenário, interface, sons e músicas: gerados proceduralmente por `tools/generate_assets.py`. São originais e não usam recursos de terceiros.
- Fonte da interface: fonte padrão embutida na Unity (LegacyRuntime/Arial).
