# Runs of the test kit

`kit/regress.py` has the arguments of the regression. Copy from there: most runs need the right `room=`, `enc=` or `menu=1` to start. The runs under "The whole mod" and some variants are only here.

## Arguments for every run

| Argument | Opens |
| --- | --- |
| `menu=1` | The main menu |
| `room=Unassigned` | The map |
| `room=Shop`, `RestSite`, `Treasure` | That room |
| `room=Event event=<class>` | An event, for example `Neow` |
| `enc=<class of the encounter>` | A fight |
| `char=<class>` | A character, also of a mod, for example `Ironclad` or `Necrobinder` |
| `mods=<Workshop id>,…` | Real mods, loaded by the game itself. Also list the mods that they need |
| `order=last` | With `mods=`: this mod is loaded after them, not before. Only for runs whose `Harness.cs` has it, such as `AncientsOnTable` |
| `letters=0` | The fonts of vanilla, as if the player had turned Philosopher off |
| `filters=1` | All filters on, or off with `0`. Without it only those of the map and of bosses are on, as for a player who never chose |
| `card=Picture`, `Print`, `Vanilla`, `keep` | The style of cards. `keep` is the one that the last run saved |

## By area

| Run | Checks |
| --- | --- |
| `main` | Fights. `lay=1` rows of small cards, `energy=1` energy, `base=1` bases, `gold=1` gold, `char=Defect pick=9` choosing cards in a fight, `room=Unassigned walk=1` the character, its entrance and the back button of the map |
| `table` | Sliding and spread cards: `enc=…` or `room=Unassigned cards=70` |
| `pad` | Only a controller: fight, rewards, shop, rest site, map and deck |
| `MainMenu` | With `menu=1`: `part=many` more buttons, with `ritsu=1` in the real scrolling code of RitsuLib, `part=profile` the verb of the profile. Without it: `room=Unassigned part=run` continue a run |
| `CharacterSelect` | With `menu=1`: `strips=both` the real strips of BaseLib and RitsuLib, `only=select locked=2` locked characters, `only=unlock` the unlock animation |
| `Fonts` | With `menu=1`: which font draws Latin text, Chinese and punctuation in every language, that lines and figures stay as high as in vanilla, and that everything is as in vanilla when the font is turned off. `part=cards` shows cards in eight languages with both fonts. `enc=… part=run` changes the font during a fight |
| `Filters` | Switches all filters while a page is open, and back, or with `kind=Boss` only that `PictureKind`. `tag=` names the pictures: `room=Unassigned` the map with its boss, `enc=…`, `room=Shop`, `room=Event event=FakeMerchant` |
| `Settings` | With `menu=1`: `only=things mods=3747602295,3747607944` rows of other mods, `only=libs mods=3737335127,3747602295` what BaseLib and RitsuLib add to the menu, the settings and errors, `only=tabs_of_mods mods=3747602295,../../../../../GitHub/sts2-modding/game/mods/JmcModLib,3747557003` tabs that JmcModLib and ModConfig add, `only=style` the tab of this mod |
| `CompendiumRecords`, `CompendiumCards` | With `menu=1`: statistics, run history and bestiary. Cards, relics and potions, `do=locked` locked cards |
| `Endings`, `EndingPages` | `enc=…` or `room=Event event=Neow`, with `part=lost` or `part=won`. `EndingPages` is the second page: `relics=60 cards=80`, `daily=1`, `rules=7` modifiers. `Endings` with `menu=1`: `part=timeline`, `part=unlock` |
| `Events` | `only=<class,…>`, `pages=1` the next page, `lang=deu`, `relics=25`, `view=1680x1260`, `more=1` losing health, deck, map and a fight from an event |
| `AncientsOnTable` | `room=Unassigned`, `part=ancients`, `sphere`, `hands` or `pad`, `only=<class>`, `relics=25`, `slots=4`, `view=1680x1260`. `part=frame relics=25 mods=3737335127,3789146295` the relics in the window of Limitless. The other parts also run with these mods |
| `FakeMerchant` | `room=Event event=FakeMerchant`, `part=shop`, `foul`, `pad`, `after` or `words`, `view=1680x1260` |
| `MapTopBar` | `room=Unassigned`: places, legend and drawing on the map, `part=open` how the map opens and closes, `part=front` what is in front of the base of the player, `part=ancient` the same as `part=open` from an Ancient, and the map and deck on the table |
| `RewardsCards` | `only=rewards`, `grids`, `views`, `table`, `others`: rewards, choosing, upgrading and looking at cards |
| `Rooms` | `room=Shop`: buying, removing a card, throwing a potion |
| `RoomsOnTable` | `room=RestSite` or `room=Treasure`: `part=multi` several players, `part=skip` leaving the chest. `room=Unassigned players=2 relics=0`: the own character next to the list of players, with `part=back` where everything is after a page closed, and panels of other mods, also with `mods=3860111587` |
| `SmallMarks` | `room=Unassigned`: small icons, for example the types of cards and Blitz |
| `SmallFixes` | `room=RestSite part=heal`, `room=Shop part=foul`: clicks, proceed buttons and what the merchant says. `room=Shop part=proceed` where the pointer finds the button. `room=Unassigned part=architect` the Architect. With `enc=…`: `part=afflict` afflictions on cards, `part=transform` cards that change or burn in the hand, `part=turns` titles during the turn of the enemies, also with `nomod`, `part=wrapped` health and powers when another mod moves their nodes, `part=flick` cards that are thrown within a frame, `part=cancel` right clicks while holding a card, `part=windows` the options for windows. `enc=KaiserCrabBoss part=front` and `room=Unassigned part=front`: buttons in front of the table take the pointer from the things on it, `old=1` without that code |

## `Fixes`

| `part=` | Checks |
| --- | --- |
| `lay` | Many potion slots, and columns in line |
| `scroll` | Scrolling while choosing cards in a fight |
| `layers` | What is in front of what: windows, effects, relics, map |
| `bar asc=10 rules=5` | The icons on the table |
| `moves` | Healing with `room=RestSite`, buying with `room=Shop` |
| `corner` | The corner of the table, the note about saving, the back button. `mode=Dread`, `mode=Blitz`, `locked=1` |
| `titles` | The titles of turns in a fight |
| `faces` | Cards that switch between small and large. `from=Jinxi mods=3747602295,3848530421` |
| `file` | The file of the run, and the piles in a fight. `many=1` adds three players |
| `mods mods=3747602295,3857879766` | Card faces of other mods |
| `crab` with `enc=KaiserCrabBoss` | The Kaiser Crab. `players=4`, `view=1680x1260` |

## Other mods

| Run | Checks |
| --- | --- |
| `ModCompat` | `char=PwieCharacter part=summons mods=3747602295,3810224534,3827203819` summons, `part=minions mods=3747602295,3747595039` places of MinionLib, `room=RestSite part=rest` rest site, `room=RestSite part=options` every option of the rest site that the loaded mods have, `part=tips` many long tips, `part=piles` piles and the look of the deck that mods make with RitsuLib, on the map with `room=Unassigned char=Sherrylin mods=3747602295,3747595039,3747637918`, `menu=1 part=select` character select, `menu=1 part=switch mods=3747602295,3864365405` changing characters while a mod keeps nodes of the panel, `part=pets` vanilla pets, `part=names` long names in several languages, `part=faces` portraits in the run history, `menu=1 part=signs` icons of places next to the vanilla ones, `menu=1 part=health` samples of grounds, gold and energy, `part=titles mods=3737335127,3863998855,3737336234` titles that another mod colors, also on cards from the pool, `part=art mods=3838773563` cards whose whole face is a picture, `menu=1 part=panel mods=3737335127,3863998855` a panel that a mod puts behind the text of its character |
| `MapMods` | With `room=Unassigned`, the map with what other mods change on it: `part=roads mods=3747602295,3747607944` roads between places, `act=<class>` the act of a mod, with `part=back` also the vanilla map after it, `goal=elites` the route of BigParty, `tag=gravity rows=1` places that fall. The installed `ShameAct` and `EmberRuins` do not load in 0.111 |
| `Resources` | Resources of RitsuLib: `char=HornetModCharacter part=silk play=HornetSilkBladeDash cost=4 mods=3747602295,3747589529`. `part=colors` the colors of all characters and their energy |
| `PatchOrder` | `room=Shop` and `enc=NibbitsNormal`: prices, health and powers when another mod patches the same methods, loaded before or after this one |

## The whole mod

| Run | Checks |
| --- | --- |
| `Depth` | `menu=1 part=shaders` compiles all shaders. `room=Unassigned part=deck` and `enc=NibbitsNormal part=hand` lying cards with `mods=3737335127,3747602295,3862259160`, or with `from=own` those of the character. `switch=1` changes the style of cards in the middle of a run. `room=Shop part=shop` and `menu=1 part=menu` shadows and the main menu. `tag=` renames the pictures |
| `Res_All` | The main pages at `view=1680x1260,1728x1080,2580x1080`: `menu=1`, `room=Unassigned part=rooms`, `enc=NibbitsNormal part=fight`, `part=rewards`, `enc=KaiserCrabBoss part=crab`. With `view=1920x1080 clicks=1` the pointer has to find every button where it is seen, on every page and state that the run opens |
| `Whole_Run` | A whole run with many mods: `bash check.sh <character>` in its folder, with the list of mods in that file. It enters rooms by debug commands and wins fights at once |
| `perf` | Frame time, CPU, GPU and draw calls: `enc=NibbitsNormal part=fight`, `room=Shop part=shop`, `room=Unassigned part=map`, `part=deck`. `nomod` measures vanilla |
| `Covers` | Pictures without debug text: `room=Unassigned part=cover act=2 map=681 col=3 view=1728x1260 lang=eng scroll=1800 names=<class of relic,…>` is the base of the cover. `act=2` is Glory with the Aeonglass, without it the first act. `map=` is the seed of the map, `maps=<n>` lists the maps of the first seeds, `bare=1` hides the legend, the roll and the deck |
