# EasyLSB v1 format

[Back to README](../README.md) · [简体中文](FORMAT.zh-CN.md)

## Pixel order

Start at the top-left pixel and scan each row from left to right, moving down one row at a time. Read one bit from the least significant bit of each red, green, and blue channel, in that order. Skip alpha. Assemble each byte most significant bit first and ignore any remaining bits that do not form a full byte.

The image holds `B = floor(width × height × 3 / 8)` whole bytes.

## Byte layout

| Byte offset | Contents |
| --- | --- |
| 0 | N bytes of UTF-8 text without a byte order mark |
| N | A single zero byte terminating the text. The message cannot contain U+0000. |
| N + 1 | 32 parity bytes per message block, in block order |
| B − 44 | Four ASCII bytes spelling `ELS1` |
| B − 40 | N as a little-endian 32-bit integer |
| B − 36 | CRC-32/ISO-HDLC of the text excluding the terminator, stored as a little-endian 32-bit integer |
| B − 32 | 32 parity bytes protecting the preceding 12 bytes of footer data |

## Error correction and capacity

Split the text and its terminator into blocks of up to 223 bytes. Each block uses systematic RS(255,223) over GF(256) with primitive polynomial 0x11D, generator α = 2, and first root α⁰. Shorten the final block and the footer by padding on the left with zeros before encoding and omitting the padding from the output. Each block can correct up to 16 erroneous bytes at unknown positions.

The message must be nonempty and satisfy `N + 1 + 32 × ceil((N + 1) / 223) + 44 ≤ B`. Unused bytes between the parity data and the footer remain unchanged.

## Compatibility

Tools that follow the same channel and bit order can read the plaintext up to the first zero byte. EasyLSB also requires a valid v1 footer and checks the message after error correction.
