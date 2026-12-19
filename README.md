# Slot Machine Game

A small, arcade-style slot machine built in Unity. Pick a bet, spin three reels, and see whether the symbols line up. It uses virtual credits only; there are no real-money bets or purchases.

## Gameplay preview

The project already includes this animated preview:

![Slot machine gameplay preview](SlotMachineGame/Assets/GameAssets/4tXlXs.gif)

## How to play

- Choose a bet: **10G**, **50G**, or **100G**.
- Press **Spin** or pull the on-screen lever.
- You can also press **Space** or **Enter** to spin.
- Press **Escape** to open the exit confirmation.

You start with **500G**. The bet is taken when a spin starts, and any win is added to your credits when the reels stop. Credits reset when you start a fresh game session.

### Payouts

Payouts are multiples of your selected bet:

| Result | Payout |
| --- | ---: |
| Three Sevens | 50x |
| Three Triple BARs | 25x |
| Three Bells | 10x |
| Three Cherries | 5x |
| Two Cherries | 2x |

Each reel chooses a symbol using the weights configured in the game scene, so outcomes are randomized.

## Open the project

This repository contains Unity project files in more than one folder. **Open `SlotMachineGame/` in Unity Hub** for the actual slot machine game.

1. Install **Unity 6.7.0f1** (the version recorded by the project).
2. In Unity Hub, choose **Add > Add project from disk** and select this repository's `SlotMachineGame` folder.
3. Open `Assets/SlotMachineGame.unity`.
4. Press the Play button in the editor.

The game scene is already included in the project's build settings. No separate downloadable player build is included in this repository.

## A quick look at the code

The main game logic and UI scripts are under `SlotMachineGame/Assets/GameAssets/Scripts/Core/`:

- **SlotMachineController** manages credits, bets, random results, and the spin sequence.
- **ReelController** animates one reel and lands its selected symbol in the center payline.
- **PayoutCalculator** evaluates three-of-a-kind and the Cherry pair.
- **SlotUIManager** updates the HUD, bet buttons, status messages, and exit confirmation.
- **SlotSymbolData** holds each symbol's weight and payout values.

Symbol weights and the scene's UI/reel references are configured in `Assets/SlotMachineGame.unity`.

## Project check

The active scene and its controller, reel, and UI references are present, and the code diagnostics available in this workspace reported no script errors during this review. There are no automated gameplay tests in the repository, so payout changes and scene edits should be tried in Play mode. Symbol data is configured in the scene; keep every catalog entry assigned, since the game does not validate each entry at runtime.

One small repository quirk: there is also a Unity starter project at the repository root. Open the nested `SlotMachineGame/` project when you want to run the game.
