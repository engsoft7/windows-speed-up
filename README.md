# Windows Speed-UP (UltraOptimizer) 🚀

[![Platform: Windows](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-blue.svg)]()
[![Language: C#](https://img.shields.io/badge/Language-C%23-239120.svg)]()
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)]()

**Windows Speed-UP** é um *daemon* nativo de otimização de sistema escrito em C# e focado em extrair o máximo de performance de processadores em ambientes Windows. Desenvolvido para mitigar problemas de latência (*Input Lag*) e *stuttering* (quedas bruscas de quadros) durante cargas de trabalho pesadas e sessões de jogos.

## ⚙️ Arquitetura e Funcionamento

Diferente de otimizadores genéricos que prometem resultados através da simples limpeza de arquivos temporários, o **UltraOptimizer** atua diretamente no *Scheduler* (Escalonador) do Windows, interagindo através de P/Invoke com as bibliotecas nativas `kernel32.dll`, `user32.dll` e `winmm.dll`.

O programa confere a janela em foco a cada 1,5 segundo e dorme no resto do tempo, então o consumo de CPU dele é próximo de zero.

### Principais Funcionalidades Técnicas

1. **Foreground Priority (prioridade para o que está em foco)**  
   Com `GetForegroundWindow`, o programa acompanha a janela em uso e dá a ela a prioridade `High`. Quando você troca de janela, a anterior volta à prioridade que tinha.

2. **Beast Mode (tela cheia)**  
   Quando um jogo ou outro programa ocupa a tela inteira:
   - **Núcleos:** os outros programas do usuário passam a rodar só na **CPU 0**, e os demais núcleos ficam para o que está em foco.
   - **Prioridade:** esses programas vão para a classe `Idle`, que também baixa a prioridade de leitura e escrita em disco.

   A área de trabalho e as janelas maximizadas não ativam esse modo. Os processos do próprio Windows, incluindo o de áudio, ficam de fora.

3. **Auto-Recovery**  
   Ao sair da tela cheia, cada programa volta à prioridade e aos núcleos que tinha antes.

4. **Timer Resolution (1 ms)**  
   O programa pede ao Windows uma resolução de timer de 1 ms com `timeBeginPeriod`. Até o Windows 10 1909, isso vale para o sistema inteiro. A partir do Windows 10 2004, o Windows aplica o pedido só ao programa que o fez, então os jogos não ganham nada com esse item.

### Limites

- Programas em segundo plano ficam bem mais lentos durante a tela cheia. Isso inclui chamadas de voz, gravação e downloads.
- Programas abertos como administrador, e jogos com proteção contra trapaça, não deixam mudar a prioridade.
- Se o UltraOptimizer for encerrado à força durante um jogo, os outros programas só voltam ao normal quando forem reabertos.

## 📂 Estrutura do Repositório

- **`UltraIA_GodMode.exe`**: 👑 **(Release Principal)** A versão compilada (`winexe`), pronta para uso.
- **`UltraIA.cs`**: O código-fonte principal (C#). Contém todo o mapeamento e lógica de chamadas nativas do Windows.
- **`icone.ico` & `adicionar_icone.ps1`**: O ícone e o script que gera o `UltraIA_GodMode.exe` com o compilador `csc.exe` que já vem no Windows.
- **`testes/Testes.cs`**: Testes que o GitHub roda num Windows a cada mudança.

## 🛠️ Instalação (Standalone)

A aplicação é distribuída como um executável *Standalone Windowless* (não requer instalação de dependências externas, Frameworks pesados ou interfaces visuais em background).

1. Pressione `Win + R` e digite `shell:startup`.
2. Cole o arquivo **`UltraIA_GodMode.exe`** dentro da pasta.
3. A otimização será executada de forma invisível em segundo plano toda vez que o Sistema Operacional for iniciado.
