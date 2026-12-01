# Login screen: exact values from Figma

Source: Figma CSS export of the "Login" frame (canvas 1440 x 1080). The raw export is about 2900 lines, almost all of it vector pieces of the logo and the planet artwork, so only the useful values are listed here. Compare the result with `docs/design/01-login.png`.

## Layout

- Two columns, full viewport height.
  - Left (form): width 484px, background `#FFFFFF`.
  - Right (artwork): takes the rest (956px on the 1440 canvas), background `#2961E0`, with decorative artwork (planets, stars, shooting star) and the white DASHOP logo centered in it.
- Left column logo (colored DASHOP logo): centered horizontally, about 70px from the top (6.5% of 1080), width about 85px.
- Form block: left 70px, top about 370px, width 344px, flex column, gap 24px.

## Form elements (all font: Rubik)

| Element | Style |
|---|---|
| Title "Welcome back" | 600, 24px, line-height 28px, color `#414045` |
| Subtitle "To access your account, please log in using your email and password" | 400, 14px, line-height 21px, color `#121314`. 8px gap under the title |
| Field label ("Email address", "Password") | 400, 12px, line-height 18px, color `#121314` |
| Input | height 38px, full width (344px), background `#FFFFFF`, border `1px solid rgba(18, 19, 20, 0.24)`, radius 4px, padding 0 12px |
| Input placeholder | 400, 12px, color `#B9B9C3` |
| Label + input block | total height 58px (label above, about 20px, then the 38px input). Gap between the two blocks: 24px |
| Button "Log in" | full width, height 37px, padding 10px 16px, background `#2961E0`, radius 99px, text 500, 14px, letter-spacing 0.4px, color `#FFFFFF`, centered |
| Footer row "Need help?" + "Contact Us" | 400, 14px, line-height 21px. "Need help?" color `#121314`, "Contact Us" color `#2961E0`. 8px gap between them. 16px gap between the button and this row |

## Colors (tokens)

- Primary blue: `#2961E0` (named "Secondary - CyberIL" in Figma). Used for the right panel, the button and links.
- Heading text: `#414045`
- Body text: `#121314`
- Placeholder: `#B9B9C3`
- Input border: `rgba(18, 19, 20, 0.24)`
- White: `#FFFFFF`
- Stars in the artwork: white, some at 50% opacity.

## Not in the design (my assumptions)

- Error message (wrong email or password): small red text above the button, Rubik 12px. Pick a clear red such as `#D93025`.
- Disabled button while loading: the same blue at about 60% opacity.
- Input focus: border color `#2961E0`.
- Responsive: left column fixed at 484px, right column fills the rest. On narrow screens (under about 900px) hide the right column and center the form.

## Assets to export from Figma (put them in `frontend/src/assets/`)

- `logo.svg`: the colored DASHOP logo (left column, top). Also used later in the sidebar.
- `login-art.png`: the whole right panel (the "Background" frame, 956 x 1080) exported at 2x, with the white logo included. Used as a CSS background of the right column (`background-size: cover`).
