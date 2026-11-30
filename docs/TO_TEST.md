# To test at the computer

Things built in the cloud (headless tests only, never seen in Unity) that need a look in the editor. Tick them off, note what is wrong under the item, and tell Claude; Claude adds new items here with every change and removes the ones confirmed working.

Before starting: pull the branch `first-cleanup`, let Unity import (no restart needed), stop Play mode before scripts recompile. If Unity re-saves any of the hand-written assets, commit those changes.

## 0000. Name-box placeholders (2026-11-30)

- [ ] The Build cards and buildings in the world show a **white box with the building's name** for Town Hall, Tavern, Farm, Orchard, Mill, Bakery, Fishery, Kitchen and Granary (Home, Gold Mine and Lumberyard keep their drawings). Hire cards, recruited characters and the world show a name box for Baker, Farmer, Fisherman and Condo (Firsy keeps her art). The boxes are in `Art/Sprites/Placeholders`; if Unity does not show them, tell Claude (the import files were written by hand). To give something real art, put your sprite on the asset's Sprite field.

## 000. Manager tidy-up (2026-11-28)

- [ ] Everything still starts as before: title → game, the story's welcome chapter, quests, loading a save (the code-started services now start from one place, `GameBootstrap`).
- [ ] **Eryville > Check Scene** with GameScene open says all 16 managers are there exactly once.
- [ ] Cheats > Tools shows a line "Started in code: StoryManager, QuestManager, GameSession. Added next to owners: ...".

## 00. The new main screen (from your sketches, 2026-11-21): please look at all of this

**Note: the older items below mention the bottom bar buttons (Build, Hire, Town, Recruit, Story, Quests), the View and Menu buttons. They are now: the Book's tabs (Buildings, Hire, Characters = the Town list, Recruit, Story, Quests, Notifications), "View" inside Settings, and the Settings button.**

- [ ] Top left: a **Gold** counter and a **Food** counter (all edible items added up; the icon is a coloured square until you draw icons), and an **All** button. All drops a list of every resource; tapping it again, or the ground, closes it.
- [ ] Top right: the **Settings** button above the **Book** button. On a wide screen they ride along on the left edge of whatever slides in; on a phone they stay in the corner.
- [ ] **Settings** slides the game menu (Save, Load, Quit, **View**, Cheats) in from the right; the same button, or tapping the ground, slides it out. Notifications is no longer here: it is a tab.
- [ ] **Book**: slides in from the right (wide screen) or up from the bottom (phone) and takes half the screen, brown cover and cream pages, with tabs along the top: Summary, Characters, Buildings, Hire, Recruit, Quests, Story, Notifications. Tapping a tab turns to that page; the active tab is lighter; "Quests (2)" counts quests waiting. The book button, tapping the ground and Escape all close it.
- [ ] **Summary** page: "Needs attention" (quests waiting, recent warnings and alerts; tap one to go to it), "Resources", "Town" (characters, average happiness and the lowest, hungry and unpaid counts, buildings, land cleared).
- [ ] Choosing a building on the **Buildings** page slides the book away so the map is free; placing or cancelling leaves it closed (the Cancel strip is at the bottom).
- [ ] Tapping a **character** in the world opens the book at **Characters** with their details page (the picture, the text, Assign); tapping a region opens its page too.
- [ ] All eight tabs fit on a wide screen and on a phone. Tell Claude if "Notifications" is too small, if you want fewer or different tabs, or other names.
- [ ] Look and feel (all of it is open to change): the cover and page colours, the tab shapes (plain boxes for now, not bookmark shapes), the slide speed (0.2 s), the size of the buttons, no icons yet (the Settings and Book buttons say their names).

## 0. Found in your first look (fixed on 2026-11-18: please check again)

- [ ] The **game menu** (Save, Load, Quit, Notifications, Cheats) can be closed: the **Menu** button stays visible on top of it, tapping the ground closes it, and Escape closes it.
- [ ] Scrolling the **Build** menu (and other lists) with the wheel is gentle, and the camera does **not** zoom while the pointer is over a menu. The wheel over the ground still zooms. *(Open question for the phone: pinch zoom works anywhere on the ground; two fingers over a menu do nothing to the camera. Say if that feels wrong.)*
- [ ] After choosing a building (menu still open, on a computer) a small **Cancel** strip appears at the bottom centre; it cancels. Escape still works. On the phone the Place / Cancel strip is as before.
- [ ] The **Lumberyard** costs gold only (no wood), so you can never get stuck with no wood. (Home and Gold Mine still cost 10 wood; the Lumberyard makes wood.)
- [ ] **"Firsy cannot find a way to Clear North Rocks"**: not fixed, but the Console line now says why, e.g. "no free ground beside Clear North Rocks" or "the ground beside Home (...) does not connect to the ground beside Clear North Rocks (...)". Reproduce it and send the whole line, plus a screenshot of the town with the Region panel open (so the roads and buildings next to the Town Square's top edge are visible).

## 1. After pulling: does it start cleanly?

- [ ] "There can be only one active Event System" no longer appears on the first launch from the title screen. (It still did on 2026-11-17; the overlay's own event system is now dropped before the scene loads.)
- [ ] Re-save assets once (open and save GameScene; right-click the `ScriptableObjects` folder > Reimport, or change and revert a field) so Claude can remove the three `FormerlySerializedAs` attributes (BuildingType.buildingPrefab, BuildingType.role, Building.cell). Tell Claude when done.

## 1b. Names and times of day (the naming decisions)

- [ ] **Your local save and settings will look empty after pulling.** The product name changed to Eryville, and Unity keeps the save file and PlayerPrefs in a folder named after the company and product. To keep your game: copy `savegame.json` from the old folder (`.../DefaultCompany/City Building Gacha/`, e.g. `%USERPROFILE%\AppData\LocalLow\DefaultCompany\City Building Gacha` on Windows) to the new one (`.../DefaultCompany/Eryville/`). Settings like the View choice reset once.
- [ ] Character details: **Satiety: ...**, **Job: ...**, **Awareness: ...** (no "Fed", "Working Location", "Self-awareness").
- [ ] Recruit menu: "Guaranteed Rare in N pulls, Epic in N pulls". The reveal screen says "Duplicate: awareness 2/5".

## 2. Menus and layout (c3325ff)

- [ ] The **View** button sits just left of the Menu button (top right), with its own label, and does not cover Build.
- [ ] The **Build** menu scrolls when there are more buildings than fit (mouse wheel and drag). Same for **Hire**.
- [ ] Assigning a character to a job: the list's numbers ("Gold Mine (1/3)") change immediately, without closing the menu.

## 3. Flat / 3/4 view (5660f31)

The button does nothing until a building uses 3/4 art.
- [ ] Set one building type's Art Style to ThreeQuarter (ideally with a tall sprite), build it, press View: it squashes onto its cells and back. Characters behind it show a faint outline.
- [ ] Placing / moving a building switches to flat by itself, and back afterwards.

## 4. Story (f752d1b)

- [ ] On a fresh game (Cheats > Story > "Forget all story progress"), the placeholder **welcome** chapter opens by itself after a moment: portrait area, name, words appearing, tap to continue.
- [ ] The choice shows two buttons; the reply after "Firmly" appears only for that option.
- [ ] After placing a building, chapter 2 plays and its line depends on the choice made in chapter 1.
- [ ] **Story** button (bottom bar): "What next" goals, chapters seen; tapping one replays it with a Skip button and changes nothing.
- [ ] Save, quit, reopen: finished chapters stay finished.
- [ ] Eryville > New Story Chapter makes an asset in `Resources/Story`; Eryville > Check Story reports nothing for the samples.

## 5. Characters share a prefab (af22b1c)

- [ ] Existing characters look the same size as before (Body Scale 1).
- [ ] Eryville > New Character... no longer makes a prefab; the new character uses the template's prefab and a Body Scale that makes it as tall as the template. Changing Body Scale in the inspector changes its size in game.

## 6. Notifications (35f801d)

- [ ] Each fades after a few seconds (warnings longer). Holding one keeps it.
- [ ] **Swipe** a toast sideways to dismiss it; a short drag springs back. The **X** dismisses it (mouse).
- [ ] A repeated message counts up ("(x2)") instead of stacking.
- [ ] Messages seen: time of day changing, wages paid / not paid, chapter finished, building unlocked, hungry, "While you were away..." after tabbing out for over a minute (real-time clock), cheats ("Cheat: +1000 gold").
- [ ] Game menu > **Notifications**: history, newest first, with the time; tapping a row goes there; Clear works. The button text fits.
- [ ] Phone-shaped Game view (e.g. 1080x2340): toasts sit below the top row and do not cover the resources or the Menu / View buttons. Tell Claude if the four time-of-day toasts a day are too chatty.

## 7. Quests (ba4894d)

- [ ] Place a building: toast "Quest ready (tap to claim)"; the button says "Quests (1)"; tapping the toast opens the menu.
- [ ] Claiming "Someone to help" with the local backend adds 1 letter.
- [ ] Save, quit, reopen: quest states are kept.
- [ ] Phone layout: six buttons fit in the bottom bar, including "Quests (2)".
- [ ] The details panel's Talk button is now **Connection** (see section 8).
- [ ] Eryville > New Quest / Check Quests work; Check Quests reports nothing for the samples.

## 8. Connection: character stories and loyalty (this change)

- [ ] **Re-save check**: the sample Connection assets were renamed (`03_CondoFirstWord`, `04_CondoTrust`, `C01_CondoFavour`) and `Town Hall` became `Town Hall`. Unity should pick up the renames without complaint.
- [ ] A character's details show **Loyalty: N** and, after a payday, "(+2 today)" (Cheats > "Pay wages now").
- [ ] With **Condo** owned (Cheats > Spawn Condo) and the welcome chapter done: Condo's details show **Connection (1)** to the right of Assign (check it fits the panel). Firsy, Baker... show no Connection button.
- [ ] Connection opens in the details' place: header "Condo: loyalty N" and **Back**; "Talk: A word with Condo"; "Next: Condo opens up" with "Needs: Loyalty 10 (now N)". Later entries are hidden.
- [ ] Talk plays the chapter; the "Glad to have you here" option raises Condo's loyalty by 2 (check after the chapter ends).
- [ ] Cheats > "Everyone: loyalty +10": a toast "Condo has something to share"; tapping it opens Condo's Connection; "Condo opens up" can be played.
- [ ] After it: **Bonuses** shows "Productivity x1.1"; Condo's building produces a bit more.
- [ ] At loyalty 15+: the side quest "A favour for Condo" is offered (toast with Condo's face; tapping it opens Condo's Connection); Accept, get 50 wood, Claim: loyalty +5 and 30 gold.
- [ ] Done shows "Read again: ..." rows; reading again changes nothing.
- [ ] Phone layout: the Connection button and panel fit.
- [ ] Eryville > Check Quests and Check Story report nothing for the samples.

## 8b. The Map and its regions (step 1 of the Map: the rules and the fog; you cannot clear land yet)

Before anything else: **land is now locked**, and clearing it is not built yet. If it gets in your way, game menu > Cheats > Map > **Regions: OFF** (everything usable again) or **Clear every region**.

- [ ] The Map shows fog over most of it: very dense and dark, so you cannot see into it. Around the middle, a clear green area (the **Town Square**).
- [ ] The regions touching the Town Square (West Forest, North Rocks, South Debris, East Meadow) are **not** hidden: they show an amber tint (the ground is visible under it). The river, mountain, pass and east fields stay fully hidden.
- [ ] You can build on the Town Square. Trying to place a building on tinted land or fog is refused (the ghost shows it cannot be placed). A building half on cleared and half on locked land is refused too.
- [ ] Roads can be painted on the Town Square only. Characters walk only on cleared land.
- [ ] Cheats > Map > **Clear every region**: the fog and tint disappear; all land is usable. **Lock every region except the start**: the fog comes back (buildings already on locked land stay).
- [ ] The edge rule (a region touching cleared land only at a corner stays hidden) is covered by the automated tests; nothing to check by hand.
- [ ] The Console has no warning about the region image on Play ("the region image ... cannot be read", "has the colour ..."). If it does, tell Claude what it says.
- [ ] **Your old save**: loading it keeps your buildings and roads and clears the regions they stand on; everything else is locked.
- [ ] The region image (`Resources/Regions/RegionMap.png`): in the inspector it is **Read/Write: on, Compression: None, Filter: Point**. (Unity sets this itself; tell Claude if it does not.)
- [ ] Optional, to try your own layout: draw a 57 x 29 image in Krita (see `docs/MAP.md`), replace `RegionMap.png`, and give each colour a Region asset.

## 8c. Seeing and choosing (Map step 2: tap a region, decorations)

- [ ] Locked land next to the Town Square is dotted with **placeholder trees** (West Forest), **grey boulders** (North Rocks) and **planks** (South Debris). They look the same every time you start. The river shows none.
- [ ] They are not at hard grid positions: spread over the cell at random, a little different in size. Characters walking behind one are hidden by it.
- [ ] **Tap a tinted region** (e.g. North Rocks): the **Region panel** opens in the details' place: terrain and "next to cleared land, can be cleared", its description, size, Cost (with the gold you have), characters, time, what it gives, and (with enough gold) a **Clear North Rocks for 200 gold** button (see 8d).
- [ ] Tapping cleared land or fog opens nothing. Tapping the ground with the panel open closes it; tapping another region opens that one. Escape closes it.
- [ ] **Dragging** the camera across a region does not open the panel (only a tap; check with mouse and with touch).
- [ ] Tapping a **river** (once the East Meadow is cleared): the panel says it cannot be cleared and shows no cost.
- [ ] While placing a building or a road, tapping a region does nothing.
- [ ] Phone layout: the panel fits and scrolls; the rows read well.
- [ ] Cheats > Map > **Clear every region** removes all decorations; **Lock every region except the start** brings them back. Regions OFF removes them too.
- [ ] Try your own picture: make a Region Decor Set in `Resources/Regions` (see `docs/MAP.md`), or give a Region a **Picture** (e.g. the Mountain once you can reach it); it stands at the bottom centre of the region.
- [ ] Performance: no stutter with all the decorations (about 500 pictures); tell Claude if the frame rate drops.

## 8d. Clearing land (Map step 3)

Give yourself gold first (Cheats > "+1000 gold") and have a character or two (Cheats > Spawn).
- [ ] Tap North Rocks: with less than 200 gold the panel says how much is missing, with no button. With the gold: **Clear North Rocks for 200 gold**. Press it: the gold goes at once, a toast "Clearing North Rocks: assign characters to it", the panel shows "Clearing: 0% done, 0 of 3 places filled, nobody assigned".
- [ ] A second press is not offered; tapping the region again shows progress, not the cost.
- [ ] Open a character, **Assign**: the list ends with **Clear North Rocks (0/3) 0%**. Pick it: the numbers change at once, their details say **Job: Clear North Rocks**.
- [ ] In work hours (morning/afternoon) they walk to the edge of the region (the row of cells just above the Town Square), disappear into it, and the progress in the Region panel climbs. At night they go home and it stops.
- [ ] Check it **looks** all right: the character walks to the fog's edge and vanishes. Tell Claude if it should look different (e.g. stay visible and chop, a marker or a little bar over the region showing the progress).
- [ ] The game is paused while a menu is open (as production is): the progress only moves with the menus closed.
- [ ] More characters = faster (the panel's "about N left" falls). With a Specialty tag `Clearing` on a character type, that character is faster.
- [ ] Finish (or Cheats > Map > **Finish every region being cleared now**): the fog, tint and trees on that region disappear, a toast "North Rocks cleared: +60 Stone", the characters are free (Job empty), buildings can go up on it, and the regions next to it now show the amber tint.
- [ ] Take someone off a half-done region (Assign list, pick another job): first the list shows "... is N% through clearing ... Moving them keeps the progress but the gold is not refunded. Pick a job again to confirm."; picking again moves them, and the region keeps its progress. With 0% it moves at once.
- [ ] Save, quit, reopen: the region is still being cleared at the same progress, with the same characters on it.
- [ ] Time away (real-time clock): leave a job running over a work period, tab out for a few minutes or use Cheats > "Pretend the game was closed for 3 hours": the progress moved, or the region finished with its toast.
- [ ] Stone shows in the stock after clearing (see 8e).
- [ ] Phone layout: the Clear row and the jobs-list rows fit and read well.

## 8e. Stone (Map step 4)

- [ ] After clearing North Rocks: **Stone: 60/1000** in the resource bar (it appears once you have some), and a **Stone** row in Town > Stock with a grey square for an icon.
- [ ] The **Granary** card in the Build menu shows its price under the name: "(50 gold, 60 wood, 20 Stone)". Cards of other buildings still show only the name. Check it fits on the card, also on a phone layout.
- [ ] With less than 20 Stone, placing a Granary is refused with a toast "Not enough for Granary: it costs 50 gold, 60 wood, 20 Stone"; with enough, all three are taken.
- [ ] Cheats > **+200 stone** works; the limit stops at 1000.
- [ ] Eryville > Check Buildings reports nothing for the samples.
- [ ] Is 20 Stone for the Granary the right size (a North Rocks clear gives 60)? Tell Claude what other buildings should cost Stone. Avoid the Tavern (it brings characters, and clearing needs them).
- [ ] Re-save check: the Stone item and the Granary asset were written by hand (the Granary's new Extra Costs line points at Stone); open the Granary in the inspector and see Extra Costs: Stone 20.

## 8f. Story and quests about regions (Map step 5)

- [ ] After "Someone to help" is claimed, the side quest **Room to grow** is offered (Quests menu: Accept). Its objective "Clear a region" ticks when you clear any region other than the Town Square (also "Clear every region" from Cheats), and Claim gives 40 Stone.
- [ ] Clearing a region by working (8d) toasts "<name> cleared: +..." and then "<other region> can now be cleared" for any land it opens up; tapping that toast opens the region's panel.
- [ ] Try it in a story chapter: add `@clear west-forest` and `[if cleared west-forest] ...` lines to a test chapter (or put a Region Cleared requirement on one); Eryville > Check Story reports nothing when the ids are right, and a message when you misspell one.
- [ ] A Region Cleared / Regions Cleared / Cells Cleared condition in the inspector (chapter Requires or quest objectives) shows the Region field and works as above.

## 8g. Region tools (Map step 6)

- [ ] **Eryville > Check Regions** reports "nothing to report" for the samples (also check it does not complain about the image: Read/Write on).
- [ ] **Eryville > New Region** makes `NewRegion` in `Resources/Regions` with a colour in its inspector; the Console prints the hex colour. Paint a test region in that colour in `RegionMap.png`, run Check Regions again: it should say nothing is wrong. Delete the test region afterwards (or keep it).
- [ ] Misspell a region id in a story script or a quest (`@clear west-forset`): Check Story / Check Quests say so.

## 9. Older, never confirmed

Built earlier in this project; tick them if you have already seen them working.
- [ ] Title screen: click anywhere fades into GameScene; Play in the editor starts from the title (PlayFromTitle).
- [ ] Day / night lighting changes through the day; Cheats can preview an hour.
- [ ] Production chain: Farm > Mill > Bakery makes bread; the Stock tab shows rates and limits; a Granary raises the wheat limit.
- [ ] Hunger: characters eat in meal windows, favourite food first; a dining place (Tavern) fills its seats; eating bubble shows.
- [ ] Four-direction walking animations, no diagonal walking.
- [ ] Building open / closed animations, depth sorting (characters in front of / behind buildings correctly).

## Done

(Move confirmed items here with the date, or just delete them.)
