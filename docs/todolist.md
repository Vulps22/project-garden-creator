# To do

One line per piece of work, pointing to the doc that holds it. Notes and design live in the topic docs, never here;
an item is removed once it is done.

## Before the first upload

- [ ] Vulps: log in (Somnium SDK → Somnium Window), fill in `#World Uploader`, run the assembly name check. [README](README.md)
- [ ] Answer the open questions. [plan](plan.md#open-questions)
- [ ] Approve the build order. [plan](plan.md#build-order)

## Building

- [ ] Test the workstations in-world, alone and with two players. [plan](plan.md#how-a-bench-is-shared)
- [ ] Drafts: design. [plan](plan.md#build-order)
- [ ] The definition, out and back in. [plan](plan.md#build-order)
- [ ] Test Publish, View My Islands and a ban in-world. [plan](plan.md#publishing)
- [ ] A piece for every Blinktool rock, in both projects. [pieces](pieces.md)


## Later (Vulps, 2026-11-26)

- [ ] Players on an island shown on its table model, and table players shown as giants around the island to its
  players: portal cameras (the viewer's eye mapped into the other space, a screen-space box). Prototype the giants first,
  then the table on desktop, then a VR stereo test; simple figures from Bridge transforms are the fallback.
- [ ] Voice between table and island: move existing voice sources locally (never our own Photon Voice). First probe
  whether a player 300–800 m away still has a playing voice source; a visible "Players on this island can hear you"
  sign for consent.
