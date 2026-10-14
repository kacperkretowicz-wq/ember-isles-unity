# Basia arm activity art

`BasiaArmSegments.png` is a new candidate generated with the built-in imagegen tool
on 2026-10-13, using the original `a5-basia-whole.png` and `a5-basia-torso.png`
as references. It is not an original source-pack asset and is not Cats & Soup art.

It supplies only a rounded short-sleeved upper arm and a separate forearm/hand.
The original Basia face, hair, torso, overalls, legs and idle/greeting remain the
existing source assets. The two new segments are active only during her bouquet
activity. The output was viewed before inclusion: genuine alpha, two separated
pieces, cream/tan stripes, warm skin, dark brown illustrated outline.

The idempotent `AgentScripts/InstallResidentActivity.cs` imports the sheet into
two alpha-bound sprites. Sprite pivots and overlap points are explicitly
configured there; no source raster or source Animator Controller is overwritten.

Generation prompt:

> Use case: identity-preserve. Asset type: transparent 2D game character arm patches for the exact existing Basia illustrated sprite. Input Image 1 is the reference of the exact existing character and outfit; image 2 is the exact torso patch reference. Produce ONLY two isolated riggable arm segments arranged apart, side by side on genuine transparent alpha, NO BODY OR FACE. Left half: Basia's cream short sleeve with the same muted beige horizontal stripes, a rounded complete shoulder and slim pale skin upper arm extending downwards to a rounded elbow, slight three-quarter turn. Right half: the matching pale skin forearm and little hand extending horizontally toward screen LEFT, wrist continuous, curled fingers gently pinching a flower stem but no flower or object drawn. Each segment must be complete on all sides with a small rounded overlapping joint region for animation. The left segment is upright and points DOWN, the right segment is horizontal and points LEFT. Style: exactly reference game asset's hand-drawn thin dark warm brown outline, simple matte warm shading, restrained storybook illustration, readable at 40 pixels tall, no gradients or realistic rendering. The source girl is small and slim, pale warm skin, cream shirt with subtle tan stripes under moss green garden overalls. Match original shirt sleeve and skin colors closely. No green overalls, no head, no torso, no alternate character, no text, no props, no shadow, no checkered background. Leave generous transparent space between the two pieces.

Validation required in the live Unity Editor:

- Basia stays grounded and the original idle/greeting remain intact.
- At 0.52 s the source right arm swaps to the segmented arm without a duplicate
  arm, shoulder hole or elbow gap. At 4.72 s it returns cleanly.
- At approximately 1.7, 2.65 and 3.1 s the elbow/hand visibly adjust the work pose.
- Existing `Greet` interrupts the work pose and resets both new renderers.
- Removing the last displayed bouquet returns to Idle within 0.3 s plus the
  0.22 s fade. No empty-table activity is scheduled.
- Verify fingertip contact with the real bouquet using the installer alignment
  report and the `Forearm/FingerPinchPoint` child. Current world placement may
  require physical alignment before calling this a touching/arranging action.
- No inventory, bouquet ownership, coin count, completion claim or save is
  changed by `GardenResidentActivity`.

Static inspection and image inspection were completed by the asset author.
Live compilation, pose playback, contact alignment and interruption validation
belong to the parent agent controlling the current Unity Editor.
