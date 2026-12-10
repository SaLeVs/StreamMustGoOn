<p align="center">
  <img src="Docs/readme/logo.png" alt="Stream Must Go On" width="420">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Unity-6000.3.7f1-black?logo=unity" alt="Unity">
  <img src="https://img.shields.io/badge/Platform-PC-c0081b" alt="Platform">
  <img src="https://img.shields.io/badge/Netcode-for%20GameObjects%202.10-orange" alt="Netcode">
  <img src="https://img.shields.io/badge/Voice-Vivox-8a2be2" alt="Vivox">
  <img src="https://img.shields.io/badge/Render-URP%2017-blue" alt="URP">
  <img src="https://img.shields.io/badge/Players-1%E2%80%934%20co--op-green" alt="Players">
</p>

<p align="center"><b>A first-person co-op horror game where the show can't stop — not even with a monster loose in the theater.</b></p>

---

## 🎬 Welcome to Stream Must Go On!

**Stream Must Go On** is a multiplayer co-op horror game for up to **4 players**, built with **Unity 6** by **JAF Studios** as a final-year project (TCC) at PUC.

You are streamers trapped in an abandoned theater. The stream is live, the chat is watching, and something is lurking in the hallways. To get out alive, the group has to **complete missions, film what the audience wants to see and fill the audience bar** — all without drawing the monster's attention.

<p align="center">
  <img src="Docs/readme/menu.png" alt="Main menu in the dressing room" width="85%">
</p>

---

## 🎮 Core Mechanics

### 📹 Audience & Recording
- **Your camera is your weapon**: aiming at curious objects, at the monster or even at a fallen teammate earns audience
- **Red eye**: shows that an object has already paid out audience for you
- **Audience bar**: shared by the whole group; once full, it unlocks the escape
- **Outline on aim**: items worth audience light up when they are in your line of sight

### 💬 Live Chat
- The chat reacts to what you film, to what happens and to silence (`ChatDirector`, `ChatTrigger`, `ChatIdleWatcher`)
- **Volume scales with the audience**: ten viewers don't type like a thousand
- **Priority queue**: a useful hint never waits behind six jokes about a chair
- **Line pools** stored in ScriptableObjects, with viewer personalities

### 💸 Donations
- Viewer requests arrive as donations: **film the monster for 5 s**, **speak into the mic**…
- Read aloud with **TTS** (`DonationTTSManager`), with state synced over the network (`DonationManager`)

### 🧩 Missions & Puzzles
Each match draws missions scattered around the theater:

| Mission | Puzzle |
|---|---|
| **Misplaced Boxes** | Put each box on the right totem, guided by symbols (`ItemSlotPuzzleManager`) |
| **Fix the Sound** | Timing-based *skill check* minigame (`MinigamePuzzleManager`) |
| **Exhaust Fan** | Rotate the pipes until the circuit is closed (`PipesPuzzleManager`) |
| **Let There Be Light** | Balance the room's lamps (`LampsPuzzleManager`) |
| **Main Mission** | Film the monster on stage from the mark on the floor (`MainMission`) |
| **Escape** | With missions done and the audience maxed out, open the escape doors |

### 🔦 Survival
- **Battery-powered flashlight**: batteries scattered around the dressing rooms refill the bar
- **Slot-based inventory**, item swapping and mission items bound to their owner
- **Running tires you out** (stamina + heavy breathing); **crouching** gets you through vents and keeps you quiet
- **Physical doors** the group can close to slow the monster down
- **Ragdoll deaths** and a **spectator mode** that follows the aim of living teammates

---

## 👹 The Monster

The monster's AI runs on a custom **Hierarchical State Machine (HSM)** in `Scripts/Monster/HSM`, with sequential and parallel phases and chained transitions.

```
MonsterRoot
├── Roaming   ──  Wander · Sabotage
├── Alert     ──  Investigate · Search
└── Hunt      ──  Chase · Attack
```

### Perception
- **Sight** (`VisionSensor`) with a view cone and line of sight
- **Hearing** (`HearingSensor`) wired to a **noise bus** (`NoiseBus`): footsteps, mic voice, flashlight, doors, impacts and interactions all make noise
- **Awareness levels**: `Unaware` → `Suspicious` → `Alerted`

### Behavior
- **Sabotage**: cuts the lights (only emergency lights stay on) and messes with doors
- **Forces doors open**, climbs pallets and crates on the NavMesh and patrols by sectors
- **Lures** (`MonsterLure`): noisy puzzles and lights pull the monster closer
- **VHS glitch** on screen when it is nearby (`VHSGlitchController`)

---

## 🎯 Gameplay

### Game Flow
1. **Bootstrap**: pick your name and test your microphone (`MicSetup`)
2. **Main menu** in a 3D dressing room: Online, Local, Options, Tutorial and Credits
3. **Lobby**: the group joins by code (online) or IP/port (LAN) and signs the contract on the **ready board**
4. **Match**: theater rooms are randomized, missions are handed out and the stream goes live
5. **End**: once everyone has escaped or died, all players move together to the **Win** or **Lose** screen, filmed by a VHS security camera

### Scenes

| Scene | Purpose |
|---|---|
| `Bootstrap` | Player name |
| `MicSetup` | Microphone test and volume |
| `Netbootstrap` | Services and network startup |
| `MainMenu` | World Space menu |
| `Lobby` | Waiting room and contract |
| `Game` | The match |
| `Game0_Tutorial` | Chat-guided tutorial |
| `Win` / `Lose` | End screens |

### Controls

| Key | Action |
|---|---|
| `WASD` | Move |
| `Shift` | Run |
| `Ctrl` | Crouch |
| `Mouse` | Look / aim the camera |
| `Left click` | Interact / use item |
| `F` | Flashlight |
| `1`–`4` | Inventory slots |
| `C` | Show/hide chat |
| `V` | Show/hide missions |
| `B` | Show donation requests |
| `Esc` | Pause |

---

## 🌐 Networking

### Two Connection Modes
#### 1. **Online (Unity Relay + Lobby)**
- Host-client architecture with **Unity Relay** for NAT traversal
- Join by **room code** through **Unity Lobby**
- Unity anonymous authentication

#### 2. **LAN (direct IP)**
- Connect by IP and port, **with no external services required**
- Built for university networks with blocked outbound traffic

### Synchronization
- **Netcode for GameObjects 2.10**, server-authoritative on the host
- `NetworkVariable`s for mission, light, audience and donation state
- **Named messages** for kickable props (cups and popcorn) without paying for a `NetworkObject` per prop
- Guards against scene-object pose bugs on clients (`InScenePoseGuard`)
- Aim synced for spectators (`PlayerViewSync`)

### 🎙️ Proximity Voice Chat
- **Vivox** positional channel: players far away, behind a wall or in another room sound different
- **Steam Audio** for occlusion and transmission through walls
- The monster **hears** your voice: talking loudly has a price
- Voice indicator above each player's head and on their player card

---

## 🛠️ Technical Stack

### Unity & Packages
- **Unity** 6000.3.7f1 (Unity 6) with **URP** 17.3
- **Netcode for GameObjects** 2.10 · **Multiplayer Services** 2.0 (Relay + Lobby)
- **Vivox** 16.11 · **Input System** 1.18 · **Cinemachine** 3.1
- **AI Navigation** 2.0 (NavMesh) · **ProBuilder** 6.0 · **Timeline**
- **Multiplayer Play Mode** and **Multiplayer Tools** for local testing

### Third-Party Assets
- **Steam Audio** — spatial audio and occlusion
- **Odin Inspector** — custom editors and inspectors
- **Quick Outline** — item outlines
- **Kevin Iglesias** — animations
- **vFolders**, **Sortify**, **Hierarchy Focused Debug Console** — editor tools

---

## 📁 Project Structure

```
Assets/
├── Scripts/
│   ├── Audience/        # Audience bar and escape
│   ├── Audio/           # Voice, audio zones, donation TTS
│   ├── Components/      # Perception (noise/vision), chat, sound, utilities
│   ├── Missions/        # Missions, donations and puzzles (pipes, lamps, boxes, minigame)
│   ├── Monster/         # Monster AI, HSM and sabotage
│   ├── MonsterLure/     # What attracts the monster
│   ├── Network/         # Relay, Lobby, LAN, Vivox, session
│   ├── Objects/         # Doors, flashlight, items, kickable props, mirrors
│   ├── Player/          # Movement, camera, inventory, ragdoll, spectator, chat
│   ├── Rooms/           # Room randomization
│   ├── Systems/         # Ready board, scenes, fades, spawning
│   └── Ui/              # HUD, menus, end screens, UI sounds
├── Scenes/              # Game scenes
├── Prefabs/             # Reusable game objects
├── Scriptable_objects/  # Items, sounds, chat lines, donations
├── Tutorial/            # Everything tutorial-related, kept apart from the game
├── LevelDesign/ · GYM/  # Level design toolkit and test scenes
└── ...
```

---

## 🚀 Getting Started

### Prerequisites
- **Unity 6000.3.7f1**
- A **Unity Gaming Services** account (for online mode and voice chat)

### Setup
1. Clone the repository
   ```powershell
   git clone https://github.com/SaLeVs/TCCPuc.git
   ```
2. Open the folder in **Unity Hub** with version 6000.3.7f1
3. In **Project Settings → Services**, link the project to your organization and enable **Relay**, **Lobby** and **Vivox**
4. Open `Assets/Scenes/Bootstrap.unity` and press **Play**
5. To test with several players in the Editor, use **Multiplayer Play Mode** (*Window → Multiplayer Play Mode*)

> No internet? Use the menu's **LOCAL** mode: one player hosts and the others join by IP.

---

## 👥 The Cast — JAF Studios Team

Developed as a **final-year project (TCC)** at **PUC**.

| Name | Role | Contributions | GitHub |
|---|---|---|---|
| **Camille Cardoso Regel** | Game Artist · Game Designer | UI/UX, environment texturing, level design, game design | [@camisolinha](https://github.com/camisolinha) |
| **Guilherme Alves** | Game Programmer | Programming, level design, game design | [@SaLeVs](https://github.com/SaLeVs) |
| **Igor Ityanagui de Andrade** | 3D Artist · Game Designer | 3D environment modeling, game design, level design, QA | [@aaaquerodormir](https://github.com/aaaquerodormir) |
| **Jorge Matos Machado dos Santos** | Character Designer · Animator | Character design, character texturing, animation | [@TUTUJOOJ](https://github.com/TUTUJOOJ) |

---

## 🙏 Acknowledgments

- Unity Technologies for Netcode, Unity Gaming Services and Vivox
- Valve for Steam Audio
- The authors of the assets used in this project
- Our professors, advisors and everyone who playtested the builds

---

<p align="center"><b>The stream is already live. Don't keep the chat waiting. 🔴</b></p>
