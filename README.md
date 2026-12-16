# CorbolZ

L'ipotesi di Riemann in un piano cartesiano multidimensionale, con un assistente IA. App per Windows 10/11, in C#, senza dipendenze.

**L'ipotesi di Riemann è un problema aperto: CorbolZ la esplora e mette alla prova le idee, non la dimostra.**

![La finestra di CorbolZ](docs/finestra.png)

## Che cosa fa

- **Vista in 3 e 4 dimensioni più il colore**: Ctrl+trascina ruota nella quarta dimensione (piani XW, YW, ZW).
- **18 viste pronte**: la retta critica, dagli zeri ai primi e ritorno, Davenport–Heilbronn, de Bruijn–Newman, i criteri di Schoenfeld, Robin, Li e Mertens. I parametri hanno un cursore e si animano.
- **Assistente IA** (Claude Code, API Claude, servizi compatibili OpenAI, modello locale): disegna scene, chiede conti che fa CorbolZ, aggiorna il taccuino.
- **Taccuino**: ogni passo è un teorema noto, una deduzione, una verifica numerica, una congettura, una lacuna o è smentito. La *prova D–H* chiede se varrebbe anche per Davenport–Heilbronn, che ha la stessa simmetria ma zeri fuori dalla retta: se sì, non può bastare.
- **Calcola** (formule con numeri complessi) e **JSON** (ogni scena si può cambiare a mano).
- **Grafici dai dati**: una tabella (file `.csv`/`.tsv`, oppure mandata da CorbolCalc o CorbolPad con *Apri in*) diventa una scena: le colonne di numeri sono x, y, z, la quarta dimensione w e il colore; una colonna di testo dà le etichette. Con ⋯ → *Manda i dati a* i punti della scena tornano tabella in CorbolCalc.
- **La memoria di CorbolPrompt come cervello in 3D**: `(brain-map)`, nella sua scheda Lisp, la apre qui, anche in una vista piatta. Un clic su un punto mostra domanda e risposta; l'assistente non le riceve.
- **Aggiornamenti automatici** da GitHub, con controllo SHA-256.

I conti sono in doppia precisione: indizi e controesempi, non dimostrazioni.

Guida completa nella [wiki](https://github.com/corbolma/CorbolZ/wiki), in italiano e inglese (le pagine sono in `wiki\`).

## Installare

Scarica `CorbolZ-Setup-X.Y.Z.exe` da [Releases](https://github.com/corbolma/CorbolZ/releases/latest). Si installa per il solo utente, senza permessi di amministratore.

## Compilare

    build.bat                     crea CorbolZ.exe
    build.bat cli                 crea CorbolZ-cli.exe (/test /calc /render /ask, da PowerShell o cmd)
    build-installer.bat [patch]   crea dist\CorbolZ-Setup-X.Y.Z.exe e ne stampa lo SHA-256

Vedi [Compilare e rilasciare](wiki/Compilare-e-rilasciare.md). Licenza MIT.

### Assistente IA e dati personali

**Assistente IA e dati personali.** Verso i servizi in rete (Claude, Claude Code, OpenAI, Mistral...) nome del PC e dell'utente, email, telefoni, IBAN, codici fiscali e chiavi partono come segnaposti e tornano veri solo sul PC. Con **Stesse impostazioni in tutte le app Corbol** servizio, chiavi, modelli e dati personali sono in comune con le altre app (`%APPDATA%\Corbol\ai.txt`, chiavi cifrate); si possono scegliere anche da CorbolSuite, pulsante **Assistente IA**.
