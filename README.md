# [![Abiotic Editor | Save editor for Abiotic Factor](.github/lab.svg)](https://christophervr.github.io/AbioticEditor/)

<div align="center">

**[Download][download]** · **[Browser][app]** · **[Guide][guide]** · **[Screenshots][tour]**

</div>

Abiotic Editor is a free, fan-made save editor for **Abiotic Factor**. Restock your backpack, fix a stuck quest or move your whole base to another world. Your saves stay on your computer.

- **[Desktop][download]** finds your saves and supports Game Pass, transfers, plugins and 3D game models. Available for Windows, Linux, Steam Deck and macOS.
- **[Browser][app]** opens a folder or zip with no installation. You can edit players and worlds, and preview your base with boxes for the pieces.

> [!TIP]
> Close the game or stop the server and **copy your world folder** before editing. The editor keeps one rolling `.bak` backup when it writes directly to a file.

## <img src="docs/public/pack.svg" width="26" alt=""> Your first edit

1. Choose **Open offline editor** on desktop and select a world. In the browser, open your save folder or a zip.
2. Pick a player, open **Inventory** and select a backpack slot. Search for an item and set its quantity.
3. Choose **SAVE**. If you see **EXPORT**, use it before closing the tab. Copy the edited files from the downloaded zip back into your save folder.
4. Start the game and check your backpack.

[Find your saves][start] · [Tour the desktop app][desktop] · [Follow the browser walkthrough][browser]

[![The inventory screen with equipment slots, a backpack and a searchable item catalogue](docs/public/screenshots/11-player-inventory.png)][desktop]

## <img src="docs/public/cube.svg" width="26" alt=""> Take your base with you

Select a base, choose another region or world and preview the landing spot. The placement bar warns you if pieces would float, clip into a wall or hang over a drop. Crates and benches keep their contents. You can also save a base to a file to keep or share.

[![Choosing the destination for a base in the 3D placement view](docs/public/screenshots/62-base-place-3d.png)][move]

[Move a whole base][move] · [Explore the 3D view][3d] · [Transfer just the items][transfer]

<details>
<summary><strong>See how to place individual pieces in 3D</strong></summary>

On desktop, choose **Get the 3D view ready** to prepare the models and levels from your installed game. Pick **Show in 3D** on a door, crate or trader to jump to it. You can walk around, copy pieces, add objects from the palette and wire up power.

![The base and the selected piece in the 3D view](docs/public/screenshots/50-3d-view.png)

![The Add object palette in the 3D view](docs/public/screenshots/52-3d-add-object.png)

</details>

## <img src="docs/public/world.svg" width="26" alt=""> What else can you change?

| Open | Things to try |
| --- | --- |
| [Player][player] | Heal injuries, change your appearance or traits, set skills, learn recipes, edit GatePal entries and look after carried pets. |
| [Region][region] | Recover dropped loot, open doors, restock containers, repair vehicles and tend pets, gardens and chemistry benches. |
| [Story][story] | Review story events, revive characters, unlock traders and change the load order of enabled mods. |
| [World tools][desktop] | Compare saves, convert between Steam and Game Pass, repair Game Pass saves and adjust dedicated server settings. |

<details>
<summary><strong>See the world list with location pictures</strong></summary>

![An entry in the world list with pictures of the object and its location](docs/public/screenshots/56-world-list-pictures.png)

</details>

> [!WARNING]
> **[Live editing][live]** changes the running game immediately. There is no editor backup or undo. It works on Windows and Linux through Steam Play. The desktop app asks permission to install the UE4SS mod loader and leaves existing installations alone.

## <img src="docs/public/vitals.svg" width="26" alt=""> Help and setup

[Game Pass saves][pass] · [Linux and Steam Deck][linux] · [Missing names or pictures][data] · [Plugins and language packs][plugins]

If something goes wrong, turn on **Settings ▸ General ▸ Diagnostics**, repeat the problem and select **OPEN LOG FOLDER**. Include your editor version, platform, save source and what happened in a [GitHub issue][issue] or [Nexus Mods post][nexus].

## <img src="docs/public/flask.svg" width="26" alt=""> Modders and server admins

The [technical reference][reference] covers building the editor, save formats and plugin development.

[CLI guide][cli] · [Write a plugin][author] · [Architecture and contributing](docs/reference/architecture.md)

---

Abiotic Editor is released under the [Apache License 2.0](LICENSE). This fan project is independent of the developers of Abiotic Factor and has no official endorsement. Game art, including item icons and world list pictures, belongs to the game's developers. Wiki reference images are credited to [abioticfactor.wiki.gg](https://abioticfactor.wiki.gg) under CC BY-NC-SA.

[download]: https://github.com/ChristopherVR/AbioticEditor/releases/latest
[app]: https://christophervr.github.io/AbioticEditor/app/
[guide]: https://christophervr.github.io/AbioticEditor/guide/
[tour]: https://christophervr.github.io/AbioticEditor/guide/screenshots
[start]: https://christophervr.github.io/AbioticEditor/guide/getting-started
[desktop]: https://christophervr.github.io/AbioticEditor/guide/desktop-app
[browser]: https://christophervr.github.io/AbioticEditor/guide/browser-editor
[move]: https://christophervr.github.io/AbioticEditor/guide/moving-bases
[3d]: https://christophervr.github.io/AbioticEditor/guide/3d-view
[transfer]: https://christophervr.github.io/AbioticEditor/guide/transfer-items
[player]: https://christophervr.github.io/AbioticEditor/guide/desktop-app#tune-up-a-player
[region]: https://christophervr.github.io/AbioticEditor/guide/desktop-app#edit-a-world
[story]: https://christophervr.github.io/AbioticEditor/guide/desktop-app#the-story-save
[live]: https://christophervr.github.io/AbioticEditor/guide/live-editing
[pass]: https://christophervr.github.io/AbioticEditor/guide/game-pass
[linux]: https://christophervr.github.io/AbioticEditor/guide/linux-local-host
[data]: https://christophervr.github.io/AbioticEditor/guide/game-data
[plugins]: https://christophervr.github.io/AbioticEditor/guide/plugins
[issue]: https://github.com/ChristopherVR/AbioticEditor/issues/new/choose
[nexus]: https://www.nexusmods.com/abioticfactor/mods/244?tab=posts
[reference]: https://christophervr.github.io/AbioticEditor/reference/
[cli]: https://christophervr.github.io/AbioticEditor/guide/cli
[author]: https://christophervr.github.io/AbioticEditor/reference/plugin-authoring
