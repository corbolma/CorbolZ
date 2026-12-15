**Italiano** · [English](AI-assistant)

# Assistente IA

L'assistente riceve la domanda, la scena attuale, il taccuino e le immagini della vista; risponde in parole semplici e può:
- **disegnare una scena nuova** (o aprire una vista pronta)
- **chiedere conti** a CorbolZ, che li fa sul PC e gli rimanda i risultati (fino a 4 giri di fila)
- **aggiungere o correggere passi** nel taccuino

Se la scena non si costruisce, CorbolZ gli rimanda l'errore e lui la corregge, fino a 2 volte.

## Come chiedere
- *fammi vedere che cosa succede a ζ vicino al primo zero*
- *confronta ζ e Davenport–Heilbronn tra t = 80 e t = 90*
- *quanti zeri ci sono tra t = 0 e t = 1000? sono tutti sulla retta?*
- *che cosa vuol dire questo punto?* (dopo averlo cliccato)
- *ho un'idea: se gli zeri si respingono non possono lasciare la retta. Dove sbaglio?*

Il pulsante **Cerca la falla (IA)** nel taccuino gli fa controllare tutto il ragionamento, passo per passo.

## Le regole che segue
- non dice mai che l'ipotesi è dimostrata; distingue teorema, deduzione, indizio numerico, congettura, lacuna
- per ogni argomento chiede se varrebbe anche per **Davenport–Heilbronn**; se sì, non può bastare
- non inventa numeri: li fa calcolare
- l'obiettivo nel taccuino resta una lacuna: non è lui a poterlo chiudere

Resta un modello linguistico: può sbagliare un ragionamento o un riferimento. I passi che segna come *deduzione* vanno controllati.

## Foto e dettatura
**📎 Allega** (o **Ctrl+V**) manda un'immagine: uno schizzo, una pagina, una formula. **🎤 Detta** apre la dettatura di Windows (Win+H).

## Servizi
Menu **⋯ → Assistente IA...**:

| Servizio | Cosa serve |
|---|---|
| **Claude Code** (predefinito) | [Claude Code](https://claude.com/claude-code) installato e collegato al tuo abbonamento: nessuna chiave. CorbolZ lo avvia senza strumenti (non legge file né esegue comandi) e senza salvare la sessione |
| **Claude** | una chiave API di Anthropic; modelli Opus, Sonnet o Haiku |
| **Compatibile OpenAI** | indirizzo, chiave e modello di un servizio *chat completions*: OpenAI, OpenRouter, Ollama, LM Studio... |
| **Assistente locale sul PC** | niente account né chiave, i dati non escono. Almeno 16 GB di RAM |

Con l'API di Claude l'**Impegno** si sceglie nelle impostazioni. Una risposta richiede di solito 30–60 secondi, di più se servono conti. **Ferma** interrompe. Le chiavi sono cifrate con DPAPI di Windows.

### Assistente locale
Un modello sul tuo PC con [llama.cpp](https://github.com/ggml-org/llama.cpp): **Ministral 3 8B** (5,6 GB) o **Qwen3.5 9B** (6,1 GB), scaricati una volta sola con SHA-256 verificato. Se un'altra app Corbol ha già scaricato llama.cpp, CorbolZ usa quello. In matematica è **molto meno capace** di Claude: va bene per le viste semplici, non per controllare un ragionamento.

## Cosa viene inviato
Con l'assistente locale non esce niente dal PC. Agli altri servizi, a ogni richiesta: il testo, gli ultimi 24 messaggi della conversazione, la scena (JSON), il taccuino, il punto cliccato, i risultati dei conti, le viste (se attive) e le immagini che alleghi. Nient'altro: niente file del PC, niente altre schede.
