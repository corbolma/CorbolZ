// Quel che CorbolZ mette nella finestra comune delle impostazioni dell'assistente (CorbolAiForm.cs, uguale in tutte le
// app Corbol): il testo introduttivo, le sue opzioni, settings.txt e il suo assistente locale.
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Corbol;

namespace CorbolZ
{
    static class AiSettingsForm
    {
        public static void ShowFor(IWin32Window owner) { AiSettingsWindow.ShowFor(owner, Host()); }

        static AiFormHost Host()
        {
            var h = new AiFormHost
            {
                App = "CorbolZ",
                Intro = L.T("L'assistente ragiona con te, disegna le scene e chiede i conti, che CorbolZ fa sul PC. All'assistente vanno il testo, la scena attuale, il taccuino e, se lo permetti, le viste della scena e le immagini che alleghi. Con Claude Code, se lo permetti, può anche cercare su internet.",
                             "The assistant reasons with you, draws scenes and asks for computations, which CorbolZ runs on this PC. The assistant gets your text, the current scene, the notebook and, if you allow it, views of the scene and the images you attach. With Claude Code, if you allow it, it can also search the internet."),
                EnableText = L.T("Usa l'assistente IA in CorbolZ", "Use the AI assistant in CorbolZ"),
                DefaultEnabled = true, DefaultProvider = AiSettings.ClaudeCode, DefaultEffort = "",
                Get = k => Settings.Get(k, (string)null), Set = (k, v) => Settings.Set(k, v), Remove = Settings.Remove, Save = Settings.Save,
                Protect = Secret.Protect, Unprotect = Secret.Unprotect,
                Anon = () => AiSettings.Anon,
                Local = new LocalHost(),
                LocalNote = L.T("Ministral 3 (Mistral AI) o Qwen3.5 (Alibaba) con llama.cpp. Molto meno capace di Claude in matematica: va bene per le viste semplici. Serve un PC con almeno 16 GB di RAM.",
                             "Ministral 3 (Mistral AI) or Qwen3.5 (Alibaba) with llama.cpp. Much weaker than Claude at mathematics: fine for simple views. Needs a PC with at least 16 GB of RAM.")
            };
            h.Options.Add(new AiOption
            {
                Text = L.T("Mostra all'assistente le viste della scena",
                             "Show the assistant views of the scene"),
                Note = L.T("Così l'assistente vede il risultato e corregge da solo gli errori.",
                             "So the assistant sees the result and fixes mistakes on its own."),
                Get = () => AiSettings.SendImage, Set = v => AiSettings.SendImage = v
            });
            return h;
        }
    }

    // Il catalogo e il llama-server di CorbolZ (AiLocal.cs) visti dalla finestra comune
    sealed class LocalHost : AiLocalHost
    {
        // uno solo per tutta l'app: uno scaricamento fermato deve finire prima che ne parta un altro
        static readonly AiDownloader dl = new AiDownloader();
        static LocalHost current;

        static LocalHost()
        {
            dl.Progress += st =>
            {
                var h = current != null ? current.Progress : null;
                if (h != null) h(new AiLocalProgress { Text = st.Text, Error = st.Error, Done = st.Done, Total = st.Total, Finished = st.Finished });
            };
        }

        public LocalHost()
        {
            current = this;
            DefaultModel = AiCatalog.Recommended().Id;
        }

        static string Variant(bool gpu) { return gpu ? "vulkan" : "cpu"; }

        public override AiLocalModel[] Models()
        {
            var rec = AiCatalog.Recommended();
            return AiCatalog.Models.Select(m => new AiLocalModel
            {
                Id = m.Id, Name = m.Name, Size = m.TotalSize, Info = null, Why = AiCatalog.Unsuitable(m), Recommended = m == rec
            }).ToArray();
        }

        // null per un file .gguf dell'utente: non c'è niente da scaricare
        static AiModel Catalog(string id) { return IsOwnFile(id) ? null : AiCatalog.Find(id); }

        public override long ModelMissing(string id)
        {
            var m = Catalog(id);
            return m == null ? 0 : AiDownloader.ModelMissingBytes(m);
        }
        public override bool EngineReady(bool gpu) { return AiDownloader.LlamaReady(Variant(gpu)); }
        public override long EngineSize(bool gpu) { return AiDownloader.LlamaSize(Variant(gpu)); }
        public override string SharedFrom(string id, bool gpu) { return AiDownloader.LlamaFromOtherApp(Variant(gpu)) ?? AiDownloader.LlamaFromOtherApp("cpu"); }
        public override long UsedBytes() { return AiDownloader.UsedBytes(); }
        public override void RemoveAll() { AiDownloader.RemoveAll(); }
        public override bool Busy { get { return dl.Busy; } }
        public override void Start(string id, bool gpu) { dl.Start(Catalog(id), Variant(gpu)); }
        public override void Cancel() { dl.Cancel(); }
        public override IAiEngine Engine { get { return LocalAi.Instance; } }
        public override void Stop() { LocalAi.Instance.Stop(); }
        public override double MeasureSpeed(bool gpu, CancellationToken cancel) { return LocalAi.Instance.MeasureSpeed(gpu, cancel); }
    }
}
