[Italiano](Guida-utente) · **English**

# User guide

## The window
- **Top**: the toolbar and the **tabs**; each tab is a sheet with its own scene, notebook, conversation and undo/redo.
- **Left**: the view. Below it, the **sliders** of the scene parameters and, when there is a fourth dimension, those of the 4D rotation.
- **Right**: five tabs: **Assistant**, **Views**, **Notebook**, **Calculate**, **JSON**.
- **Bottom**: the zero check, the scene dimensions and errors.

The green text *first N zeros on the line, N(T) matches* is a small check of the hypothesis made at every start: the zeros found on the line (sign changes of Z(t)) are as many as those of the **whole** strip up to that height, counted with the argument of ζ. It is in double precision: evidence, not a proof.

## Moving around
| Gesture | Effect |
|---|---|
| drag | rotate |
| **Ctrl + drag** | rotate in the **fourth dimension** (horizontal XW, vertical ZW; with Shift also YW) |
| right button, or Shift + drag | pan |
| wheel | zoom |
| double-click | fit |
| click a point | shows its coordinates; the assistant knows it is "this point" |

Buttons: **Perspective**, **Front**, **Top**, **Right** (keys 1–4), **Fit**, **Spin** (key G: spins the scene, in 4D if it has a fourth dimension), **Dark background**, **Copy image**, **Save image...** (PNG at twice the resolution).

## The fourth dimension
The graph of ζ lives in four real dimensions: the point (σ, t) and the value (Re ζ, Im ζ). Three are in the space you see, the fourth (**W**, in orange) shows when you rotate: the **XW**, **YW** and **ZW** sliders turn the object in those planes and CorbolZ projects the result to 3D. At 0° W is hidden; with ZW at 90° you see it in place of Z. The grey edges are those of a hypercube.

## The map of the memory
*Since 0.6.0.* In the Lisp tab of **CorbolPrompt** (0.15.0 or newer) `(brain-map)` draws its memory here: each point is a question already asked with its answer, closer to the centre the more you use it.

![The memory as a 3D brain](https://raw.githubusercontent.com/corbolma/CorbolZ/main/docs/cervello.png)

- The buttons above the drawing change the view: **3D brain** turns like the other scenes; **Flat** is seen from above, drag to move it and use the wheel to zoom.
- The **Days without using them** slider (with CorbolPrompt 0.16.0 or newer) shows where the knowledge will end up if you stop using it; **▶** animates it.
- A **click on a point** writes its question and answer in the **Assistant** tab.
- It is a **private** scene: the assistant receives neither the drawing nor those texts, the other apps cannot read it and autosave skips it. **Save** and **Save image...** do write it to disk, if you ask for it.

## Parameters
If the scene has parameters (σ, the number of zeros, λ...) sliders appear: the scene is recomputed as you move them. **▶** animates them back and forth.

## Notebook
The steps of the reasoning, with their status and scene. Double-click: show the scene of the step. See [[Reasoning about Riemann|Reasoning-about-Riemann]].

![The notebook](https://raw.githubusercontent.com/corbolma/CorbolZ/main/docs/taccuino.png)

- **Find the flaw (AI)**: the assistant acts as a strict referee
- **New step...**, **Edit...**, **Delete**
- **Export (Markdown)...**: the notebook as text

## Calculate
A formula, Enter, the result. For example `zeta(0.5+14.1347i)`, `count(0,1,0.5,100)`, `g(1000)`. See [[Formulas]].

## JSON
The scene as it is written. Edit it by hand and press **Apply** (Ctrl+Enter). See [[The JSON scene|JSON-scene]].

## Files
**Save** writes a `.corbolz` sheet: scene, notebook and conversation. **Open** also reads a `.json` scene. Current work is saved automatically and reopened next time.

## Keys
| Key | Effect |
|---|---|
| Ctrl+N, Ctrl+O, Ctrl+S, Ctrl+Shift+S | new, open, save, save as |
| Ctrl+Z, Ctrl+Y | undo, redo (outside text boxes) |
| Ctrl+Tab, Ctrl+W | next tab, close tab |
| 1, 2, 3, 4, G | views and spin |
| Enter / Shift+Enter | ask / new line |
| Ctrl+V in the request | attach the copied image |
