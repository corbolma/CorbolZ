**Italiano** · [English](Building-and-releasing)

# Compilare e rilasciare

Non serve Visual Studio: si usa il compilatore C# di .NET Framework 4.x incluso in Windows (`csc.exe`), quindi **C# 5**. L'interfaccia è in WinForms, la vista in WPF (`Viewport3D` dentro un `ElementHost`).

## File
| File | Contenuto |
|---|---|
| `CorbolZ.cs` | avvio, impostazioni, finestra, chat, parametri, file |
| `View4D.cs` | vista 4D: rotazioni, proiezione, mesh, scritte, immagini per l'assistente |
| `Scene.cs` | lettura e calcolo delle scene, colori |
| `Zeta.cs` | ζ (Euler–Maclaurin), zeri e conto N(T), primi, formule esplicite, de Bruijn–Newman |
| `Expr.cs` | formule |
| `Presets.cs` | viste pronte |
| `Assistant.cs` | istruzioni per l'assistente, risposte, passi del taccuino |
| `StepView.cs` | elenco dei passi |
| `Ai.cs`, `AiLocal.cs` | servizi IA; assistente locale |
| `Tabs.cs` | schede |
| `Updater.cs` | controllo degli aggiornamenti su GitHub |
| `Setup.cs` | l'installer, che contiene `CorbolZ.exe` come risorsa |
| `Version.cs`, `Lang.cs` | versione e lingua, condivisi da app e installer |
| `Tests.cs` | prove |
| `lang\`, `lang-check.ps1` | traduzioni |
| `wiki\`, `docs\`, `publish-wiki.ps1` | wiki e immagini |

## Compilare e provare
```bat
build.bat
build.bat cli
build-installer.bat
```
Chiudi CorbolZ prima di compilare, altrimenti l'exe è bloccato. `build.bat cli` crea `CorbolZ-cli.exe`; i comandi si lanciano da PowerShell o cmd (Git Bash trasforma gli argomenti con la barra):

| Comando | Effetto |
|---|---|
| `CorbolZ-cli /test` | prove: valori noti, zeri, Davenport–Heilbronn, primi, aggiornamenti, tutte le viste |
| `CorbolZ-cli /calc "formula"` | calcola |
| `CorbolZ-cli /render all cartella` | le viste in PNG |
| `CorbolZ-cli /ask "domanda" [vista]` | domanda all'assistente |

Ogni testo visibile va scritto con `L.T("italiano", "english")`; poi `lang-check.ps1`. Le etichette nuove delle scene in `Presets.cs` vanno aggiunte anche a `Italian` e `Labels`.

## Nuova versione
```bat
build-installer.bat patch     :: 0.1.0 -> 0.1.1
build-installer.bat minor     :: 0.1.0 -> 0.2.0
build-installer.bat 1.0.0     :: versione esplicita
```

## Pubblicare una release
```bat
git commit -am "CorbolZ 0.1.1: ..."
git tag v0.1.1
git push --follow-tags
gh release create v0.1.1 dist\CorbolZ-Setup-0.1.1.exe --title "CorbolZ 0.1.1" --notes-file note.md
```
Le note **devono** contenere la riga con l'impronta, stampata da `build-installer.bat`:
```
SHA-256: `<hash in minuscolo>`
```
Senza, o con un hash diverso, l'aggiornamento dall'app non avvia l'installer.

## Pubblicare la wiki
La prima volta attiva la wiki (*Settings → Features → Wikis*) e crea una pagina qualsiasi dal sito. Poi:
```bat
powershell -ExecutionPolicy Bypass -File publish-wiki.ps1
```
