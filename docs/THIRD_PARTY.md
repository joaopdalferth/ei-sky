# Third-party components / Componentes de terceiros

Ei Sky's own code is distributed under the [MIT license](../LICENSE). The following components keep their original licenses. Os componentes abaixo mantêm suas licenças originais.

| Component | Source | License / Licença |
| --- | --- | --- |
| NAudio.Core and NAudio.Wasapi 2.2.1 | [NAudio](https://github.com/naudio/NAudio) | [MIT](../licenses/NAudio.txt) |
| sherpa-onnx 2.0.4 | [k2-fsa](https://github.com/k2-fsa/sherpa-onnx) | [Apache 2.0](../licenses/sherpa-onnx.txt) |
| ONNX Runtime, distributed with sherpa-onnx | [Microsoft](https://github.com/microsoft/onnxruntime) | [MIT](../licenses/ONNX-Runtime.txt) |
| Zipformer GigaSpeech 3.3M keyword model, 2024-01-01 | [Original package](https://github.com/k2-fsa/sherpa-onnx/releases/download/kws-models/sherpa-onnx-kws-zipformer-gigaspeech-3.3M-2024-01-01.tar.bz2) | [Model card](../licenses/GigaSpeech.md), [Apache 2.0](../licenses/sherpa-onnx.txt) |
| Silero VAD | [Model distributed by sherpa-onnx](https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/silero_vad.onnx) | [MIT](../licenses/Silero.txt) |
| .NET 10 and Windows Desktop runtime | [Microsoft](https://github.com/dotnet/runtime) | [Runtime](../licenses/dotnet.txt), [desktop](../licenses/dotnet-desktop.txt), [notices](../licenses/dotnet-notices.txt) |
| Inno Setup | [Jordan Russell and Martijn Laan](https://jrsoftware.org/) | [Installer license](../licenses/InnoSetup.txt) |

The model weights are unchanged. The encoder, decoder and joiner files have shorter names. The trigger list is specific to Ei Sky. [Checksums](../scripts/models.sha256) cover the deployed models, vocabulary and trigger list.

O instalador não contém o ChatGPT nem o Skydive. ChatGPT and Skydive are separate products from OpenAI.
