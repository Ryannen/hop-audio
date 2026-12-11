// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Donation addresses and their pixel-art coins.
static class Donate {
  public const string Bitcoin = "bc1p35se8j2ldvltu6j7d5dgz9h8f7hflrm4mnueqej3t9uvhgymptkqe29rdu";
  public const string Lightning = "lno1zrxq8pjw7qjlm68mtp7e3yvxee4y5xrgjhhyf2fxhlphpckrvevh50u0qw39sjmsd7z2l3gla76suc2fz3yzcswql4gzakz7rryy4uvxa3a7sqsz3ya0tg4lmgkuxnq53y9jf0a480mjkcc6x74cjdjcnnuefhv735fqqv6t96j3y3f5mlf0p0ps077uawl9m24lp8xdxrlgucexx0pr27vs2xu7r0a5t0mks2ekgynrycw43uef3fdfq0kyq4p6w57tkx7mupz0zthw9mrx7yzc5janpscsu7ts2ry3upv45qqsnzt54kdke7z97l6erjlwatkjz5";

  static readonly string[] BitcoinArt = {
    ".....oooooo.....",
    "...ooOOOOOOoo...",
    "..oOhhOOOOOOOo..",
    ".oOhOOwOwOOOOOo.",
    ".oOhOwwwwwOOOOo.",
    "oOhOOwwOOwwOOOso",
    "oOOOOwwOOwwOOOso",
    "oOOOOwwwwwOOOOso",
    "oOOOOwwwwwwOOOso",
    "oOOOOwwOOwwOOOso",
    "oOOOOwwOOwwOOOso",
    ".oOOOwwwwwOOOso.",
    ".oOOOOwOwOOOsso.",
    "..oOOOOOOOOsso..",
    "...ooOOOsssoo...",
    ".....oooooo....." };
  static readonly string[] LightningArt = {
    ".....pppppp.....",
    "...ppPPPPPPpp...",
    "..pPHHPPPPPPPp..",
    ".pPHPPPPyyyPPPp.",
    ".pPHPPPyyyPPPPp.",
    "pPHPPPyyyPPPPPSp",
    "pPPPPyyyyPPPPPSp",
    "pPPPyyyyyyyyPPSp",
    "pPPPPPPyyyyPPPSp",
    "pPPPPPyyyyPPPPSp",
    "pPPPPPyyyPPPPPSp",
    ".pPPPyyyPPPPPSp.",
    ".pPPPyyPPPPPSSp.",
    "..pPyPPPPPPSSp..",
    "...ppPPPSSSpp...",
    ".....pppppp....." };

  static Color Ink(char c) {
    switch (c) {
      case 'o': return Color.FromRgb(0x8A, 0x45, 0x0B); case 'O': return Color.FromRgb(0xF7, 0x93, 0x1A); case 'h': return Color.FromRgb(0xFF, 0xD0, 0x8A); case 's': return Color.FromRgb(0xD6, 0x74, 0x0C); case 'w': return Colors.White;
      case 'p': return Color.FromRgb(0x3B, 0x1F, 0x8C); case 'P': return Color.FromRgb(0x7B, 0x4D, 0xFF); case 'H': return Color.FromRgb(0xC3, 0xAE, 0xFF); case 'S': return Color.FromRgb(0x5C, 0x33, 0xD6); case 'y': return Color.FromRgb(0xFF, 0xE1, 0x4D);
      default: return Colors.Transparent;
    }
  }
  public static BitmapSource Coin(bool lightning) {
    var art = lightning ? LightningArt : BitcoinArt; var px = new byte[16 * 16 * 4];
    for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { var c = Ink(art[y][x]); c.R = c.G = c.B = (byte)(c.R * 0.3 + c.G * 0.59 + c.B * 0.11); int i = (y * 16 + x) * 4; px[i] = c.B; px[i + 1] = c.G; px[i + 2] = c.R; px[i + 3] = c.A; }
    return BitmapSource.Create(16, 16, 96, 96, PixelFormats.Bgra32, null, px, 16 * 4);
  }
}
