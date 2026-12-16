**Italiano** · [English](User-guide)

# Guida utente

## La finestra
- **In alto** la barra dei comandi e le **schede**: ogni scheda è un foglio con la sua scena, il taccuino, la conversazione e annulla/ripeti.
- **A sinistra** la vista. Sotto, i **cursori** dei parametri della scena e, se c'è la quarta dimensione, quelli della rotazione 4D.
- **A destra** cinque schede: **Assistente**, **Viste**, **Taccuino**, **Calcola**, **JSON**.
- **In basso** il controllo sugli zeri, le dimensioni della scena e gli errori.

La scritta verde *primi N zeri sulla retta, il conto N(T) torna* è un piccolo controllo dell'ipotesi fatto a ogni avvio: gli zeri trovati sulla retta (come cambi di segno di Z(t)) sono tanti quanti ne ha **tutta** la striscia fino a quell'altezza, contati con l'argomento di ζ. È in doppia precisione: un indizio, non una dimostrazione.

## Muoversi
| Gesto | Effetto |
|---|---|
| trascina | ruota |
| **Ctrl + trascina** | ruota nella **quarta dimensione** (orizzontale XW, verticale ZW; con Maiusc anche YW) |
| tasto destro, o Maiusc + trascina | sposta |
| rotellina | zoom |
| doppio clic | inquadra |
| clic su un punto | ne mostra le coordinate; l'assistente sa che è «questo punto» |

Pulsanti: **Prospettiva**, **Fronte**, **Alto**, **Destra** (tasti 1–4), **Inquadra**, **Gira** (tasto G: fa girare la scena, in 4D se ha la quarta dimensione), **Sfondo scuro**, **Copia immagine**, **Salva immagine...** (PNG al doppio della risoluzione).

## La quarta dimensione
Il grafico di ζ vive in quattro dimensioni reali: il punto (σ, t) e il valore (Re ζ, Im ζ). Tre stanno nello spazio che vedi, la quarta (**W**, in arancione) si vede ruotando: i cursori **XW**, **YW** e **ZW** girano l'oggetto in quei piani e CorbolZ proietta il risultato in 3D. A 0° la W è nascosta; con ZW a 90° si vede al posto della Z. Gli spigoli grigi sono quelli di un ipercubo.

## La mappa della memoria
*Dalla 0.6.0.* Nella scheda Lisp di **CorbolPrompt** (dalla 0.15.0) `(brain-map)` disegna qui la sua memoria: ogni punto è una domanda già fatta con la sua risposta, più vicina al centro se la usi di più.

![La memoria come cervello in 3D](https://raw.githubusercontent.com/corbolma/CorbolZ/main/docs/cervello.png)

- I pulsanti sopra il disegno cambiano vista: **Cervello 3D** si gira come le altre scene; **Piatta** è vista dall'alto, si sposta trascinando e si ingrandisce con la rotellina.
- Il cursore **Giorni senza usarle** (con CorbolPrompt 0.16.0 o più nuovo) mostra dove finiranno le conoscenze se non le usi più; **▶** lo anima.
- Un **clic su un punto** scrive domanda e risposta nella scheda **Assistente**.
- È una scena **privata**: l'assistente non riceve né il disegno né quei testi, le altre app non la leggono e il salvataggio automatico la salta. **Salva** e **Salva immagine...** invece la scrivono su disco, se lo chiedi tu.

## Parametri
Se la scena ha parametri (σ, il numero di zeri, λ...) compaiono i cursori: la scena si ricalcola mentre li muovi. **▶** li anima avanti e indietro.

## Taccuino
I passi del ragionamento, con il loro stato e la loro scena. Doppio clic: mostra la scena del passo. Vedi [[Ragionare su Riemann|Ragionare-su-Riemann]].

![Il taccuino](https://raw.githubusercontent.com/corbolma/CorbolZ/main/docs/taccuino.png)

- **Cerca la falla (IA)**: l'assistente fa il revisore severo
- **Nuovo passo...**, **Modifica...**, **Elimina**
- **Esporta (Markdown)...**: il taccuino come testo

## Calcola
Una formula, Invio, il risultato. Per esempio `zeta(0.5+14.1347i)`, `count(0,1,0.5,100)`, `g(1000)`. Vedi [[Formule]].

## JSON
La scena com'è scritta. Si cambia a mano e si preme **Applica** (Ctrl+Invio). Vedi [[La scena JSON|Scena-JSON]].

## File
**Salva** scrive un foglio `.corbolz`: scena, taccuino e conversazione. **Apri** legge anche una scena `.json`. Il lavoro in corso si salva da solo e si ritrova alla riapertura.

## Tasti
| Tasto | Effetto |
|---|---|
| Ctrl+N, Ctrl+O, Ctrl+S, Ctrl+Maiusc+S | nuovo, apri, salva, salva con nome |
| Ctrl+Z, Ctrl+Y | annulla, ripeti (fuori dalle caselle di testo) |
| Ctrl+Tab, Ctrl+W | scheda successiva, chiudi la scheda |
| 1, 2, 3, 4, G | viste e rotazione |
| Invio / Maiusc+Invio | chiedi / a capo |
| Ctrl+V nella richiesta | allega l'immagine copiata |
