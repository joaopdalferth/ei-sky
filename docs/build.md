# Compilar e testar / Build and test

## Português

Para usar o programa, [baixe o instalador](https://github.com/joaopdalferth/ei-sky/releases/latest). Para compilar, abra o PowerShell 7 x64 como usuário comum na raiz de uma cópia limpa. Use Windows 11 x64 com .NET SDK 10, o compilador .NET Framework 4.8 do Windows e [Inno Setup 6](https://jrsoftware.org/). Esta versão foi compilada com o SDK 10.0.401 e Inno Setup 6.7.3. Execute os comandos na ordem indicada. Se o compilador estiver em outra pasta, forneça o caminho para `ISCC.exe` usando o parâmetro `-Iscc` do primeiro comando.

```powershell
.\scripts\build.ps1
.\scripts\test.ps1
```

O primeiro comando verifica os modelos, restaura os pacotes do NuGet e cria o instalador em `artifacts`. O segundo valida os arquivos, o hash, as duas definições de tarefa, dez cenários de inicialização e o reconhecimento com silêncio sintético. O teste exige uma sessão interativa do Windows. Ele não instala o programa nem registra tarefas. Para testar áudios próprios, passe `-WavDirectory` com uma pasta de WAVs mono. Use nomes que comecem com `positive-` para ativações esperadas ou `negative-` para os casos que devem ser ignorados.

## English

To use the app, [download the installer](https://github.com/joaopdalferth/ei-sky/releases/latest). To build it, use a clean checkout in a non-elevated PowerShell 7 x64 window. Requirements are Windows 11 x64, .NET SDK 10, the Windows .NET Framework 4.8 compiler and [Inno Setup 6](https://jrsoftware.org/). The release build used SDK 10.0.401 and Inno Setup 6.7.3. Run the two commands above in order. Use `-Iscc` to pass a different path to the compiler.

The build verifies model checksums, restores NuGet dependencies and writes the installer to `artifacts`. The test verifies the payload, checksum, both task definitions, ten sign-in scenarios and a synthetic silence sample. It needs an interactive Windows desktop. It does not install the app or register tasks. To check your own mono WAV fixtures, pass `-WavDirectory` to the test script. Prefix file names with `positive-` or `negative-` for assertions.

## Before releasing

1. Check the installed app on a separate Windows machine with a working Skydive account. Verify the local test before trying a live phrase.
2. Confirm foreground activation and microphone capture, then mute Skydive. Check pause, resume, lock and sign-in.
3. Quit and uninstall. Check the Start menu shortcut and both scheduled tasks. Compare the uploaded installer with `SHA256SUMS.txt`.
4. Distribute the installer with third-party notices. Keep local recordings, machine settings and build outputs outside Git.
