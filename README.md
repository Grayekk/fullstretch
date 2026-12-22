<p align="center"><img src="docs/icon.png" width="96" alt="FullStretch"></p>

<h1 align="center">FullStretch</h1>

<p align="center">
  <b>Gra w oknie rozciągnięta na cały ekran – 4:3, 5:4, 16:10 albo z czarnymi pasami</b><br>
  <i>Windowed games stretched to the full screen – 4:3, 5:4, 16:10, or with black bars</i>
</p>

<p align="center">
  <a href="../../releases/latest"><img src="https://img.shields.io/github/v/release/Grayekk/fullstretch?label=release&color=FF7F4A" alt="Release"></a>
  <a href="../../releases"><img src="https://img.shields.io/github/downloads/Grayekk/fullstretch/total?color=FF7F4A" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows" alt="Windows 10 | 11">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-lightgrey" alt="MIT"></a>
</p>

<p align="center">
  <a href="../../releases/latest/download/FullStretch.zip"><img src="https://img.shields.io/badge/%E2%AC%87%20Pobierz%20%C2%B7%20Download-FullStretch.zip-FF7F4A?style=for-the-badge" alt="Pobierz / Download FullStretch.zip"></a>
</p>

<p align="center">
  <img src="docs/main.png" width="720" alt="Okno FullStretch: lista otwartych gier z ikonami, wybór obrazu rozciągniętego albo z czarnymi pasami, proporcje, rozdzielczość i mapka monitorów">
</p>

<p align="center">
  🇵🇱 <a href="#-polski"><b>Polski</b></a> &nbsp;·&nbsp; 🇬🇧 <a href="#-english"><b>English</b></a>
</p>

---

## 🇵🇱 Polski

Chcesz grać na rozciągniętym 4:3, ale gra działa w oknie? **FullStretch** zdejmuje z okna ramkę, rozciąga je na cały
ekran i pilnuje, żeby tak zostało. Po wyjściu z gry pulpit wraca do normy.

- 🖥️ **Rozciągnięty albo z pasami** – wypełnia cały ekran lub zostawia czarne pasy po bokach
- 💾 **Osobne ustawienia dla każdej gry** – zapisujesz raz, wczytują się same
- 🎯 **Wybór monitora** – klikasz go na mapce, a gra się tam przenosi
- 🪶 **Lokalnie i prywatnie** – bez kont, bez internetu, bez telemetrii; darmowy i open source

### 📥 Instalacja

1. Pobierz [**`FullStretch.zip`**](../../releases/latest/download/FullStretch.zip) i wypakuj w stałe miejsce.
2. Uruchom `FullStretch.exe`. Niczego nie trzeba instalować.

Masz już [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)? Wystarczy
[`FullStretch-lite.exe`](../../releases/latest/download/FullStretch-lite.exe) (~300 KB).

> [!NOTE]
> Plik nie jest podpisany certyfikatem, więc SmartScreen może pokazać „Nieznany wydawca” →
> **Więcej informacji → Uruchom mimo to**.

### 🚀 Jak zacząć

1. W grze ustaw tryb **okienkowy**.
2. Wybierz grę z listy, a potem obraz, proporcje i rozdzielczość.
3. Kliknij **Uruchom** albo wciśnij **Ctrl + Alt + F** w grze. Ten sam skrót wyłącza tryb.

Jeśli gra ma własny wybór rozdzielczości, ustaw w niej tę samą co w programie.

### ✨ Co potrafi

| | |
|---|---|
| 🖼️ **Obraz** | rozciągnięty na cały ekran (skaluje karta graficzna) albo czarne pasy bez zmiany rozdzielczości monitora |
| 📐 **Proporcje** | 4:3, 5:4, 16:10 i 16:9, w rozdzielczościach, które obsługuje Twój monitor |
| 🎮 **Lista okien** | z ikonami programów; gry ze Steama, Epic Games, Riot i innych są na górze |
| 💾 **Zapisane** | obraz, monitor i opcje osobno dla każdej gry; zmienisz je też, gdy gra jest wyłączona |
| ⚡ **Autostart** | włącza się sam po kilku sekundach w oknie gry (FullStretch musi być uruchomiony) |
| 🖱️ **Kursor** | nie ucieka na inne monitory; klawisz **Windows** go uwalnia, kliknięcie w grę blokuje znowu |
| 🪟 **Porządek** | okna przestawione przez zmianę rozdzielczości wracają na swoje miejsca |
| 🎨 **Wygląd** | ciemny albo jasny tryb i 8 kolorów: czerwony, pomarańczowy, żółty, zielony, niebieski, indygo, fioletowy, biały |
| 🛟 **Awaryjnie** | pulpit wraca do normy po zamknięciu gry i po awarii programu; jest też przycisk *Przywróć ustawienia monitorów* |

<table>
  <tr>
    <td align="center" valign="top"><img src="docs/saved.png" width="420" alt="Zakładka Zapisane: trzy gry, każda z własnymi ustawieniami obrazu"><br><sub>Zapisane – każda gra po swojemu</sub></td>
    <td align="center" valign="top"><img src="docs/active.png" width="420" alt="Ekran włączonego trybu: ikona gry, ustawienia i przycisk Wyłącz i przywróć pulpit"><br><sub>Włączony tryb</sub></td>
  </tr>
</table>

<p align="center"><img src="docs/colors.png" alt="FullStretch w ośmiu wersjach: ciemny tryb w kolorze pomarańczowym, zielonym, niebieskim i fioletowym, jasny w czerwonym, żółtym, indygo i czarnym"><br><sub>Kolor i tryb – przycisk <i>Wygląd</i></sub></p>

<details><summary>❓ Dlaczego ekran mruga przy włączaniu?</summary>

W trybie rozciągniętym monitor na czas gry zmienia rozdzielczość, np. na 1920 × 1440. Gra rysuje wtedy obraz 4:3,
a karta graficzna rozciąga go na cały ekran. Dzięki temu nie dochodzi opóźnienie od przechwytywania obrazu, a kursor
trafia tam, gdzie celujesz. Tryb z czarnymi pasami nie zmienia rozdzielczości, więc nic nie mruga.

</details>

<details><summary>🔧 Coś nie działa?</summary>

- **Widać pasy mimo rozciągania** – w Panelu sterowania NVIDIA lub w ustawieniach AMD wybierz skalowanie „Pełny ekran”.
- **Gra działa jako administrator** – FullStretch też musi; pokaże wtedy odpowiedni przycisk.
- **Gra sama zmienia rozmiar okna** – sprawdź, czy ma ustawiony tryb okienkowy, a nie pełnoekranowy.
- **Anti-cheat** – program nie wstrzykuje niczego do gry; zmienia tylko jej okno i rozdzielczość monitora. Nie ma jednak
  gwarancji, jak zareaguje konkretne zabezpieczenie.

Program jest nowy, sprawdzony na Windows 11 na oknach testowych. Napisz w [Issues](../../issues), jak działa z Twoją grą.

</details>

<details><summary>🔒 Prywatność i pliki</summary>

FullStretch **nie łączy się z internetem**. Zapisuje jeden plik: `%APPDATA%\FullStretch\settings.json` (ustawienia gier).
Odinstalowanie: usuń program i ten folder.

</details>

<details><summary>🛠️ Budowanie ze źródeł</summary>

Wymagany [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0):

```powershell
git clone https://github.com/Grayekk/fullstretch
cd fullstretch
dotnet run --project src

# samodzielny FullStretch.exe
dotnet publish src -c Release -p:SelfContained=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

</details>

---

## 🇬🇧 English

Want stretched 4:3, but your game runs in a window? **FullStretch** removes the window frame, stretches the game to the
full screen and keeps it there. When you quit the game, your desktop goes back to normal.

- 🖥️ **Stretched or with bars** – fill the whole screen or keep black bars on the sides
- 💾 **Separate settings for each game** – save once, they load by themselves
- 🎯 **Pick the monitor** – click it on the map and the game moves there
- 🪶 **Local and private** – no accounts, no internet, no telemetry; free and open source

> [!NOTE]
> The app's interface is currently in Polish only.

### 📥 Install

1. Download [**`FullStretch.zip`**](../../releases/latest/download/FullStretch.zip) and unpack it somewhere permanent.
2. Run `FullStretch.exe`. There is nothing to install.

Already have the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)?
[`FullStretch-lite.exe`](../../releases/latest/download/FullStretch-lite.exe) (~300 KB) is enough.

The file isn't code-signed, so SmartScreen may say “Unknown publisher” → **More info → Run anyway**.

### 🚀 Getting started

1. Set the game to **windowed** mode.
2. Pick it from the list, then choose the picture (*Rozciągnięty* = stretched, *Czarne pasy* = black bars), aspect ratio
   and resolution.
3. Click **Uruchom** (Start) or press **Ctrl + Alt + F** in the game. The same shortcut turns it off.

If the game has its own resolution setting, use the same one as in the app.

### ✨ What it does

| | |
|---|---|
| 🖼️ **Picture** | stretched to the full screen (scaled by the graphics card) or black bars without changing the monitor's resolution |
| 📐 **Aspect ratios** | 4:3, 5:4, 16:10 and 16:9, in the resolutions your monitor supports |
| 🎮 **Window list** | with app icons; games from Steam, Epic Games, Riot and others come first |
| 💾 **Saved** | picture, monitor and options for each game; editable even when the game isn't running |
| ⚡ **Auto-start** | turns on after a few seconds in the game window (FullStretch has to be running) |
| 🖱️ **Cursor** | stays off your other monitors; the **Windows** key frees it, a click in the game locks it again |
| 🪟 **Tidy** | windows moved around by the resolution change return to their places |
| 🎨 **Look** | dark or light mode and 8 colors: red, orange, yellow, green, blue, indigo, violet, white |
| 🛟 **Safety net** | the desktop recovers when the game closes or the app crashes; there is also a *restore monitor settings* button |

<p align="center"><img src="docs/colors.png" alt="FullStretch in eight looks: dark mode in orange, green, blue and violet, light mode in red, yellow, indigo and black"><br><sub>Color and mode – the <i>Wygląd</i> (Look) button</sub></p>

<details><summary>❓ Why does the screen flicker when it turns on?</summary>

In stretched mode the monitor changes its resolution while you play, e.g. to 1920 × 1440. The game then draws a 4:3
picture and the graphics card stretches it to the full screen. That avoids the delay of capturing the picture, and the
cursor lands where you aim. Black bars mode doesn't change the resolution, so nothing flickers.

</details>

<details><summary>🔧 Something's wrong?</summary>

- **Bars in stretched mode** – choose “Full-screen” scaling in the NVIDIA Control Panel or AMD settings.
- **The game runs as administrator** – FullStretch has to as well; it will show a button for that.
- **The game keeps resizing its window** – make sure it is set to windowed, not full-screen.
- **Anti-cheat** – nothing is injected into the game; the app only changes its window and the monitor's resolution.
  There is still no guarantee how a particular anti-cheat will react.

The app is new and has been tested on Windows 11 with test windows. Let me know in [Issues](../../issues) how it works with your game.

</details>

<details><summary>🔒 Privacy & files</summary>

FullStretch **never connects to the internet**. It writes one file: `%APPDATA%\FullStretch\settings.json` (game settings).
To uninstall, delete the app and that folder.

</details>

<details><summary>🛠️ Build from source</summary>

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0):

```powershell
git clone https://github.com/Grayekk/fullstretch
cd fullstretch
dotnet run --project src
```

</details>

---

FullStretch nie jest powiązany z Microsoft, NVIDIA, AMD ani twórcami gier · FullStretch is not affiliated with Microsoft,
NVIDIA, AMD or any game developer. Gry na zrzutach ekranu są wymyślone · The games in the screenshots are fictional.

[MIT License](LICENSE) © 2026 Grayekk
