# Trabalho 1 - Godot C#

Projeto Godot 4 (C#) que replica a lógica do agente A* e inclui uma visualização 2D do mapa.

## Abrir o projeto

1. Instale o .NET 6 SDK e o Godot 4.x com suporte a C#.
2. No Godot, clique em **Import Project** e selecione `project.godot` dentro desta pasta (`godot_csharp`).
3. Após o primeiro carregamento o Godot gera a solução `.sln`; abra-a em seu IDE preferido se quiser editar os scripts.

## Executar

1. Com o projeto aberto, pressione **Play** (F6) – a cena principal é `Scenes/Main.tscn`.
2. O script `ControladorPrincipal` carrega `Assets/mapa_t1_instancia.txt`, executa o planejamento completo (ordem dos eventos, runas, caminho global) e alimenta a visualização.
3. A cena exibe:
   - Mapa colorido por tipo de terreno (eventos em dourado, início em amarelo, destino em vermelho);
   - Estados visitados (azul translúcido) e fronteira (dourado translúcido) capturados durante as buscas A*;
   - Caminho ótimo (vermelho) e o agente animado (círculo laranja);
   - Um painel com custos totais, uso das runas e próximos eventos.
4. Reinicie a simulação pressionando **Play** novamente.

## Estrutura de arquivos

- `Scripts/DadosMapa.cs` – leitura do mapa oficial, normalização dos terrenos e utilitários.
- `Scripts/BuscaAEstrela.cs` – algoritmo A* registrando caminho, custo, visitados e fronteira.
- `Scripts/EventosMundo.cs` / `Scripts/Runa.cs` – definição dos 16 eventos e das cinco runas com limites de uso.
- `Scripts/PlanejadorAgente.cs` – Held-Karp para a ordem global, programação dinâmica para runas e composição do trajeto.
- `Scripts/VisualizadorMapa.cs` – nó 2D responsável por renderizar o mapa, overlays e animação do agente.
- `Scripts/ControladorPrincipal.cs` – ponto de entrada: executa o plano, atualiza a visualização e o painel de informações.
- `Scenes/Main.tscn` – cena raiz com o `VisualizadorMapa` e uma camada de UI (`Label`) para o resumo.
- `Assets/mapa_t1_instancia.txt` – instância do mapa (137x320) usada tanto pelo Python quanto pelo Godot.

## Personalização

- Ajuste o tamanho das células e a velocidade da animação nos exports do `VisualizadorMapa` (propriedades `TamanhoCelula` e `DuracaoPasso`).
- Substitua o `Label` por elementos de UI mais elaborados (por exemplo, `RichTextLabel`, `VBoxContainer`) se quiser exibir mais detalhes.
- Para uma interface mais avançada, adicione um `TileMap` ou sprites próprios e conecte-os ao `VisualizadorMapa` (basta usar o mesmo plano).

A visualização já cumpre os requisitos do trabalho para diferenciar agente, fronteira, visitados e caminho final dentro do Godot.
