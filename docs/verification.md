# Verificação e diagnóstico / Verification and troubleshooting

## Português

Na [página da versão](https://github.com/joaopdalferth/ei-sky/releases/latest), baixe o instalador e `SHA256SUMS.txt` da mesma versão. O arquivo executável não tem assinatura digital. Na pasta de downloads, abra o PowerShell e execute o comando abaixo. O resultado deve coincidir com os 64 caracteres iniciais do arquivo de verificação. Isso detecta alterações no download. Confirme também a origem do arquivo. Não instale se houver divergência.

```powershell
(Get-FileHash -LiteralPath .\EiSky-Setup-x64.exe -Algorithm SHA256).Hash
```

### Se algo não funcionar

- **O ícone não aparece.** Confira a seta ao lado do relógio e abra **Ei Sky** no menu Iniciar, sem usar a opção de administrador.
- **A frase não funciona.** Confira o dispositivo de entrada padrão nas configurações de som do Windows. Fale a frase sozinha. Experimente o teste local pelo ícone da bandeja e desmarque a opção ao terminar.
- **A barra aparece sem ouvir.** Teste o botão manualmente e mantenha o foco na barra. No Agendador de Tarefas, confira se **Ei Sky - Skydive voice button** está em execução. A tarefa é da conta que instalou o programa. Entre novamente no Windows se precisar reiniciá-la.
- **Não encontro o Skydive no ChatGPT.** Confira a disponibilidade do recurso para sua conta no [guia da OpenAI](https://help.openai.com/pt-br/articles/20001745-using-skydive-on-mac-and-windows). O Ei Sky não concede acesso ao serviço.
- **O instalador já encontrou uma instalação.** Saia do Ei Sky pela bandeja e desinstale a versão anterior em Aplicativos instalados antes de instalar a nova.

### Dados locais

A pasta `%LOCALAPPDATA%\EiSky` guarda o estado e o resultado mais recente em `estado.txt` e `ultimo-acionamento.txt`. Cada novo resultado substitui o anterior. Esses arquivos podem permanecer após a remoção. Não publique conversas, gravações ou capturas de tela com dados pessoais.

## English

Download the installer and `SHA256SUMS.txt` from the [same release](https://github.com/joaopdalferth/ei-sky/releases/latest). The installer is unsigned. Open PowerShell in the download folder and run the command below. Compare the output with the first 64 characters of the checksum file. This checks download integrity. Also verify the source. Stop if the values differ.

```powershell
(Get-FileHash -LiteralPath .\EiSky-Setup-x64.exe -Algorithm SHA256).Hash
```

- **Missing tray icon.** Check the overflow arrow next to the clock and start Ei Sky from Start as a regular user.
- **No activation.** Check the default Windows input device. Say the phrase by itself. Try the local test from the tray, then turn test mode off.
- **Bar opens without listening.** Try the button manually and leave the bar focused. Check the **Ei Sky - Skydive voice button** task in Task Scheduler. It belongs to the account that installed the app. Sign out and back in to restart the task.
- **No Skydive in ChatGPT.** Check [OpenAI's availability guidance](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows). Installing Ei Sky does not grant Skydive access.
- **Existing installation.** Quit Ei Sky from the tray and uninstall the previous version in Installed apps before upgrading.

`%LOCALAPPDATA%\EiSky` contains the latest status and activation result in `estado.txt` and `ultimo-acionamento.txt`. Each update replaces the previous value. These files may remain after uninstall. Keep private content out of public issues.

| Código / Code | Significado / Meaning |
| --- | --- |
| 0, 10 | Barra sem foco ou indisponível / Bar missing or out of focus |
| 2 | Botão acionado, captura não confirmada / Button pressed but capture unconfirmed |
| 12, 15 | Controle de voz inacessível / Voice control unavailable |
| 20–24 | Verifique o auxiliar de login / Check the sign-in helper |

[Português](../README.md) · [English](../README.en.md)
