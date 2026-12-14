**Italiano** · [English](Languages-and-translations)

# Lingue e traduzioni

## Cambiare lingua
Menu **⋯ → Lingua / Language**. La lingua cambia subito; restano schede, scene, taccuino e conversazioni. Mentre l'assistente lavora, aspetta che finisca. Le scene già aperte e i passi già scritti restano nella lingua in cui sono nati.

L'assistente risponde nella lingua in cui scrivi.

## Aggiungere una lingua
Italiano e inglese sono nel codice; le altre lingue sono file di testo nella cartella `lang` del [repository](https://github.com/corbolma/CorbolZ/tree/main/lang), incorporati nell'exe e nell'installer quando si compila.

1. Copia `lang\_template.txt` in `lang\<codice>.txt`, con il codice di Windows: `de.txt`, `fr.txt`, `es.txt`, `pt-BR.txt`...
2. Sulla prima riga scrivi il nome della lingua: `language = Deutsch`
3. Scrivi ogni traduzione dopo ` = `: `New = Neu`
4. Lancia `powershell -ExecutionPolicy Bypass -File lang-check.ps1` per vedere cosa manca, poi `build.bat` e prova.

Regole: il testo a sinistra (inglese) è la chiave e non va cambiato; mantieni i segnaposto `{0}` e gli a capo `\n`; una riga vuota resta in inglese; le righe con `#` sono commenti; salva in UTF-8.

## Tenere aggiornate le traduzioni
`lang-check.ps1` rigenera `_template.txt` e per ogni lingua elenca i testi **mancanti**, quelli **obsoleti** e i **segnaposto** sbagliati.
