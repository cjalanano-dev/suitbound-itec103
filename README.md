# Suitbound 🃏

hi!! this is my game project for this semester. its a card game made in godot engine using c#. its kinda like balatro but i made my own version of it with some different mechanics. please be nice lol this is my first real game

---

## What is this game

so basically you play poker hands to score points and try to reach a target score before you run out of plays. each round the target score gets higher so you have to get better cards and stuff.

the main thing thats different from normal poker is the **Rift**. when you discard cards they dont go back to your deck, they go into the Rift instead. if enough cards of the same suit pile up in the Rift something called Resonance activates which gives you bonuses (or sometimes makes things harder lol)

there are also **Arcana cards** which are like powerups you can buy from a tavern shop between rounds. they have names from tarot cards which i thought was cool

the game has 8 rounds and each round has 3 skirmishes (small, big, boss). the boss skirmish has a random boss effect that makes the round harder. if you beat all 8 rounds you win!!

---

## Features

- poker hand evaluation (high card, pair, two pair, three of a kind, straight, flush, full house, four of a kind, straight flush, royal flush)
- the Rift system with Suit Resonance (4 suits = 4 different effects)
- 12 Arcana powerups you can buy (The Fool, The Chariot, The World, The Hierophant, The Tower, The Hermit, The Emperor, Justice, Death, The Moon, The Magician, Wheel of Fortune)
- 8 different boss types with unique rules
- a tavern/shop between rounds
- **Severance** - secret mechanic where you sacrifice a Royal Flush to clear the whole rift (this took forever to code)
- animations for playing cards, discarding, and scoring
- screen shake when you score really high lol
- background music and sound effects
- main menu with floating card animations

---

## Resonance System (how the Rift works)

when you discard cards they go into the Rift. once enough cards of a suit pile up you get an effect:

| Suit | Effect Name | What it does |
|------|-------------|--------------|
| ♠️ Spades | The Void | reduces your target score (good!!) |
| ♥️ Hearts | The Pulse | gives you free plays |
| ♦️ Diamonds | The Package | adds bonus points + arcana tokens |
| ♣️ Clubs | The Hammer | multiplies your base multiplier by a lot |

each suit also has a "deep" resonance if you get even more cards in the rift which is an even stronger version

---

## Tech Stuff

- **Engine:** Godot 4.6
- **Language:** C# (.NET)
- **Renderer:** Forward Plus (DirectX 12 on windows)
- **Platform:** Windows x64

---

## How to Run

### Option 1: just run the exe
theres a `suitbound.exe` in the repo, you can just double click that to play

### Option 2: open in godot
1. download Godot 4.6 with .NET support from https://godotengine.org/
2. clone this repo
3. open the project in godot (open project.godot)
4. press F5 or the play button to run

> **note:** you need the .NET version of godot not the regular one or the c# scripts wont work

---

## Project Structure

```
suitbound/
├── Scenes/
│   ├── MainMenu.tscn       # the main menu
│   ├── main.tscn           # the actual game
│   ├── AudioManager.tscn   # autoload for music/sfx
│   └── Prefab/
│       └── CardNode.tscn   # the card visual prefab
├── Scripts/
│   ├── Core/
│   │   ├── Card.cs         # card data class (suit + value)
│   │   ├── Deck.cs         # deck with shuffle and draw
│   │   └── HandEvaluator.cs # checks what poker hand you have
│   ├── Managers/
│   │   ├── GameManager.cs  # main game logic (very big file lol)
│   │   ├── ArtifactManager.cs # handles arcana powerups
│   │   ├── AudioManager.cs # plays music and sounds
│   │   └── BossManager.cs  # boss descriptions
│   ├── Nodes/
│   │   └── CardNode.cs     # controls each card on screen
│   └── MainMenu.cs         # main menu logic
└── Assets/                 # images and stuff
```

---

## Arcana Cards

these are the powerups you can buy. i based them on tarot cards

| Arcana | Effect |
|--------|--------|
| The Fool | resonance thresholds are lower (easier to trigger) |
| The Chariot | +1 max plays and +1 max discards every skirmish |
| The World | Severance needs fewer rift cards (12 → 9) |
| The Hierophant | hand size 8→9, high card scores 0 and costs no plays |
| The Tower | +1 multiplier for every 3 cards in the Rift |
| The Hermit | +15 multiplier when the Rift is completely empty |
| The Emperor | face cards (J/Q/K/A) give double chip value |
| Justice | each Club scored gives +2 multiplier |
| Death | scoring a Straight recovers 2 rift cards to your deck |
| The Moon | a heart flush recovers 1 rift card to your deck |
| The Magician | number cards (2-9) count as 1.5x toward resonance |
| Wheel of Fortune | arcana tokens pay out $4 each at end of skirmish |

---

## Boss Types

there are 8 different bosses that can show up in boss skirmishes. each one has a different rule that makes things harder. i wont list all of them cause it would be spoilers but some examples:

- **Reflection** - played cards go to the rift instead of your deck
- **Hoarder** - you can only discard 3 cards at a time max
- **Cascade** - discarding also sends 2 extra deck cards to the rift
- **Anchor** - your highest unplayed card gets sent to the rift when you play

---

## Known Issues / TODO

- [ ] the game needs a tutorial for beginners playing the game
- [ ] i want to add more arcana cards eventually
- [ ] the shop UI is a little janky sometimes
- [ ] no save system yet (if you close the game you lose your run)
- [ ] no sound settings or volume control
- [ ] sometimes the card animations overlap weirdly

---

## How I made this

i used godot 4 with c# because i already knew c# from class and experience. the hand evaluation was the hardest part to code because i had to figure out all the edge cases for things like ace-low straights (A 2 3 4 5). the rift/resonance system i came up with myself and it took a while to balance.

i looked at balatro for inspiration on the chip/multiplier values (i credited this in the code comments). everything else i designed myself.

---

## Credits

- made by me (carlos james alanano)
- inspired by balatro by localthunk
- tarot card names used for arcana theme
- godot engine (free and open source!!)

---

*thanks for checking out my project!! if it crashes or something pls let me know lol*
