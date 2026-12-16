[Italiano](Scena-JSON) · **English**

# The JSON scene

Each scene is a JSON object (**JSON** tab). Wherever there is a number you can put a [formula](Formulas).

```json
{
  "title": "The spiral",
  "note": "line under the title",
  "axes": {
    "x": {"label": "Re ζ", "range": [-3, 5], "length": 80},
    "y": {"label": "Im ζ", "range": [-4, 4], "length": 80},
    "z": {"label": "t", "range": [0, "T"], "length": 130}
  },
  "params": [
    {"name": "sig", "label": "σ", "min": 0, "max": 1.5, "step": 0.005, "value": 0.5},
    {"name": "T", "label": "maximum t", "min": 10, "max": 150, "step": 1, "value": 50}
  ],
  "view": {"yaw": -50, "pitch": 14},
  "objects": [
    {"type": "curve", "name": "ζ", "t": [0, "T", 4000],
     "x": "re(zeta(sig+i*t))", "y": "im(zeta(sig+i*t))", "z": "t",
     "color": "arg(zeta(sig+i*t))", "colormap": "phase"},
    {"type": "points", "name": "zeros", "n": [1, "N(T)"],
     "x": "0", "y": "0", "z": "g(n)", "color": "#FFD84A", "label": "{g(n):0.00}"}
  ]
}
```

## Axes
`x`, `y`, `z` (upwards) and, optionally, `w` (fourth dimension). `range` can be omitted (automatic): give it when there are poles. `length` is the drawn length (20–400).

## Parameters
At most 8, they become sliders. Forbidden names: `i e pi s u v t n`.

## View
`yaw`, `pitch` (degrees), `rot4: [XW, YW, ZW]`, `persp` (0 = orthogonal projection from the fourth dimension, up to 1).

## Objects
| Type | Fields | Limits |
|---|---|---|
| `surface` | `u: [from, to, count]`, `v: [...]`, variables `u`, `v`, `s` = u + i v | 60,000 points |
| `curve` | `t: [from, to, count]`, variable `t`, `width` | 8,000 points |
| `points` | `n: [from, to, step]`, variable `n`, `if` to keep only some, `size`, `label` | 4,000 points |
| `text` | `at: [x, y, z, w]`, `text` | |

Coordinates `x`, `y`, `z`, `w`. `color`: `"#rrggbb"` or a formula with a `colormap` (`phase` for angles, `viridis`, `heat`, `diverging`, `gray`) and, if needed, `color_range`. `opacity` from 0.05 to 1. In labels `{formula:format}`. At most 40 objects; a scene needing more than 90 seconds is stopped.

`"back": false` on a transparent surface shows only the nearest layer: a closed solid stays uniform.

## Several views, flat drawings, cards
*Since 0.6.0.*

| Scene field | Effect |
|---|---|
| `views: [{"name": "...", "objects": [...]}, ...]` | several views of the same scene, with a button for each; what a view writes replaces what the scene says |
| `show` | the view on screen (from 0) |
| `flat: true` | flat drawing in x and y, seen from above: it does not turn |
| `frame: false` | without the box of the axes |
| `cards: [["question", "answer", "note"], ...]` | texts to write in the **Assistant** tab on a click. A `points` object with `data` refers to them by number (from 0): `"data": {"rows": [...], "cards": [0, 1, ...]}` |
| `private: true` | the scene does not go to the assistant or to the other apps, and is not autosaved |
