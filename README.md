# 🎛️ NestDeck V3

> **Turn your Google Nest Hub, smart display, tablet, or phone into a powerful, local touch controller for your PC.**  
> Completely open-source, cross-platform (Windows, macOS, Linux), and 100% cloud-independent.

---

## ✨ What is NestDeck?

NestDeck transforms smart displays (Google Nest Hub, Nest Hub Max) and touch devices (iPads, Android tablets, smartphones) into interactive, tactile control decks for your computer — without expensive proprietary hardware.

Control your stream in OBS, adjust individual application volumes with smooth touch sliders, trigger complex keyboard macros, launch apps/URLs, and monitor real-time CPU/GPU hardware stats right from your desk display.

---

## 🚀 Key Features

- 🔒 **100% Local & Private:** Runs entirely on your local machine and LAN. No cloud accounts, subscriptions, or external servers.
- 💻 **Cross-Platform:** Native support for Windows 10/11, macOS (Apple Silicon & Intel), and Linux (X11 & Wayland).
- 📺 **Zero-Config Google Cast:** Automatic mDNS local discovery connects to your Google Nest Hub in one click.
- 📱 **Universal Web Remote (PWA):** Scan a local QR code to turn any iPad, tablet, or phone into an offline touchscreen deck.
- 🎚️ **Two-Way Audio Mixer:** Touch faders to control master volume and individual app levels (Discord, Spotify, Games).
- 🎥 **OBS Studio Integration:** Seamless bidirectional control for scenes, recording, streaming, and mute toggles.
- 📊 **Live Hardware Telemetry:** Dynamic sparkline graphs for CPU/GPU temperatures, clocks, and RAM usage.
- 🎨 **Visual Drag-and-Drop Editor:** Built-in offline deck designer with Lucide vector icons, custom GIFs, and visual shortcut recording.
- 🔄 **V2 Backward Compatible:** Effortlessly import and migrate your existing legacy NestDeck V2 decks.

---

## 🏗️ Architecture

```
NestDeckV3/
├── src/
│   ├── NestDeck.Core/        # V3 Schema, Action Runner, V2 Migration, Local Storage
│   ├── NestDeck.Platform/    # OS Abstraction (Windows SendInput, Mac osascript, Linux xdotool)
│   ├── NestDeck.Cast/        # mDNS discovery, CastV2 TLS socket (port 8009) & custom channel
│   ├── NestDeck.Server/      # Embedded Kestrel web server, REST API, WebSocket hub, Web UI
│   └── NestDeck.App/         # Host launcher and desktop runner
├── tests/
│   └── NestDeck.Tests/       # xUnit automated tests
└── NestDeck.sln
```

---

## 🏁 Getting Started

### Prerequisites
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)

### Run Locally
```bash
# Clone the repository
git clone https://github.com/achinita/NestDeckV3.git
cd NestDeckV3

# Build and run the server
dotnet run --project src/NestDeck.App
```

Once running:
- **Deck Editor**: Open [http://localhost:5200/editor](http://localhost:5200/editor) in your browser.
- **Touch Deck**: Open [http://localhost:5200/deck](http://localhost:5200/deck) on your PC, iPad, tablet, or phone.
- **Cast Receiver**: Connect your Google Nest Hub directly from the Editor.

---

## 📄 License
MIT License. Open source and free for everyone.
