# Attack Faster with Any Weapon (AttackFaster) 1.1.0

Speeds up the attack motions of all 14 weapons (1.5x by default, 1.3x for the bow and bowguns), with a separate speed from 1x to 5x for each weapon.

## What it does

- Speeds up the attack motions of all 14 weapons. Attacks that draw the weapon and jump attacks are included.
- Each weapon has its own speed, from 1x (the game's own) to 5x.
- Reloading uses the weapon's speed as well (bowguns, bow coatings, Gunlance, and the phials of the Switch Axe and Charge Blade). You can switch this off.
- Charging and the Switch Axe's morph without an attack keep the game's speed by default. They have their own settings.
- Only your own hunter is affected. Walking, dodging, items and damage per hit are not changed.

## Requirements

- Monster Hunter: World: Iceborne (PC / Steam), game version 15.23 (build 421810).
- SharpPluginLoader 2.0.0 (https://github.com/Fexty12573/SharpPluginLoader) and the .NET 8 runtime. With another version of SharpPluginLoader some features may switch themselves off.

## Installation

1. Install SharpPluginLoader 2.0.0 first.
2. Extract the zip into the game folder (the folder that contains `MonsterHunterWorld.exe`), so that `nativePC\plugins\CSharp\AttackFaster\AttackFaster.dll` exists.
3. The config file `nativePC\plugins\CSharp\AttackFaster\AttackFaster.json` is created on the first start. Edit it while the game is closed.

## Usage

- Install the mod and it works. No key is needed.
- `F5`: opens the settings menu. Most settings below can be changed there while you play.
- In the menu, one slider sets all melee weapons at once and another the bow and bowguns. There is also a slider for each weapon.

## Settings

| Setting | Default | Description |
|---|---|---|
| `Name` | `"AttackFaster"` | Config name used by SharpPluginLoader. Do not change. |
| `Version` | `"1"` | Config format field of SharpPluginLoader, not the mod version. Leave it as it is. |
| `Enabled` | `true` | Switches the mod on or off. |
| `SpeedGreatSword` | `1.5` | Attack speed of the Great Sword, 1 to 5. |
| `SpeedLongSword` | `1.5` | Attack speed of the Long Sword, 1 to 5. |
| `SpeedSwordAndShield` | `1.5` | Attack speed of the Sword & Shield, 1 to 5. |
| `SpeedDualBlades` | `1.5` | Attack speed of the Dual Blades (not used while DualBladesSpeed is installed and on), 1 to 5. |
| `SpeedHammer` | `1.5` | Attack speed of the Hammer, 1 to 5. |
| `SpeedHuntingHorn` | `1.5` | Attack speed of the Hunting Horn, 1 to 5. |
| `SpeedLance` | `1.5` | Attack speed of the Lance, 1 to 5. |
| `SpeedGunlance` | `1.5` | Attack speed of the Gunlance, 1 to 5. |
| `SpeedSwitchAxe` | `1.5` | Attack speed of the Switch Axe, 1 to 5. |
| `SpeedChargeBlade` | `1.5` | Attack speed of the Charge Blade, 1 to 5. |
| `SpeedInsectGlaive` | `1.5` | Attack speed of the Insect Glaive, 1 to 5. |
| `SpeedLightBowgun` | `1.3` | Attack speed of the Light Bowgun, 1 to 5. |
| `SpeedHeavyBowgun` | `1.3` | Attack speed of the Heavy Bowgun, 1 to 5. |
| `SpeedBow` | `1.3` | Attack speed of the Bow, 1 to 5. |
| `DrawAttacks` | `true` | Attacks that draw the weapon and plain jump attacks get the weapon's speed too. |
| `Reloads` | `true` | Reloading uses the weapon's speed as well: the bowguns, the bow's coatings, the Gunlance, and the phials of the Switch Axe and the Charge Blade. With the Heavy Bowgun, also switching to and from special ammo. `false`: reloading has only the speed of `ReloadSpeed`. |
| `ChargeSpeed` | `1` | Speed of the charging motion, 1 to 5. The Great Sword and the bow still need the same time to reach each charge level. |
| `ReloadSpeed` | `1` | Lowest speed of reloading, 1 to 5. With `Reloads` on, the faster one of this and the weapon's speed counts. |
| `MorphSpeed` | `1` | Speed of the Switch Axe's morph without an attack, 1 to 5. Morph attacks use the weapon's own speed. |
| `ActionSpeeds` | `{}` | Speed of single actions, for example `{ "LongSword:FINISH_ATTACK": 1.0, "SwordAndShield:70": 2.0 }`. 1 to 5; comes before all settings above. Not in the menu: edit it in the json while the game is closed. With `WriteLog` on, the log shows the name and number of every action. For actions the log calls "upper body", write the name, not the number. |
| `Language` | `"en"` | Language of the mod's texts, `"en"` or `"ja"`. Follows the language of the F5 menu. |
| `WriteLog` | `false` | `true` writes a log to `nativePC\plugins\CSharp\AttackFaster\logs\`. `false`: no log file or folder is created. |

## Settings menu (F5)

- Press `F5` in the game to open the settings menu. It is built into this mod, so there is nothing else to download.
- The menu lists all SharpPluginLoader mods you have installed. Most mods by LoneWolfYamamoto can be switched on and off and set up there while you play.
- With several of these mods installed, there is still only one menu.
- The menu starts in English and can be switched to Japanese. The language also applies to the settings screens of the mods. Its key (`MenuKey`), its language and the values you change are kept in `nativePC\plugins\CSharp\ModMenuSettings\ModMenuSettings.json`. Mods with a settings screen of their own keep their settings in their own json file.
- A value you changed in the menu is used again at the next start, even if you edit the mod's config file. To change it, use the menu again, or delete `ModMenuSettings.json` while the game is closed.

## Multiplayer

- It works in multiplayer too and gives you an advantage. Only your own hunter gets faster.

## Known issues

- At high speeds, the time windows of counters and guard points also get shorter.

## Works well with

- **DualBladesSpeed** (faster Dual Blades attacks and Demon Mode movement): with both installed, DualBladesSpeed sets the speed of the Dual Blades and this mod that of the other 13 weapons. Use both in the same version, for SharpPluginLoader or for Stracker's Loader.

## Uninstallation

Close the game and delete the folder `nativePC\plugins\CSharp\AttackFaster`. When you have removed all mods by LoneWolfYamamoto, you can delete the folder `ModMenuSettings` too.

## Disclaimer

- This is an unofficial mod. It is not affiliated with Capcom or Nexus Mods. Monster Hunter is a trademark of Capcom Co., Ltd.
- The mod reads and writes values in the game's memory while the game runs. Back up your save data and use it at your own risk.
- The software is provided "as is", without warranty of any kind (see `LICENSE`). The author is not responsible for any damage resulting from its use.

## Credits

- SharpPluginLoader by Fexty (MIT License): https://github.com/Fexty12573/SharpPluginLoader

## Building from source

1. Install the .NET 8 SDK.
2. Copy `SharpPluginLoader.Core.dll` from `<game>\nativePC\plugins\CSharp\Loader\` into a folder named `ref` next to `AttackFaster.csproj` (or pass the folder with `-p:SplRefDir=<folder>/`).
3. Run `dotnet build -c Release`. The plugin is written to `bin\Release\net8.0\AttackFaster.dll`.

## License

MIT License, Copyright (c) 2026 LoneWolfYamamoto. See `LICENSE` (`LICENSE.txt` in the zip).

Source: https://github.com/LoneWolfYamamoto/AttackFaster

## 日本語

**全武器の攻撃を速く**

全 14 武器の攻撃モーションを速くします（初期値は 1.5 倍、弓とボウガンは 1.3 倍）。武器ごとに 1〜5 倍で変えられます。

### 概要

- 全 14 武器の攻撃モーションを速くします。抜刀攻撃とジャンプ攻撃も含みます。
- 速さは武器ごとに、1 倍（ゲームのまま）〜5 倍で決められます。
- リロードも、武器ごとに決めた速さで速くなります（ボウガン、弓のビン、ガンランス、スラッシュアックスとチャージアックスのビン）。オフにもできます。
- 溜めと、スラッシュアックスの攻撃を伴わない変形は、初期設定ではゲームのままの速さです。別の設定で速くできます。
- 効くのは自分のハンターだけです。移動、回避、アイテムの使用、1 発のダメージは変えません。

### 使い方

- 導入するだけで動きます。キー操作は要りません。
- `F5`：設定メニューを開きます。下の設定のほとんどを、ゲーム中に変えられます。

### 主な設定

- `SpeedGreatSword`、`SpeedLongSword`、`SpeedBow` など、武器ごとに 1 つ（初期値 `1.5`、弓とボウガンは `1.3`）：攻撃の速さ。1〜5 で決めます。
- メニューでは、近接武器と、弓・ボウガンの速さを、それぞれ 1 つのバーでまとめて変えられます。武器ごとのバーもあります。
- `DrawAttacks`（初期値 `true`）：抜刀攻撃とふつうのジャンプ攻撃も速くします。
- `Reloads`（初期値 `true`）：リロードも、武器ごとに決めた速さにします。
- `ReloadSpeed`（初期値 `1`）：リロードの最低の速さ。1〜5 で決めます。`Reloads` がオンなら、武器の速さと比べて速いほうになります。オフなら、この速さだけになります。
- `ChargeSpeed`、`MorphSpeed`（初期値はどちらも `1`）：溜めの動きと、スラッシュアックスの攻撃を伴わない変形の速さ。1〜5 で決めます。大剣と弓は、溜めの段階が上がるまでの時間は変わりません。

全設定は上の英語の Settings の表にあります。

### マルチプレイ

- マルチプレイでも動き、有利になります。速くなるのは自分のハンターだけです。

### 注意点

- 速くするほど、カウンターやガードポイントの受付時間も短くなります。

### おすすめの組み合わせ

- DualBladesSpeed（双剣の攻撃と鬼人化中の動きを速くする MOD）：両方入れると、双剣の速さは DualBladesSpeed が決め、ほかの 13 武器はこの MOD が決めます。2 つとも同じ版（どちらも SharpPluginLoader 版か、どちらも Stracker's Loader 版）でそろえてください。

### クレジット

- SharpPluginLoader（Fexty、MIT License）：https://github.com/Fexty12573/SharpPluginLoader

### 必要なもの

- Monster Hunter: World: Iceborne（PC / Steam）ver. 15.23（build 421810）
- SharpPluginLoader 2.0.0（https://github.com/Fexty12573/SharpPluginLoader）と .NET 8 ランタイム。ほかの版では一部の機能が止まることがあります。

### 導入

- SharpPluginLoader 2.0.0 を先に導入します。
- zip をゲームフォルダ（`MonsterHunterWorld.exe` のある場所）に展開し、`nativePC\plugins\CSharp\AttackFaster\AttackFaster.dll` の位置に置かれるようにします。
- 設定ファイル `nativePC\plugins\CSharp\AttackFaster\AttackFaster.json` は初回起動時に作られます。編集はゲームを閉じてから行ってください。

### 設定メニュー（F5）

- ゲーム中に `F5` を押すと、設定メニューが開きます。この MOD に入っているので、ほかに導入するものはありません。
- メニューには、導入している SharpPluginLoader の MOD がすべて並びます。LoneWolfYamamoto の MOD は、ほとんどがゲーム中にオン/オフと設定を変えられます。
- この作者の MOD を複数入れていても、メニューは 1 つだけです。
- 初めは英語で、画面の上で日本語に切り替えられます。各 MOD の設定画面も同じ言語になります。メニューのキー（`MenuKey`）、言語、変えた値は `nativePC\plugins\CSharp\ModMenuSettings\ModMenuSettings.json` に残ります。自分の設定画面を持つ MOD の設定は、その MOD の json に残ります。
- メニューで変えた値は、MOD の設定ファイルを書き換えても、次の起動でまた使われます。変えるときはメニューで変え直すか、ゲームを閉じて `ModMenuSettings.json` を削除してください。

### 削除

- ゲームを閉じて `nativePC\plugins\CSharp\AttackFaster` フォルダを削除します。
- この作者の MOD をすべて削除したら、`ModMenuSettings` フォルダも削除できます。

### 注意

- 非公式の MOD です。Capcom および Nexus Mods とは関係ありません。Monster Hunter は株式会社カプコンの商標です。
- ゲームの実行中にメモリ上の値を読み書きします。セーブデータのバックアップを取り、自己責任でお使いください。
- 無保証です。使用によって生じた損害について、作者は責任を負いません。

### ライセンス

- MIT License（Copyright (c) 2026 LoneWolfYamamoto）。ソース：https://github.com/LoneWolfYamamoto/AttackFaster
