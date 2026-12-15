[Italiano](Assistente-IA) · **English**

# AI assistant

The assistant gets your question, the current scene, the notebook and images of the view; it answers in plain words and can:
- **draw a new scene** (or open a ready-made view)
- **ask CorbolZ for computations**, which run on your PC and are sent back (up to 4 rounds in a row)
- **add or correct steps** in the notebook

If the scene does not build, CorbolZ sends the error back and it fixes it, up to twice.

## How to ask
- *show me what happens to ζ near the first zero*
- *compare ζ and Davenport–Heilbronn between t = 80 and t = 90*
- *how many zeros are there between t = 0 and t = 1000? are they all on the line?*
- *what does this point mean?* (after clicking it)
- *I have an idea: if zeros repel they cannot leave the line. Where am I wrong?*

The **Find the flaw (AI)** button in the notebook makes it check the whole reasoning, step by step.

## The rules it follows
- it never says the hypothesis is proved; it keeps apart theorem, deduction, numerical evidence, conjecture, gap
- for every argument it asks whether it would also apply to **Davenport–Heilbronn**; if so, it cannot be enough
- it does not invent numbers: it has them computed
- the goal in the notebook stays a gap: the assistant cannot close it

It is still a language model: it can get an argument or a reference wrong. Steps marked as *deduction* must be checked.

## Pictures and dictation
**📎 Attach** (or **Ctrl+V**) sends an image: a sketch, a page, a formula. **🎤 Dictate** opens Windows voice typing (Win+H).

## Services
**⋯ → AI assistant...** menu:

| Service | What you need |
|---|---|
| **Claude Code** (default) | [Claude Code](https://claude.com/claude-code) installed and logged in to your subscription: no key. CorbolZ runs it without tools (it reads no files and runs no commands) and without saving the session |
| **Claude** | an Anthropic API key; Opus, Sonnet or Haiku models |
| **OpenAI-compatible** | address, key and model of a *chat completions* service: OpenAI, OpenRouter, Ollama, LM Studio... |
| **Local assistant on this PC** | no account or key, data stays here. At least 16 GB of RAM |

With the Claude API the **Effort** is chosen in the settings. An answer usually takes 30–60 seconds, longer when computations are needed. **Stop** interrupts. Keys are encrypted with Windows DPAPI.

### Local assistant
A model on your PC with [llama.cpp](https://github.com/ggml-org/llama.cpp): **Ministral 3 8B** (5.6 GB) or **Qwen3.5 9B** (6.1 GB), downloaded once with verified SHA-256. If another Corbol app already downloaded llama.cpp, CorbolZ uses that. At mathematics it is **much weaker** than Claude: fine for simple views, not for checking an argument.

## What is sent
With the local assistant nothing leaves the PC. To the other services, with each request: your text, the last 24 messages of the conversation, the scene (JSON), the notebook, the clicked point, computation results, the views (if enabled) and the images you attach. Nothing else: no files from the PC, no other tabs.
