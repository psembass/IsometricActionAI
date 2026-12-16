# Proposal

## Why

New attack animations are recorded as mocap and edited in Blender (`tools/blender/`). Today a new clip can only be judged through the throwaway `MocapPreviewKey`, which plays the clip on middle click with no frame data, no hit window and no chaining. To tune a mocap attack properly it has to run through the real combo: its own frame data, hit window, chain window and animation markers, next to the existing combo so the two can be compared. Later, a tested set may replace the current animations, or grow into a longer combo.

## What Changes

- A second, temporary combo set: `PlayerCombat` gets an optional test `ComboConfig` (`TestComboConfig.asset`). It is a full combo configuration with its own attacks, frame data, windows, hit values and animation segments, validated by the same rules as the main one.
- A new input action `Player/TestAttack`, bound to the middle mouse button only, starts combos from the test set. Left click and gamepad West keep starting the main set. The existing left-click combo and its animations do not change.
- The button that starts a combo, from idle or by a restart, picks its set for that combo. Chain presses must come from the same button; the other button is ignored until the combo ends or restarts. The dash attack and the plunge always use the main set.
- The test set's step 1 is the first mocap attack, `Attack_1.fbx`, exported from `art-source/mocap/Attack 1.blend`, with markers read from the .blend's `startup`, `active` and `recovery` timeline markers. Its steps 2 and 3 start as copies of the main Attack2 and Attack3 (old clips) until new mocap replaces them.
- The throwaway `MocapPreviewKey` component and its `MocapPreview` animator state are removed: the test set takes over the middle mouse button.
- Out of scope: a combo of more than three steps (the planned 4+ attack mocap combo needs its own change), a gamepad binding for the test set, and replacing the main set.

## Capabilities

### Modified Capabilities
- `player-combat`: an optional second combo set started by its own input; set selection at combo start; the dash attack and plunge stay on the main set.

## Impact

- Code: `ComboStateMachine` (several timing sets, one active per combo), `PlayerCombat` (test config and action), `PlayerAnimation` (animation maps per set), `PlayerMobility` (the test press also cuts a dash recovery or landing).
- Data: new `TestComboConfig.asset`, new `Player/TestAttack` action, new `Attack1_Mocap` animator state, new clip `Art/Animations/Mocap/Attack_1.fbx`.
- Removed: `Scripts/Throwaway/MocapPreviewKey.cs` and the `MocapPreview` animator state.
- Removing the test set later: clear the field on `PlayerCombat` (the feature is then off), then remove the field, the action and the asset in a follow-up change.
