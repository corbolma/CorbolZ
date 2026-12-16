**Italiano** · [English](JSON-scene)

# La scena JSON

Ogni scena è un oggetto JSON (scheda **JSON**). Dove c'è un numero si può mettere una [formula](Formule).

```json
{
  "title": "La spirale",
  "note": "riga sotto il titolo",
  "axes": {
    "x": {"label": "Re ζ", "range": [-3, 5], "length": 80},
    "y": {"label": "Im ζ", "range": [-4, 4], "length": 80},
    "z": {"label": "t", "range": [0, "T"], "length": 130}
  },
  "params": [
    {"name": "sig", "label": "σ", "min": 0, "max": 1.5, "step": 0.005, "value": 0.5},
    {"name": "T", "label": "t massimo", "min": 10, "max": 150, "step": 1, "value": 50}
  ],
  "view": {"yaw": -50, "pitch": 14},
  "objects": [
    {"type": "curve", "name": "ζ", "t": [0, "T", 4000],
     "x": "re(zeta(sig+i*t))", "y": "im(zeta(sig+i*t))", "z": "t",
     "color": "arg(zeta(sig+i*t))", "colormap": "phase"},
    {"type": "points", "name": "zeri", "n": [1, "N(T)"],
     "x": "0", "y": "0", "z": "g(n)", "color": "#FFD84A", "label": "{g(n):0.00}"}
  ]
}
```

## Assi
`x`, `y`, `z` (verso l'alto) e, facoltativo, `w` (quarta dimensione). `range` si può omettere (automatico): mettilo quando ci sono poli. `length` è la lunghezza disegnata (20–400).

## Parametri
Al massimo 8, diventano cursori. Nomi vietati: `i e pi s u v t n`.

## Vista
`yaw`, `pitch` (gradi), `rot4: [XW, YW, ZW]`, `persp` (0 = proiezione ortogonale dalla quarta dimensione, fino a 1).

## Oggetti
| Tipo | Campi | Limiti |
|---|---|---|
| `surface` | `u: [da, a, quanti]`, `v: [...]`, variabili `u`, `v`, `s` = u + i v | 60 000 punti |
| `curve` | `t: [da, a, quanti]`, variabile `t`, `width` | 8 000 punti |
| `points` | `n: [da, a, passo]`, variabile `n`, `if` per tenerne solo alcuni, `size`, `label` | 4 000 punti |
| `text` | `at: [x, y, z, w]`, `text` | |

Coordinate `x`, `y`, `z`, `w`. `color`: `"#rrggbb"` o una formula con `colormap` (`phase` per gli angoli, `viridis`, `heat`, `diverging`, `gray`) e, se serve, `color_range`. `opacity` da 0,05 a 1. Nelle scritte `{formula:formato}`. Al massimo 40 oggetti; una scena che richiede più di 90 secondi viene fermata.

`"back": false` su una superficie trasparente mostra solo lo strato più vicino: un solido chiuso resta uniforme.

## Più viste, disegni piani, schede
*Dalla 0.6.0.*

| Campo della scena | Effetto |
|---|---|
| `views: [{"name": "...", "objects": [...]}, ...]` | più viste della stessa scena, con un pulsante per ognuna; quello che una vista scrive prende il posto di quello della scena |
| `show` | la vista che si vede (da 0) |
| `flat: true` | disegno piano in x e y, visto dall'alto: non si gira |
| `frame: false` | senza la scatola degli assi |
| `cards: [["domanda", "risposta", "nota"], ...]` | testi da scrivere nella scheda **Assistente** al clic. Un oggetto `points` con `data` li richiama per numero (da 0): `"data": {"rows": [...], "cards": [0, 1, ...]}` |
| `private: true` | la scena non va all'assistente né alle altre app, e non si salva da sola |
