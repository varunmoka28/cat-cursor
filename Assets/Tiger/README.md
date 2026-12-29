# Tiger assets

The tiger morph uses `tiger-sdf.png` for the stable silhouette transition and
`tiger-hero.png` as the orange colour fallback. Once the morph reaches its
target, `tiger-actions.png` supplies preloaded orange walk, run, drag, purr,
and fall frames in one Metal texture atlas. The dark-cat palette uses
`tiger-hero-black.png` and `tiger-actions-black.png`, which are high-contrast
black-and-white white-tiger derivatives of the same verified geometry and
frame layout. `tiger-actions.json` describes the atlas rows, timing mode, and
the shared paw/root anchor. Runtime code never reads individual frame files or
creates textures in the display loop.

The white-tiger files can be regenerated with
`scripts/make-white-tiger-assets.py`. The transform preserves alpha exactly,
maps coat shading to a high-key neutral palette, and adds a narrow black ring
inside the existing silhouette so the face and body stay readable on a white
desktop. The black filename names the dark-cat input palette, not a dark-gray
output.

The manifest uses Metal's bottom-left UV origin. The packed PNG is filled
row-major from its top edge, so the bottom-indexed atlas rows are arranged as
follows.

- rows 4–5 and the first two cells of row 3 contain eight walk frames
- rows 1–3 contain eight run frames
- rows 0–1 contain six drag frames
- rows 6–7 contain eight time-driven purr frames
- rows 8–10 contain twelve time-driven fall frames

The purr clip runs once over two seconds. The fall clip runs once over the
existing 2.6-second fall action and holds its final landing frame. The atlas has
42 used cells in total. The two unused cells in the original six rows are still
intentionally transparent.

Each cell is 384×384 pixels. The frame artwork is transparent and has a common
baseline or pivot. Horizontal mirroring is selected from the current heading.
