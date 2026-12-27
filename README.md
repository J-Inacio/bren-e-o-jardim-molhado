# Bren e o Jardim Molhado

Jogo de plataforma 2D em pixel art, feito em Unity 6.3 LTS e C#.

Bren, uma menina de capa de chuva, só quer chegar em casa. No caminho há algo que segue os passos dela.

![Bren fugindo do vilão no pântano](docs/gifs/perseguicao.gif)

## Baixar e jogar

### [⬇ Baixar o jogo para Windows (.zip, 39 MB)](https://github.com/J-Inacio/bren-e-o-jardim-molhado/releases/latest/download/BrenEOJardimMolhado-windows.zip)

1. Baixe o arquivo pelo link acima.
2. Descompacte a pasta inteira.
3. Abra `BrenEOJardimMolhado.exe`. Não é preciso instalar nada.

Funciona em Windows x64. O executável não é assinado, então o Windows pode mostrar um aviso: clique em "Mais informações"
e em "Executar assim mesmo". Uma partida de quem já conhece o caminho leva cerca de 3 minutos.

## Controles

| Ação | Teclado | Controle |
| --- | --- | --- |
| Andar | A / D ou setas | Analógico esquerdo |
| Pular (segure para subir mais) | Espaço | Botão de baixo (A) |
| Planar com o guarda-chuva | Segurar Espaço no ar | Segurar A no ar |
| Golpe de guarda-chuva | J | Botão da direita (B) |
| Subir e descer escadas | W / S ou setas | Analógico esquerdo |
| Usar o item guardado | E | Botão de cima (Y) |
| Pausar | Esc | Start |

O volume e o mudo ficam no menu e na pausa.

![Menu do jogo](docs/prints/01_menu.png)

## Como o jogo funciona

### Aprender andando

Não há tela de tutorial. As dicas aparecem durante a fase 1, e a da escada na fase 2. Cada uma some quando você faz a ação.

![As dicas aparecem durante a fase 1](docs/gifs/andar.gif)

### O vilão que copia você

O jogo grava o caminho da Bren, e o vilão percorre esse mesmo rastro, um pouco mais rápido do que ela o cria.

- Em movimento, a sua vantagem cai devagar. **Parar ou voltar é o que faz você ser pega.**
- A barra no topo da tela mostra a distância. Quando ele chega perto, as bordas escurecem e o coração dispara.
- Ele não pode ser derrotado, só atrasado, com as bolinhas de gude.

### O guarda-chuva

É a única ferramenta da Bren. Aberto no ar, ele a faz planar por até 1,5 segundo, uma vez por salto. Fechado, serve para
golpear os inimigos comuns.

![Bren derrotando uma lesma com o guarda-chuva](docs/gifs/golpe.gif)

### Vidas e perigos

Bren tem três vidas, mostradas como botinhas amarelas. Os postes acesos são os pontos de retorno.

| Perigo | O que acontece |
| --- | --- |
| Espinhos, lesma de poça, sapo e morcego guarda-chuva | Tiram uma vida, sem tirar você do lugar |
| Água, buracos e o vilão | Tiram uma vida e levam de volta ao último poste |
| Lama | Só atrasa |

Quando as vidas acabam, aparece o resultado e o jogo recomeça da fase 1.

### Itens

Quase todos os itens valem na hora em que são pegos. Só as bolinhas de gude ficam guardadas, nos três potes no rodapé da
tela: aperte E para soltá-las no chão.

| Item | Efeito |
| --- | --- |
| Vaga-lume | Conta para a nota final |
| Biscoito | Devolve uma vida perdida |
| Pião de corda | Mais velocidade por 6 segundos |
| Botas de mola | Pulo mais alto por 8 segundos |
| Galocha | Protege da água e da lama por 9 segundos |
| Bolinhas de gude | Atrasam o vilão por 2 segundos e derrotam o inimigo que pisar nelas |

### As três fases

| Quintal alagado | Pântano dos sussurros | A casa no fim da rua |
| --- | --- | --- |
| ![Fase 1](docs/prints/02_fase1.png) | ![Fase 2](docs/prints/03_fase2.png) | ![Fase 3](docs/prints/04_fase3.png) |
| Ensina a andar, pular, planar e golpear. | Vitórias-régias, escadas e a primeira perseguição. | A chuva diminui e a última corrida leva até a porta. |

<details>
<summary>Ver a cena final (conta o fim do jogo)</summary>

![O vilão bate na bolha que protege a casa](docs/gifs/final.gif)

</details>

### Resultado

No fim, o jogo dá uma nota de C a S para os vaga-lumes recolhidos e outra para o tempo.

## Por dentro do código

O código do jogo fica em `Assets/_Project/Scripts`, separado por assunto:

| Pasta | O que tem |
| --- | --- |
| `Player` | Movimento, pulo, planar, golpe e dano |
| `Villain` | Gravação do rastro, perseguição, captura e saída do bueiro |
| `Enemies` | Lesma, sapo e morcego |
| `World` | Água, lama, espinhos, itens, checkpoints, saídas e a cena final |
| `Core` | Fases, vidas, inventário, notas e perfil de desempenho |
| `UI`, `Audio`, `Visual`, `Feedback` | Interface, som, fundos em camadas e efeitos |
| `Diagnostics` | Medição de desempenho e de memória |

Alguns pontos que podem interessar:

- **O rastro do vilão** está em [`TrailBuffer.cs`](Assets/_Project/Scripts/Villain/TrailBuffer.cs), uma classe C# comum, sem
  depender de cena, o que permite testá-la sozinha.
- **As fases são geradas por código** em [`FaseSetup.cs`](Assets/_Project/Editor/FaseSetup.cs), pelo menu
  **Bren > Ajustes > Rodada 3**. Mudanças feitas à mão nas cenas se perdem ao gerar de novo.
- **Um robô joga as fases nos testes**, sem usar itens, para garantir que dá para chegar ao fim.
- **PCs modestos:** em máquinas fracas o jogo escolhe um perfil mais leve, com menos chuva e sem pós-processamento.

## Abrir o projeto

1. Instale a versão da Unity indicada em [`ProjectVersion.txt`](ProjectSettings/ProjectVersion.txt).
2. Clone o repositório e adicione a pasta no Unity Hub.
3. Abra `Assets/_Project/Scenes/Menu.unity` e aperte Play.

- **Testes:** Window > General > Test Runner, em EditMode e PlayMode.
- **Build:** menu **Bren > Gerar build jogável**. O resultado vai para `Builds/Jogo`, e `Tools/gerar_zip.ps1` monta o `.zip`.
- **Sons:** `node Tools/som/gerar_sons.js` gera de novo as músicas e os efeitos.

## Créditos

Veja [CREDITS.md](CREDITS.md).
