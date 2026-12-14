**Italiano** · [English](FAQ)

# Domande frequenti

### CorbolZ dimostra l'ipotesi di Riemann?
No. È un problema aperto dal 1859. CorbolZ la fa vedere e aiuta a mettere alla prova le idee. Vedi [[Ragionare su Riemann|Ragionare-su-Riemann]].

### L'assistente dice che un mio argomento è sbagliato, ma io sono convinto
Guarda il passo del taccuino: di solito indica la riga che non segue, o Davenport–Heilbronn come controesempio. Puoi rifare i conti nella scheda **Calcola**. L'assistente può sbagliare anche lui: chiedigli di mostrarti il punto preciso.

### Windows dice "Windows ha protetto il PC"
È SmartScreen: l'installer **non è firmato digitalmente**. Clicca **Ulteriori informazioni → Esegui comunque**. Puoi verificare il file con l'hash SHA-256 scritto nelle note della [release](https://github.com/corbolma/CorbolZ/releases):
```powershell
Get-FileHash .\CorbolZ-Setup-X.Y.Z.exe -Algorithm SHA256
```

### "Claude Code non è installato su questo PC"
Installalo da [claude.com/claude-code](https://claude.com/claude-code) e fai il login una volta da un terminale (`claude`). Oppure scegli un altro servizio in **⋯ → Assistente IA...**.

### "Claude Code si è chiuso senza rispondere"
Di solito manca il login, l'abbonamento ha raggiunto il limite, o la versione di Claude Code è vecchia: CorbolZ usa l'opzione `--effort`. Aggiornalo con `claude update`.

### L'assistente ci mette tanto
Ragiona a fondo, e se chiede conti i giri sono più di uno. I secondi si vedono sotto la chat; **Ferma** interrompe.

### "La scena è troppo pesante"
Il calcolo supera i 90 secondi. Riduci il numero di punti, l'intervallo di t o il numero di zeri. Il costo di ζ cresce con t.

### La superficie ha dei buchi
Dove esce dall'intervallo degli assi viene tagliata (per esempio vicino al polo in s = 1). Allarga `range`.

### `count` risponde NaN
Il bordo del rettangolo passa su uno zero, o ci va troppo vicino. Sposta un po' i bordi.

### Fino a quanto si può salire con t?
Le viste vanno bene fino a qualche migliaio; i primi 10 000 zeri arrivano a circa t = 9878. `H` (de Bruijn–Newman) arriva a Re z = 1200, cioè t = 600. Per altezze maggiori servono altri metodi e più precisione.

### Dove finisce il mio lavoro se chiudo senza salvare?
Si salva da solo e lo ritrovi alla riapertura. Per tenerlo davvero salvalo come foglio `.corbolz` (Ctrl+S).

### Come aggiorno CorbolZ?
Menu **⋯ → Controlla aggiornamenti**, oppure aspetta l'avviso (una volta al giorno). Vedi [[Installazione]].
