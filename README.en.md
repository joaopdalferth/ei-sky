<p align="center">
  <img src="assets/ei-sky.jpg" width="100%" alt="Ei Sky · Skydive / Windows">
</p>

# Ei Sky

**Say “Hey Sky” or “Ei Sky” to open ChatGPT Skydive and turn on its microphone on Windows.** Wait for the listening indicator, then ask your question. You can keep your hands on the keyboard.

[**Download for Windows 11 x64**](https://github.com/joaopdalferth/ei-sky/releases/latest/download/EiSky-Setup-x64.exe) · [Português](README.md) · [Releases and SHA-256](https://github.com/joaopdalferth/ei-sky/releases/latest)

## Install in three steps

You need Windows 11 x64, a microphone, an administrator account and access to Skydive in the ChatGPT desktop app for Windows. The installer includes the .NET runtime and speech models.

1. **Try Skydive in ChatGPT.** Open the bar, grant microphone permission and make sure you can speak to it. Mute it after the test.
2. **[Download the installer](https://github.com/joaopdalferth/ei-sky/releases/latest/download/EiSky-Setup-x64.exe)** and double-click `EiSky-Setup-x64.exe`. Verify the file before accepting the administrator prompt. Keep the sign-in option selected if you want the detector to start with Windows.
3. **Finish setup and say “Hey Sky” or “Ei Sky”.** Pause briefly and leave the bar in focus. When the listening indicator appears, try “Show me where to save this file as a PDF.”

The installer is unsigned. Windows may show an unknown publisher warning. [Check the file](docs/verification.md#english) before continuing.

## What listens and when

Ei Sky checks the selected microphone for the wake phrase on your PC. It does not save audio files, transcribe conversations or require an API key. Another person, a similar phrase or a video can trigger it.

Once Skydive starts listening, audio and screen content may be sent to OpenAI. Listening can count against your usage limits. **Mute Skydive itself when you finish.** [Official Skydive guide](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows)

| Goal | Action |
| --- | --- |
| Choose a microphone | Right-click the blue Ei Sky tray icon and open **Microphone**. Pick an input or **Windows default**. Ei Sky remembers your choice without changing the input in Skydive or other apps. |
| Start with Windows | Select the sign-in option in the installer. The **Ei Sky - Start at sign-in** task starts the detector five seconds after sign-in. You can disable it in Task Scheduler. |
| Stuck on “Set Up Skydive” | If you see “Click to show Skydive”, click the Skydive taskbar icon. If Ctrl + Space is unavailable, pick a different shortcut in Skydive settings. |
| Pause or resume detection | Double-click the blue microphone in the system tray. The icon turns gray when paused. |
| Test the phrase without opening Skydive | Right-click the tray icon and select **Test the phrase without opening Skydive**. Uncheck it after the test. |
| The bar opens but the mic stays off | Confirm manual voice works, keep the bar focused and check **Ei Sky - Skydive voice button** in Task Scheduler. |
| Uninstall | Select **Quit Ei Sky** from the tray. Go to **Settings > Apps > Installed apps** and uninstall **Ei Sky**. |

### Why does setup request administrator access?

The detector runs as a regular user. A separate helper needs elevated access to press the voice button on the Skydive bar. The helper starts when the installing user signs in. You can run the detector at sign-in or from Start. Changes to Skydive's interface can affect the integration.

[Verification and troubleshooting](docs/verification.md#english) · [Report an issue](https://github.com/joaopdalferth/ei-sky/issues) · [Build from source](docs/build.md) · [AI assistant guide](llms.txt)

An independent project by [joaopdalferth](https://github.com/joaopdalferth). Not affiliated with OpenAI. [MIT license](LICENSE) · [Third-party components](docs/THIRD_PARTY.md)
