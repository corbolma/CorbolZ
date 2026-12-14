**Italiano** · [English](Installation)

# Installazione

## Installare
1. Scarica `CorbolZ-Setup-X.Y.Z.exe` dalla pagina [Releases](https://github.com/corbolma/CorbolZ/releases/latest).
2. Avvialo. Se compare *Windows ha protetto il PC*, vedi [[Domande frequenti|Domande-frequenti]].
3. Scegli le opzioni e clicca **Installa**:
   - **Apri i fogli CorbolZ (.corbolz) con un doppio clic**
   - **Crea un collegamento sul desktop**
   - **Avvia CorbolZ al termine**

![L'installer](https://raw.githubusercontent.com/corbolma/CorbolZ/main/docs/installer.png)

CorbolZ si installa **solo per il tuo utente**, senza permessi di amministratore, in `%LOCALAPPDATA%\Programs\CorbolZ`, con il collegamento nel menu Start e la voce in *Impostazioni → App*.

## Primo avvio
1. Menu **⋯** (in alto a destra) → **Assistente IA...**: scegli il servizio. Con [Claude Code](https://claude.com/claude-code) installato e collegato al tuo account non serve nessuna chiave. Vedi [[Assistente IA|Assistente-IA]].
2. Apri la scheda **Viste** e clicca una vista, oppure scrivi una domanda nella scheda **Assistente** e premi **Chiedi**.

Le viste, i cursori, il taccuino e la calcolatrice funzionano anche senza assistente e senza Internet.

## Aggiornare
CorbolZ controlla **una volta al giorno** se su GitHub c'è una versione nuova. Se c'è:
- nella chat compare un avviso e il pulsante **⋯** diventa arancione;
- nel menu ⋯ compare **Aggiorna a CorbolZ X.Y.Z...**: CorbolZ scarica l'installer, controlla che lo SHA-256 sia quello pubblicato nelle note della release e lo avvia. Impostazioni e lavoro in corso restano.

Nulla viene scaricato senza conferma. Se nelle note manca l'impronta, o è diversa, l'installer **non viene avviato**: si apre la pagina della release. Dal menu ⋯ si può anche **Controlla aggiornamenti** a mano o togliere **Controlla automaticamente (una volta al giorno)**.

Si può anche scaricare il nuovo installer e avviarlo: riconosce la versione installata e la aggiorna.

## Disinstallare
*Impostazioni → App → App installate → CorbolZ → Disinstalla*.

Vengono tolti il programma, i collegamenti, l'associazione dei file `.corbolz`, le impostazioni, il **lavoro non salvato** (scene, taccuino, conversazioni) e il modello locale se l'aveva scaricato CorbolZ. **I fogli `.corbolz` e le immagini che hai salvato restano dove sono.**

## Installazione silenziosa (per l'IT)
```bat
CorbolZ-Setup-X.Y.Z.exe /silent
CorbolZ-Setup-X.Y.Z.exe /silent /force      :: consente di tornare a una versione più vecchia
"%LOCALAPPDATA%\Programs\CorbolZ\Uninstall.exe" /uninstall /silent
```
In silenzio l'installer mantiene le scelte di un'installazione precedente. Codici di uscita: `0` riuscito, `3` versione installata più recente (senza `/force`), `2` errore.

## Dove sono i file
| Cosa | Dove |
|---|---|
| Programma | `%LOCALAPPDATA%\Programs\CorbolZ` |
| Impostazioni e lavoro in corso | `%APPDATA%\CorbolZ` (`settings.txt`, `autosave.corbolz`) |
| Modello dell'assistente locale | `%LOCALAPPDATA%\CorbolZ\ai` |
| Chiavi API | in `settings.txt`, cifrate con DPAPI di Windows (le legge solo il tuo utente su questo PC) |
