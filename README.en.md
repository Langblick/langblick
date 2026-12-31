# Langblick

[Deutsch](README.md) · **English**

Free Windows program for the USB displays **upHere D92** and **AJAZZ AKP02** (9.2 inch, 1920 × 462), in English, German and Polish (draft). It shows weather, phone messages, music, PC values, 3D prints, bin collection and more, in landscape or portrait. A pet can live in the display, and a simple mode shows everything in huge letters.

![Custom view with clock, weather, events and PC values](bilder/eigene.webp)

**[Test version](https://github.com/Langblick/langblick/releases)** · **[Guide](GUIDE.md)** · **[Questions and bugs](https://github.com/Langblick/langblick/issues)**

> **Test version:** Langblick is new and has only run on a few PCs so far. It is not signed yet. If “Smart App Control” is turned on in Windows 11, Windows blocks installing, starting and removing it. Please don't turn the protection off for this, wait for the signed version instead. Feedback is very welcome, even if everything simply works: [drop a line](https://github.com/Langblick/langblick/issues).

## What it looks like

The pictures show the German version. You can switch the language in the program.

| | |
| --- | --- |
| **Weather** with a moving sky over your town | ![Weather view with drifting clouds](bilder/wetter.webp) |
| **Pet** that dances to your music. You furnish its home | ![A cat walks through its garden with a little house and a pond](bilder/tier.webp) |
| **Nine clocks**, digital or with hands | ![Golden clock with hands](bilder/zeiger.webp) |
| **Sun and moon** for your location | ![Moon phase and path of the sun](bilder/mond.webp) |
| **Messages** from your Android phone | ![Message from Lena](bilder/nachricht.webp) |
| **3D print** with time left and temperatures | ![Print view at 63 percent](bilder/druck.webp) |
| **Bin collection** the evening before | ![Paper bin is collected tomorrow](bilder/tonne.webp) |
| **Rain warning** up to 60 minutes ahead | ![Rain in about 25 minutes](bilder/regen.webp) |
| **Games** with FPS and a hint when your mic is muted | ![Games view with a red border](bilder/spiel.webp) |
| **Music** with title, cover and video | ![Music view](bilder/musik.webp) |
| **Simple mode** in huge letters | ![Time and weather in very large letters](bilder/einfach.webp) |

**Both displays at once** work too: with the same picture, or each with its own view, rotation and brightness. You can also leave one of them to the manufacturer's software.

Portrait works as well, every view then rearranges itself:

<img src="bilder/hoch_uhr.webp" height="420" alt="Clock in portrait"> <img src="bilder/hoch_wetter.webp" height="420" alt="Weather in portrait"> <img src="bilder/hoch_eigene.webp" height="420" alt="Custom view in portrait">

## Install

1. Windows 11 only: press the Windows key, type “Smart App Control” and open it. Only continue if it says “Off”.
2. Download and start `Langblick-Setup.exe`. Windows 10 or 11, no administrator rights needed.
3. Windows will probably warn about an unknown program, because Langblick is not signed yet. Only continue if you got the file from this page.
4. After the installation, click the eye next to the clock. All settings are there.

Windows asks for permission once, only for the CPU temperature. That also needs the [PawnIO](https://pawnio.eu/) driver.

## 3D printers

Anycubic Kobra 3 (LAN mode or Anycubic cloud), Bambu Lab, Prusa (PrusaLink), Klipper/Moonraker and OctoPrint. Langblick only reads, it never controls anything. Only the Kobra 3 has been tested on a real device so far, feedback on the others is welcome.

The Anycubic cloud route uses no official interface and may stop working at any time. Everyone signs in with their own account, the key stays encrypted on your own PC.

## Build it yourself

Double-click `bauen/bauen.cmd`. It uses the compiler that is already part of Windows (.NET Framework 4) and puts `Langblick-Setup.exe` next to it. Setup, program and removal are the same file.

GitHub builds the files under “Releases” automatically with `.github/workflows/bauen.yml`, the logs are under “Actions”.

`Lhm.cs` contains LibreHardwareMonitorLib 0.9.6 in packed form, unchanged from the official release.

## Report a problem

Under [Issues](https://github.com/Langblick/langblick/issues), in English or German. In Langblick, “System” has a “Report a problem” button. Please read the text through before you paste it, everything here is public. Passwords and addresses with a secret code don't belong here.

## Privacy

Langblick collects nothing about you and needs no account. Your settings stay on your PC. It makes these connections:

| Where | What for | Can be turned off |
| --- | --- | --- |
| Open-Meteo | weather and rain, sends the location you set | set no location |
| Bright Sky | rain radar in Germany, sends your location rounded to about one kilometre | set no location |
| OpenPLZ | finds the town for a postcode, only when you search for one | enter the name of the town instead |
| GitHub | looks for new versions, twice a day | yes, under “System” |
| Cloudflare and Google | check whether the internet works | yes, under “Warnings” |
| Your email provider | only if you add a mailbox: address and password, to count and show unread emails | remove the mailbox |
| Your news source | headlines, preset is Sky News, in German Tagesschau | choose another source |
| Anycubic | only if you connect your printer through the cloud | yes, with “Disconnect” |
| Your calendars | only if you enter them | yes |

Langblick talks to your phone and all other 3D printers only inside your own network.

## Code signing policy

Langblick is not signed yet, an application to the SignPath Foundation is planned. Once accepted: Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Author, reviewer of outside changes and approver of every release: [Steffo](https://github.com/Langblick)
- Only files that GitHub built automatically from this source code are signed (`.github/workflows/bauen.yml`).
- Privacy: this program only transfers what is listed under “Privacy” above.

## Licence

Copyright (C) 2026 Steffo. Langblick is free software under the GNU General Public License, version 3 or later (GPL-3.0-or-later), see [LICENSE](LICENSE). You may use, study, change and share it. If you pass it on, changed or not, it must stay under the same licence and include the source code.

**Langblick is free of charge.** The original is only available on this page. If you paid for it, it did not come from us.

Third-party parts are listed in [DRITTANBIETER.md](DRITTANBIETER.md).

Free private hobby project, without warranty. Don't rely on it alone for important things, for example storms or your 3D printer. It is not affiliated with upHere, AJAZZ, Anycubic, Maono or any other manufacturer mentioned. Claude, an AI by Anthropic, helped with the programming.
