<h1 align="center">
  <img src="Image/RandomButton.png" alt="Random Monkeys Icon" width="42" valign="middle">
  Random Monkeys
</h1>

<p align="center">
  <strong>v3.0.0</strong> • BTD6 v58+ • Custom <strong>Random Monkeys</strong> Shop Category<br>
  <a href="../README.md">← Back to BTD6Mods</a> •
  <a href="https://raw.githubusercontent.com/conioo/BTD6Mods/main/BTD6RandomMonkeys/BTD6RandomMonkeys.dll">Download BTD6RandomMonkeys.dll</a>
</p>

---

**Random Monkeys** adds a dedicated shop category filled with mystery monkey cards — place one to immediately transform it into a random Vanilla (or optionally modded) monkey at your chosen tier, a **Random Tier** / **Random Tier Lite** roll, a **Random Hero**, or a **Random Paragon**.

---

## In-Game Shop Preview

| Shop Page 1 (Tier 0–5, Random Hero, Random Tier Lite) | Shop Page 2 (Random Tier, Random Paragon) |
| :---: | :---: |
| ![Random Monkeys Shop Page 1](Screenshots/RandomMonkeys_Page1.png) | ![Random Monkeys Shop Page 2](Screenshots/RandomMonkeys_Page2.png) |

---

## Random Shop Cards

Shop prices are calculated dynamically from the average base + upgrade costs in each pool and scale with game difficulty as well as the configurable **Price Multiplier**. Placed Random Monkeys accept **both land and water** placement before transforming.

| Icon | Tower | Description | Hotkey |
| :---: | :--- | :--- | :---: |
| <img src="Image/Tier0-Icon.png" width="38"> | **Tier 0** | Places a random Tier 0 monkey (`0-0-0`). | `F1` |
| <img src="Image/Tier1-Icon.png" width="38"> | **Tier 1** | Places a random Tier 1 monkey. | `F2` |
| <img src="Image/Tier2-Icon.png" width="38"> | **Tier 2** | Places a random Tier 2 monkey. | `F3` |
| <img src="Image/Tier3-Icon.png" width="38"> | **Tier 3** | Places a random Tier 3 monkey. | `F4` |
| <img src="Image/Tier4-Icon.png" width="38"> | **Tier 4** | Places a random Tier 4 monkey. | `F5` |
| <img src="Image/Tier5-Icon.png" width="38"> | **Tier 5** | Places a random Tier 5 monkey. | `F6` |
| <img src="Image/Hero-Icon.png" width="38"> | **Random Hero** | Places a random Hero (`Level 1–20`, configurable via Hero Level Mode; can be hidden from shop). | `F7` |
| <img src="Image/Paragon-Icon.png" width="38"> | **Random Paragon** | Places a random Paragon (`Degree 1–100`, configurable via Paragon Degree Mode). | `F8` |
| <img src="Image/TierAnyLite-Icon.png" width="38"> | **Random Tier Lite** | Rolls Tiers `0–4` (no Tier 5) using weights `16% / 18% / 24% / 25% / 17%`. | `X` |
| <img src="Image/TierAny-Icon.png" width="38"> | **Random Tier** | Rolls Tiers `0–5` using weights `8% / 10% / 24% / 32% / 18% / 8%`. | `Z` |

---

## Key Features

- **Roll Value Popup**: Shows a floating bubble above newly rolled or rerolled monkeys comparing their normal upgrade value against the cash paid (profit in green, loss in red).
- **One-Time Paid Reroll (`R`)**: Press the **Reroll Selected Tower** hotkey (`R` by default) to re-roll a selected Random Monkey once for its roll cost.
- **Auto-Shuffle Every X Rounds**: Optionally re-rolls all placed Random Monkeys automatically every configured number of rounds (`10` by default) with a round summary banner.
- **Upgrade Inspection Control**: **Block Upgrades** (`true` by default) lets you see which upgrades your monkey rolled while locking manual upgrades, or enable **Hide Upgrades** to hide the upgrade panel altogether.
- **Random-Only Challenge Mode**: Optionally remove vanilla towers from the shop (**Only Random Monkeys In Shop**) with an optional exception to keep **Banana Farm** available.

---

## Mod Settings

| Category | Setting | Default | Description |
| :--- | :--- | :---: | :--- |
| **Gameplay** | Price Multiplier | `1.0` | Multiplies the shop cost of all Random Monkeys (`0.1–5.0`). |
| | Block Upgrades | `true` | Shows rolled upgrades on placed Random Monkeys, but prevents upgrading further. |
| | Hide Upgrades | `false` | Completely hides the upgrade panel on placed Random Monkeys. |
| | Show Roll Value Popup | `true` | Shows a floating profit/loss value bubble above rolled monkeys. |
| | Auto-Shuffle Every X Rounds | `false` | Automatically re-rolls all placed Random Monkeys every X completed rounds. |
| | Auto-Shuffle Interval (Rounds) | `10` | Rounds between automatic shuffles (`1–100`). |
| **Hero & Paragon** | Hero Level Mode | `RoundScaled` | `RoundScaled` (`+1` level per 5 rounds), `Random` (`Min–Max`), or `Fixed` (Level 1). |
| | Hero Min / Max Level | `1` / `20` | Level bounds for rolled Random Heroes (`1–20`). |
| | Paragon Degree Mode | `Weighted` | `Weighted` (mid/low common, high rare), `Random`, `RoundScaled`, or `Fixed` (Degree 1). |
| | Paragon Min / Max Degree | `1` / `100` | Degree bounds for rolled Random Paragons (`1–100`). |
| **Shop** | Only Random Monkeys In Shop | `false` | Hides vanilla towers from the shop, leaving only Random Monkeys. |
| | Keep Banana Farm In Shop | `false` | Keeps Banana Farm available when **Only Random Monkeys In Shop** is enabled. |
| | Add Random Hero To Shop | `true` | Shows the Random Hero tower in the shop. |
| | Include Modded Towers | `false` | Includes custom towers, heroes, and paragons from other installed mods in pools & costs. |
| **Seed** | Random Seed | `true` | Uses a non-deterministic random seed instead of the fixed Seed value. |
| | Seed | `0` | Fixed seed used when **Random Seed** is disabled. |
| **Hotkeys** | `F1–F8`, `Z`, `X`, `R` | See table | Customizable shop hotkeys (`F1–F8`, `Z`, `X`) plus **Reroll Selected Tower** (`R`). |
