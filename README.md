<p align="center">
  <img src="assets/ei-sky.jpg" width="100%" alt="Ei Sky · Skydive / Windows">
</p>

# Ei Sky

**Diga “Ei Sky” para abrir o Skydive do ChatGPT e ligar o microfone no Windows.** Espere aparecer o indicador de escuta e faça o pedido. Você pode continuar com as mãos no teclado.

**Say “Hey Sky” to open ChatGPT Skydive and turn on its microphone on Windows.** Wait for the listening indicator, then ask for what you need.

[**Baixar para Windows 11 x64 / Download for Windows 11 x64**](https://github.com/joaopdalferth/ei-sky/releases/latest/download/EiSky-Setup-x64.exe) · [English guide](README.en.md) · [Versões e SHA-256](https://github.com/joaopdalferth/ei-sky/releases/latest)

## Como instalar

Você precisa de um PC com Windows 11 x64, microfone, uma conta de administrador e acesso ao Skydive no aplicativo ChatGPT para Windows. O instalador inclui o .NET e os modelos de voz.

1. **Teste o Skydive no ChatGPT.** Abra a barra, permita o uso do microfone e confirme que você consegue falar com ele. Silencie o microfone depois do teste.
2. **[Baixe o instalador](https://github.com/joaopdalferth/ei-sky/releases/latest/download/EiSky-Setup-x64.exe)** e abra `EiSky-Setup-x64.exe` com um duplo clique. Confira o arquivo antes de aceitar o pedido de administrador. Mantenha a opção de iniciar com o Windows se quiser usar a voz em todo login.
3. **Conclua a instalação e diga “Ei Sky” ou “Hey Sky”.** Faça uma pausa curta, sem mudar de janela. Assim que a barra começar a ouvir, diga, por exemplo, “Mostre onde eu salvo este arquivo em PDF”.

O instalador ainda não tem assinatura digital. O Windows pode exibir um aviso de fornecedor desconhecido. [Veja como conferir o arquivo](docs/verification.md) antes de continuar.

## O que fica ouvindo

O Ei Sky usa o microfone escolhido para reconhecer a frase no próprio PC. Ele não grava arquivos de áudio, não transcreve conversas e não precisa de chave de API. Outra pessoa, uma frase parecida ou o som de um vídeo também podem ativá-lo.

Quando o Skydive começa a ouvir, o áudio e o conteúdo da tela podem ser enviados à OpenAI. A escuta pode consumir a franquia do plano. **Silencie o microfone no próprio Skydive quando terminar.** [Guia oficial do Skydive](https://help.openai.com/pt-br/articles/20001745-using-skydive-on-mac-and-windows)

| Quero… | Como fazer |
| --- | --- |
| Escolher o microfone | Clique com o botão direito no ícone azul do Ei Sky e abra **Microfone**. Escolha uma entrada ou **Padrão do Windows**. O Ei Sky lembra sua escolha sem mudar a entrada do Skydive ou de outros apps. |
| Iniciar com o Windows | Marque a opção no instalador. A tarefa **Ei Sky - Start at sign-in** chama o detector cinco segundos após o login. É possível desativá-la no Agendador de Tarefas. |
| Se aparecer “Set Up Skydive” | Se a tela disser “Click to show Skydive”, clique no ícone do Skydive na barra de tarefas. Se Ctrl + Espaço estiver ocupado, escolha outro atalho nas configurações do Skydive. |
| Pausar ou retomar o detector | Dê dois cliques no microfone azul perto do relógio. O ícone fica cinza durante a pausa. |
| Testar a frase sem abrir o Skydive | Clique com o botão direito no ícone e marque **Testar frase sem abrir o Skydive**. Desmarque depois. |
| Resolver o caso em que a barra abre sem ouvir | Confira se a voz funciona manualmente. Mantenha a barra em primeiro plano e confira a tarefa **Ei Sky - Skydive voice button** no Agendador de Tarefas. |
| Desinstalar | Escolha **Sair do Ei Sky** no ícone da bandeja. Em **Configurações > Aplicativos > Aplicativos instalados**, desinstale **Ei Sky**. |

### Por que o Windows pede permissão de administrador?

O detector roda sem elevação. Um auxiliar separado usa a permissão de administrador para acionar o botão de voz na barra do Skydive. Ele inicia no login da conta que instalou o programa. O detector pode iniciar junto com o Windows ou pelo menu Iniciar. O auxiliar usa a interface do Skydive, que pode mudar com atualizações.

[Ajuda e diagnóstico](docs/verification.md) · [Relatar problema](https://github.com/joaopdalferth/ei-sky/issues) · [Compilar o projeto](docs/build.md) · [Guia para assistentes de IA](llms.txt)

Projeto independente de [joaopdalferth](https://github.com/joaopdalferth), sem vínculo oficial com a OpenAI. [Licença MIT](LICENSE) · [Componentes de terceiros](docs/THIRD_PARTY.md)
