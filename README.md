<h1 align="center">
  <img src="docs/banner.svg" width="100%" alt="EasyLSB" />
</h1>

<p align="center"><strong>English</strong> · <a href="README.zh-CN.md">简体中文</a></p>

<p align="center">
  <a href="https://github.com/AptS-2077/EasyLSB/releases"><img alt="GitHub Releases" src="https://img.shields.io/badge/GitHub-Releases-6759c7?style=flat" /></a>
  <img alt="Windows 10 / 11 x64" src="https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-1676c4?style=flat" />
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512bd4?style=flat" />
  <a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/License-MIT-16836b?style=flat" /></a>
</p>

<p align="center">
  <a href="https://github.com/AptS-2077/EasyLSB/releases"><strong>Download for Windows</strong></a> ·
  <a href="#quick-start">Quick start</a> ·
  <a href="docs/FORMAT.md">File format</a>
</p>

Hide a birthday wish in a photo or tuck a travel note into a landscape. EasyLSB writes your message into the least significant bits of the image’s color channels. The picture looks nearly identical, and the recipient can read your message by opening the original PNG in EasyLSB.

## Quick start

Download `EasyLSB.exe` from [GitHub Releases](https://github.com/AptS-2077/EasyLSB/releases) and run it on Windows 10 or 11 (x64). The app includes .NET and runs offline. The interface is in Simplified Chinese.

| Hide a message | Read a message |
| --- | --- |
| 1. Select the first item in the sidebar. | 1. Select the second item in the sidebar. |
| 2. Drop in an image and type your message. | 2. Drop in the original PNG from EasyLSB. |
| 3. Click the bottom-right button to save a new PNG. | 3. Once verified, click the bottom-right button to copy the text. |

> **Share the original PNG as a file.** Messaging apps may compress photos. Screenshots, cropping, and resizing can also damage the message. EasyLSB stores text without encryption, so keep sensitive information out of your images.

## Features

- **UTF-8 text** supports multiple languages, emoji, and line breaks. The byte counter shows the message size and image capacity.
- **Automatic recovery** uses Reed–Solomon codes to repair up to 16 damaged bytes per block. A CRC32 check verifies the recovered text.
- **Light and dark themes** are available in the sidebar. Your draft stays in place when you switch between hiding and reading messages.
- **Keyboard shortcuts** let you open an image with <kbd>Ctrl</kbd> + <kbd>O</kbd> or paste one with <kbd>Ctrl</kbd> + <kbd>V</kbd>.

## Image support

| Image support | Details |
| --- | --- |
| Input | PNG, JPEG, BMP, WebP (lossy or lossless), TIFF |
| Output | Lossless PNG with the decoded alpha channel intact. EXIF and other metadata are omitted. |
| Animated or multipage images | First frame or page only |
| Maximum size | 32,768 pixels per side and 40 million pixels in total |

To read a message with another tool, see the [EasyLSB v1 format](docs/FORMAT.md) for the pixel order, UTF-8 layout, and error correction rules.

## Build from source

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and run these commands from the repository root.

```sh
dotnet restore
dotnet test tests/EasyLSB.Tests -c Release --no-restore
dotnet publish src/EasyLSB -c Release --no-restore -o artifacts/win-x64
```

The build produces a single executable at `artifacts/win-x64/EasyLSB.exe`. The WPF interface requires Windows. You can run the core tests on Windows x64 or Linux x64.

## License

EasyLSB is available under the [MIT License](LICENSE). See [THIRD-PARTY.txt](THIRD-PARTY.txt) for third-party notices.

<p align="center"><sub><code>bWF5YmUganVzdCBmb3IgbG92ZT8=</code></sub></p>
