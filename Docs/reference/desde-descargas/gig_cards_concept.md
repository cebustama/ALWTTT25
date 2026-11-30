
# Gig Action & Composition Cards – Concept Summary

## Concept

In gigs you have **two big families of cards**:

1. **Composition Cards**  
   - Used only while *building the song* (the CompositionSession).  
   - Same behavior as in the ship: they modify tracks, tonality, tempo, etc.

2. **Action Cards**  
   - Used during the *performance side* of the gig (combat).  
   - They do show actions like “tell a joke”, “wink at the crowd”, “intro the next song”, “give a speech”, “calm a bandmate”, etc.  
   - Each Action card has a simple flag that says **when** it can be used:
     - **“Always”** → can be played *during a song* and *between songs*.  
     - **“BetweenSongsOnly”** → can only be played in the breaks (no music currently playing).

So the only difference between action cards is *timing*, not type of effect.

---

## How it would be implemented in `GigManager` (high level)

1. **Card data side**
   - Add a simple **domain/type** to cards: `Composition` vs `Action`.
   - For Action cards, add a **timing flag** like `Always` / `BetweenSongsOnly`.

2. **Gig state side**
   - `GigManager` keeps track of whether:
     - a song is currently playing (`isSongPlaying`), or
     - you are between songs (`isBetweenSongs`).
   - These booleans are set when:
     - SongPerformance starts → `isSongPlaying = true`.
     - Song ends and you’re in the interlude → `isSongPlaying = false`, `isBetweenSongs = true`.

3. **Central rule in GigManager**
   - `GigManager` exposes a method like `CanPlayCardInGig(card)`:
     - If the card is **Composition** → only allowed when the CompositionSession is active.
     - If the card is **Action**:
       - If a song is playing → only allow cards with timing = `Always`.
       - If no song is playing (between songs) → allow all action cards.

4. **Hand / UI**
   - The `HandController` asks `GigManager.CanPlayCardInGig(card)`:
     - If `false`, the card is greyed out / cannot be dropped.
     - If `true`, normal behavior.
   - That’s how you visually communicate:  
     “These cards are only usable between songs; these others you can spam mid-solo.”

So conceptually: **one simple timing flag on Action cards + a tiny bit of gig state in `GigManager` + a single `CanPlayCardInGig` rule feeding the hand/UI.**
