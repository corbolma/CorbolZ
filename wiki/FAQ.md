[Italiano](Domande-frequenti) · **English**

# FAQ

### Does CorbolZ prove the Riemann hypothesis?
No. It has been open since 1859. CorbolZ lets you see it and helps test ideas. See [[Reasoning about Riemann|Reasoning-about-Riemann]].

### The assistant says my argument is wrong, but I am convinced
Look at the notebook step: it usually points to the line that does not follow, or to Davenport–Heilbronn as a counterexample. You can redo the computations in the **Calculate** tab. The assistant can be wrong too: ask it to show the exact point.

### Windows says "Windows protected your PC"
It is SmartScreen: the installer is **not digitally signed**. Click **More info → Run anyway**. You can check the file against the SHA-256 hash in the [release](https://github.com/corbolma/CorbolZ/releases) notes:
```powershell
Get-FileHash .\CorbolZ-Setup-X.Y.Z.exe -Algorithm SHA256
```

### "Claude Code is not installed on this PC"
Install it from [claude.com/claude-code](https://claude.com/claude-code) and log in once from a terminal (`claude`). Or choose another service in **⋯ → AI assistant...**.

### "Claude Code closed without answering"
Usually you are not logged in, the subscription reached its limit, or Claude Code is old: CorbolZ uses the `--effort` option. Update it with `claude update`.

### The assistant is slow
It thinks hard, and when it asks for computations there is more than one round. The seconds are shown under the chat; **Stop** interrupts.

### "The scene is too heavy"
The computation exceeds 90 seconds. Reduce the number of points, the t range or the number of zeros. The cost of ζ grows with t.

### The surface has holes
Where it leaves the axis ranges it is cut (for example near the pole at s = 1). Widen `range`.

### `count` returns NaN
The border of the rectangle passes through a zero, or too close to one. Move the borders a little.

### How high can t go?
Views are fine up to a few thousand; the first 10,000 zeros reach about t = 9878. `H` (de Bruijn–Newman) reaches Re z = 1200, i.e. t = 600. Greater heights need other methods and more precision.

### Where does my work go if I close without saving?
It is saved automatically and reopened next time. To really keep it, save it as a `.corbolz` sheet (Ctrl+S).

### How do I update CorbolZ?
**⋯ → Check for updates** menu, or wait for the notice (once a day). See [[Installation]].
