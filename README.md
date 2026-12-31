# Langblick

**Deutsch** · [English](README.en.md)

Kostenloses Programm für die USB-Displays **upHere D92** und **AJAZZ AKP02** (9,2 Zoll, 1920 × 462), auf Deutsch, Englisch und Polnisch (Testfassung). Es zeigt Wetter, Nachrichten vom Handy, Musik, PC-Werte, 3D-Druck, Müllabfuhr und mehr, quer oder hochkant. Im Display wohnt auf Wunsch ein Haustier, und ein einfacher Modus zeigt alles in riesiger Schrift.

![Eigene Ansicht mit Uhr, Wetter, Terminen und PC-Werten](bilder/eigene.webp)

**[Testversion](https://github.com/Langblick/langblick/releases)** · **[Anleitung](ANLEITUNG.md)** · **[Fragen und Fehler](https://github.com/Langblick/langblick/issues)**

> **Testversion:** Langblick ist neu und lief bisher erst auf wenigen PCs. Es hat noch keine Signatur. Ist in Windows 11 „Smart App Control“ eingeschaltet, blockiert Windows das Installieren, Starten und Entfernen. Bitte schalte den Schutz nicht dafür aus, sondern warte auf die Version mit Signatur. Rückmeldungen sind sehr willkommen, auch wenn einfach alles läuft: [kurz schreiben](https://github.com/Langblick/langblick/issues).

## So sieht es aus

| | |
| --- | --- |
| **Wetter** mit bewegtem Himmel über deinem Ort | ![Wetteransicht mit ziehenden Wolken](bilder/wetter.webp) |
| **Haustier**, das zu deiner Musik tanzt. Sein Zuhause richtest du selbst ein | ![Eine Katze spaziert durch ihren Garten mit Häuschen und Teich](bilder/tier.webp) |
| **Neun Uhren**, digital oder mit Zeigern | ![Goldene Uhr mit Zeigern](bilder/zeiger.webp) |
| **Sonne und Mond** für deinen Ort | ![Mondphase und Sonnenbogen](bilder/mond.webp) |
| **Nachrichten** vom Android-Handy | ![Nachricht von Lena](bilder/nachricht.webp) |
| **3D-Druck** mit Restzeit und Temperaturen | ![Druckansicht mit 63 Prozent](bilder/druck.webp) |
| **Müllabfuhr** am Abend vorher | ![Papiertonne wird morgen abgeholt](bilder/tonne.webp) |
| **Regenwarnung** bis zu 60 Minuten vorher | ![Regen in etwa 25 Minuten](bilder/regen.webp) |
| **Spiele** mit FPS und Hinweis, wenn das Mikro stumm ist | ![Spieleansicht mit rotem Rand](bilder/spiel.webp) |
| **Musik** mit Titel, Cover und Video | ![Musikansicht](bilder/musik.webp) |
| **Einfacher Modus** in riesiger Schrift | ![Uhrzeit und Wetter sehr groß](bilder/einfach.webp) |

**Beide Displays gleichzeitig** gehen auch: mit demselben Bild oder jedes mit eigener Ansicht, Drehung und Helligkeit. Eins davon kannst du auch der Software vom Hersteller überlassen.

Hochkant geht auch, jede Ansicht ordnet sich dann neu an:

<img src="bilder/hoch_uhr.webp" height="420" alt="Uhr hochkant"> <img src="bilder/hoch_wetter.webp" height="420" alt="Wetter hochkant"> <img src="bilder/hoch_eigene.webp" height="420" alt="Eigene Ansicht hochkant">

## Installieren

1. Nur Windows 11: Windows-Taste drücken, „Smart App Control“ eintippen und öffnen. Mach nur weiter, wenn dort „Aus“ steht.
2. `Langblick-Setup.exe` laden und starten. Windows 10 oder 11, keine Administratorrechte nötig.
3. Windows warnt vermutlich vor einem unbekannten Programm, weil Langblick noch nicht signiert ist. Mach nur weiter, wenn du die Datei von dieser Seite hast.
4. Nach der Installation das Auge neben der Uhr anklicken, dort sind alle Einstellungen.

Nur für die CPU-Temperatur fragt Windows einmal nach Erlaubnis. Dafür wird außerdem der Treiber [PawnIO](https://pawnio.eu/) gebraucht.

## 3D-Drucker

Anycubic Kobra 3 (LAN-Modus oder Anycubic-Cloud), Bambu Lab, Prusa (PrusaLink), Klipper/Moonraker und OctoPrint. Es wird nur gelesen, nichts gesteuert. Am echten Gerät getestet ist bisher nur der Kobra 3, Rückmeldungen zu den anderen sind willkommen.

Der Weg über die Anycubic-Cloud nutzt keine offizielle Schnittstelle und kann jederzeit ausfallen. Jeder meldet sich mit seinem eigenen Konto an, der Schlüssel bleibt verschlüsselt auf dem eigenen PC.

## Selbst bauen

Doppelklick auf `bauen/bauen.cmd`. Das nutzt den Compiler, der in Windows schon steckt (.NET Framework 4), und legt `Langblick-Setup.exe` daneben. Setup, Programm und Entfernen sind dieselbe Datei.

Die Dateien unter „Releases“ baut GitHub automatisch mit `.github/workflows/bauen.yml`, die Protokolle stehen unter „Actions“.

`Lhm.cs` enthält LibreHardwareMonitorLib 0.9.6 in gepackter Form, unverändert aus der offiziellen Veröffentlichung.

## Anleitung

Wie alles geht, steht in der [Anleitung](ANLEITUNG.md). Sie ist auch im Programm dabei.

## Fehler melden

Unter [Issues](https://github.com/Langblick/langblick/issues), gern auf Deutsch. In Langblick gibt es unter „System“ den Knopf „Fehler melden“. Bitte vor dem Einfügen kurz durchlesen, hier ist alles öffentlich. Passwörter und Adressen mit geheimem Code gehören nicht hierher.

## Datenschutz

Langblick sammelt nichts über dich und braucht kein Konto. Deine Einstellungen bleiben auf deinem PC. Diese Verbindungen baut es auf:

| Wohin | Wofür | Abschaltbar |
| --- | --- | --- |
| Open-Meteo | Wetter und Regen, übertragen wird dein eingestellter Ort | keinen Ort einstellen |
| Bright Sky | Regenradar in Deutschland, übertragen wird dein Ort, auf etwa einen Kilometer gerundet | keinen Ort einstellen |
| OpenPLZ | Ort zur Postleitzahl finden, nur wenn du danach suchst | Ortsnamen statt Postleitzahl eingeben |
| GitHub | Suche nach neuen Versionen, zweimal am Tag | ja, unter „System“ |
| Cloudflare und Google | prüfen, ob das Internet funktioniert | ja, unter „Warnungen“ |
| Dein E-Mail-Anbieter | nur wenn du ein Postfach einträgst: Adresse und Passwort, zum Zählen und Anzeigen ungelesener Mails | Postfach entfernen |
| Deine Nachrichtenquelle | Schlagzeilen, voreingestellt ist die Tagesschau, auf Englisch Sky News | andere Quelle wählbar |
| Anycubic | nur, wenn du deinen Drucker über die Cloud verbindest | ja, mit „Trennen“ |
| Deine Kalender | nur, wenn du sie einträgst | ja |

Dein Handy und alle anderen 3D-Drucker spricht Langblick nur in deinem eigenen Netzwerk an. Der Schlüssel für die Anycubic-Cloud bleibt verschlüsselt auf deinem PC.

## Code signing policy

Langblick ist noch nicht signiert, eine Bewerbung bei der SignPath Foundation ist geplant. Nach einer Zusage gilt: Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Autor, Prüfung fremder Änderungen und Freigabe jeder Version: [Steffo](https://github.com/Langblick)
- Signiert wird nur, was GitHub automatisch aus diesem Quelltext gebaut hat (`.github/workflows/bauen.yml`).
- Datenschutz: Langblick überträgt nur, was oben unter „Datenschutz“ steht.

## Lizenz

Copyright (C) 2026 Steffo. Langblick ist freie Software unter der GNU General Public License, Version 3 oder später (GPL-3.0-or-later), siehe [LICENSE](LICENSE). Du darfst es nutzen, ansehen, ändern und weitergeben. Gibst du es weiter, auch verändert, muss es unter derselben Lizenz bleiben und der Quelltext dabei sein.

**Langblick ist kostenlos.** Das Original gibt es nur hier auf dieser Seite. Hast du dafür bezahlt, kam es nicht von uns.

Fremde Bestandteile stehen in [DRITTANBIETER.md](DRITTANBIETER.md).

Kostenloses privates Hobbyprojekt, ohne Garantie. Verlass dich bei wichtigen Dingen nicht allein darauf, zum Beispiel bei Unwettern oder beim 3D-Drucker. Es gehört nicht zu upHere, AJAZZ, Anycubic, Maono oder einem anderen genannten Hersteller. Beim Programmieren hat Claude geholfen, eine KI von Anthropic.
