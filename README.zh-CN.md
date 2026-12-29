<h1 align="center">
  <img src="docs/banner.svg" width="100%" alt="EasyLSB" />
</h1>

<p align="center"><a href="README.md">English</a> · <strong>简体中文</strong></p>

<p align="center">
  <a href="https://github.com/AptS-2077/EasyLSB/releases"><img alt="GitHub Releases" src="https://img.shields.io/badge/GitHub-Releases-6759c7?style=flat" /></a>
  <img alt="Windows 10 / 11 x64" src="https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-1676c4?style=flat" />
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512bd4?style=flat" />
  <a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/License-MIT-16836b?style=flat" /></a>
</p>

<p align="center">
  <a href="https://github.com/AptS-2077/EasyLSB/releases"><strong>下载 Windows 版</strong></a> ·
  <a href="#快速上手">快速上手</a> ·
  <a href="docs/FORMAT.zh-CN.md">隐写格式</a>
</p>

给一张旅行照留个日期，给一张生日贺卡藏句祝福。EasyLSB 把文字写进像素的最低位，肉眼几乎看不出变化。收件人用 EasyLSB 打开原始 PNG，就能读到你留下的话。

## 快速上手

在 [GitHub Releases](https://github.com/AptS-2077/EasyLSB/releases) 下载 `EasyLSB.exe`，双击运行。适用于 Windows 10 / 11 x64，无需安装 .NET。

| 隐藏文本 | 提取文本 |
| --- | --- |
| ① 在侧边栏选择 **隐藏文本** | ① 在侧边栏选择 **提取文本** |
| ② 拖入图片，输入想说的话 | ② 拖入收到的原始 PNG 文件 |
| ③ 点击 **隐藏并保存**，另存为 PNG | ③ 等待自动校验，点击 **复制文本** |

> **分享时请发送原始 PNG 文件。** 聊天软件压缩、截图、裁剪或缩放都可能损坏文字。内容以明文保存，请勿写入密码等敏感信息。

## 功能一览

- **多语言文本**　支持中文、英文、数字、Emoji 和多行文字，输入时可查看已用字节数和图片容量。
- **自动纠错**　Reed–Solomon 纠错码可修复每块最多 16 个错误字节，随后用 CRC32 校验正文。
- **本地处理**　图片和文字在电脑上处理。切换页面时保留草稿，侧边栏可切换浅色和深色主题。
- **快捷操作**　按 <kbd>Ctrl</kbd> + <kbd>O</kbd> 选图，或按 <kbd>Ctrl</kbd> + <kbd>V</kbd> 粘贴图片。

## 图片支持

| 项目 | 说明 |
| --- | --- |
| 输入 | PNG、JPEG、BMP、WebP（有损或无损）、TIFF |
| 输出 | 无损 PNG，保留解码后的透明通道，不复制原图的 EXIF 等元数据 |
| 多帧或多页 | 只读取第一帧或第一页 |
| 尺寸上限 | 单边 32,768 像素，总计 4,000 万像素 |

想用其他工具读取文字？[EasyLSB v1 格式说明](docs/FORMAT.zh-CN.md) 记录了像素顺序、UTF-8 正文布局和纠错规则。

## 从源码构建

安装 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)，在仓库根目录运行以下命令。

```sh
dotnet restore
dotnet test tests/EasyLSB.Tests -c Release --no-restore
dotnet publish src/EasyLSB -c Release --no-restore -o artifacts/win-x64
```

生成的单文件程序位于 `artifacts/win-x64/EasyLSB.exe`。WPF 界面仅在 Windows 上运行，核心库测试支持 Windows x64 和 Linux x64。

## 许可证

本项目采用 [MIT 许可证](LICENSE)。第三方组件及其许可见 [THIRD-PARTY.txt](THIRD-PARTY.txt)。

<p align="center"><sub><code>bWF5YmUganVzdCBmb3IgbG92ZT8=</code></sub></p>
