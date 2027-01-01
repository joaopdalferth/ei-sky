# Ei Sky

Ei Sky is a Windows tray application. Read README.md or README.en.md for user-facing setup and docs/build.md for development.

- src/EiSky contains the non-elevated detector, microphone capture and tray menu.
- src/Helper contains the button helper. Keep it restricted to the signed-in session and the foreground Skydive package. Never expand the one-byte protocol into arbitrary command execution.
- installer contains the Windows setup and logon task definition. Only the helper runs elevated.
- Build with scripts/build.ps1 from a clean checkout. Run scripts/test.ps1 in a non-elevated interactive Windows session. Neither step installs the program.
- Do not enable a live microphone or start a Skydive session during automated tests. Use synthetic mono WAV files for recognition tests.
- Keep the Portuguese and English guides consistent. Preserve notices and review model hashes when updating dependencies. Do not commit user data, recordings, private paths, binaries from builds or credentials.
