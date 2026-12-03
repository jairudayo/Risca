<p align="center">
  <img src="recursos/icone.png" width="96" alt="Ícone do Risca">
</p>

<h1 align="center">Risca</h1>

<p align="center">App de tarefas simples para Windows. Sem conta, sem internet, sem instalação.</p>

<p align="center">
  <img src="recursos/captura.jpg" width="400" alt="Tela do Risca">
</p>

## O que ele faz

- Cria tarefas, com prazo opcional.
- Mostra as tarefas com prazo primeiro, da mais urgente para a menos urgente
  (vermelho = atrasada, amarelo = vence hoje).
- Ao marcar a caixinha, a tarefa é riscada e vai para a seção **Riscadas**,
  no rodapé, que fica fechada.

Só isso. De propósito.

## Como usar

- Abra o **Risca.exe** com dois cliques.
- Digite a tarefa e aperte **Enter** (ou clique em **Adicionar**).
- Para definir um prazo, clique em **Prazo**: escolha um dia no calendário ou use
  os atalhos **Hoje**, **Amanhã** e **Sem prazo**.
- Para voltar uma tarefa às pendentes, abra **Riscadas** e desmarque a caixinha.
- Para apagar uma tarefa criada por engano: botão direito sobre ela → **Excluir tarefa**.

## Onde ficam as tarefas

Num arquivo no seu computador: `%APPDATA%\Risca\tarefas.json`
(cole esse caminho na barra do Explorador de Arquivos para abrir a pasta).
Para fazer backup, basta copiar esse arquivo.

## Requisitos

Windows 10 ou 11. O Risca usa o .NET Framework 4.8, que já vem com o Windows.

## Como gerar o Risca.exe

Dê dois cliques em **compilar.bat**. Ele usa o compilador de C# que já vem no
Windows e gera o `Risca.exe` nesta pasta. Não é preciso instalar nada.

## Estrutura

| Caminho | O que é |
| --- | --- |
| `src\Programa.cs` | Início do app (idioma, tema, uma única janela aberta) |
| `src\JanelaPrincipal.cs` | A janela, as listas e o calendário de prazo |
| `src\Dialogo.cs` | Caixa de confirmação no estilo do app |
| `src\Tarefa.cs` | A tarefa e a gravação no arquivo |
| `src\Tema.xaml` | Cores e estilo dos campos, botões e menus |
| `recursos\Risca.ico` | Ícone do app |
| `ferramentas\gerar-icone.ps1` | Script que desenha o ícone |
