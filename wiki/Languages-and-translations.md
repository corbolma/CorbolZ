[Italiano](Lingue-e-traduzioni) · **English**

# Languages and translations

## Changing language
**⋯ → Lingua / Language** menu. The language changes at once; tabs, scenes, notebook and conversations are kept. While the assistant is working, wait for it to finish. Scenes already open and steps already written stay in the language they were born in.

The assistant answers in the language you write in.

## Adding a language
Italian and English are in the code; other languages are text files in the `lang` folder of the [repository](https://github.com/corbolma/CorbolZ/tree/main/lang), embedded into the exe and the installer at build time.

1. Copy `lang\_template.txt` to `lang\<code>.txt`, with the Windows code: `de.txt`, `fr.txt`, `es.txt`, `pt-BR.txt`...
2. Write the language name on the first line: `language = Deutsch`
3. Write each translation after ` = `: `New = Neu`
4. Run `powershell -ExecutionPolicy Bypass -File lang-check.ps1` to see what is missing, then `build.bat` and try it.

Rules: the text on the left (English) is the key and must not change; keep `{0}` placeholders and `\n` line breaks; an empty line stays in English; lines with `#` are comments; save as UTF-8.

## Keeping translations up to date
`lang-check.ps1` regenerates `_template.txt` and lists, for every language, **missing** texts, **obsolete** ones and wrong **placeholders**.
