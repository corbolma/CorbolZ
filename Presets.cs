// Le viste pronte: ognuna è una scena JSON (le virgolette sono scritte ' per leggibilità).
// «Text» è la spiegazione mostrata nella scheda Viste; dove serve dice che cosa è dimostrato e che cosa no.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Linq;
using Corbol;

namespace CorbolZ
{
    class Preset
    {
        public string Id, Group, Title, Text, Note;
        readonly string json;
        public Preset(string id, string group, string title, string note, string text, string json) { Id = id; Group = group; Title = title; Note = note; Text = text; this.json = json; }

        public object Scene()
        {
            var o = (IDictionary<string, object>)AiJson.Json.DeserializeObject(json.Replace('\'', '"'));
            var d = new Dictionary<string, object> { { "title", Title }, { "note", Note } };
            foreach (var kv in o) d[kv.Key] = kv.Value;
            return L.Code == "it" ? d : Translate(d, Labels());
        }

        // Le etichette nelle scene sono scritte in italiano: nelle altre lingue si sostituiscono
        static object Translate(object o, Dictionary<string, string> map)
        {
            var d = o as IDictionary<string, object>;
            var a = o as System.Collections.IList;
            string s = o as string, tr;
            if (s != null) return map.TryGetValue(s, out tr) ? tr : s;
            if (d != null) { var r = new Dictionary<string, object>(); foreach (var kv in d) r[kv.Key] = Translate(kv.Value, map); return r; }
            if (a != null) { var r = new object[a.Count]; for (int i = 0; i < r.Length; i++) r[i] = Translate(a[i], map); return r; }
            return o;
        }

        static readonly string[] Italian =
        {
            "altezza",
            "asse dello zero",
            "asse reale (retta critica)",
            "con lo zero inventato",
            "contributo a λ_n",
            "correlazione delle coppie",
            "distanza r",
            "errore / √x",
            "errore con N zeri",
            "errore vero",
            "frequenza",
            "GUE (in fondo)",
            "H_λ (scalata)",
            "il suo gemello",
            "limite inferiore",
            "limite superiore",
            "N (taglio evidenziato)",
            "numero di zeri",
            "onda",
            "potenze di primi",
            "primi",
            "primi fino a P",
            "Re ξ (scalata)",
            "retta critica",
            "retta critica in 4D",
            "somma sui primi",
            "sopra il tetto",
            "sotto il tetto",
            "striscia 1/2..2",
            "t (H nel punto 2t)",
            "t iniziale",
            "t massimo",
            "taglio a N",
            "tetto e^γ = 1,781",
            "zeri",
            "zeri (σ = 1/2)",
            "zeri di ζ",
            "zeri massimi",
            "zeri usati",
            "zeri usati N",
            "zero fuori dalla retta",
            "zero numero k",
            "β dello zero inventato",
            "γ inventato",
            "ψ con N zeri",
            "ψ(x) esatta",
            "ξ sulla retta (reale)",
            "σ=1/2 a terra",
            "0,8085 + 85,699 i",
            "0,1915 + 85,699 i",
        };

        static Dictionary<string, string> Labels()
        {
            string[] here =
            {
                L.T("altezza", "height"),
                L.T("asse dello zero", "zero axis"),
                L.T("asse reale (retta critica)", "real axis (critical line)"),
                L.T("con lo zero inventato", "with the invented zero"),
                L.T("contributo a λ_n", "contribution to λ_n"),
                L.T("correlazione delle coppie", "pair correlation"),
                L.T("distanza r", "distance r"),
                L.T("errore / √x", "error / √x"),
                L.T("errore con N zeri", "error with N zeros"),
                L.T("errore vero", "true error"),
                L.T("frequenza", "frequency"),
                L.T("GUE (in fondo)", "GUE (back)"),
                L.T("H_λ (scalata)", "H_λ (scaled)"),
                L.T("il suo gemello", "its twin"),
                L.T("limite inferiore", "lower bound"),
                L.T("limite superiore", "upper bound"),
                L.T("N (taglio evidenziato)", "N (highlighted cut)"),
                L.T("numero di zeri", "number of zeros"),
                L.T("onda", "wave"),
                L.T("potenze di primi", "prime powers"),
                L.T("primi", "primes"),
                L.T("primi fino a P", "primes up to P"),
                L.T("Re ξ (scalata)", "Re ξ (scaled)"),
                L.T("retta critica", "critical line"),
                L.T("retta critica in 4D", "critical line in 4D"),
                L.T("somma sui primi", "sum over primes"),
                L.T("sopra il tetto", "above the ceiling"),
                L.T("sotto il tetto", "below the ceiling"),
                L.T("striscia 1/2..2", "strip 1/2..2"),
                L.T("t (H nel punto 2t)", "t (H at 2t)"),
                L.T("t iniziale", "initial t"),
                L.T("t massimo", "maximum t"),
                L.T("taglio a N", "cut at N"),
                L.T("tetto e^γ = 1,781", "ceiling e^γ = 1.781"),
                L.T("zeri", "zeros"),
                L.T("zeri (σ = 1/2)", "zeros (σ = 1/2)"),
                L.T("zeri di ζ", "zeros of ζ"),
                L.T("zeri massimi", "maximum zeros"),
                L.T("zeri usati", "zeros used"),
                L.T("zeri usati N", "zeros used N"),
                L.T("zero fuori dalla retta", "zero off the line"),
                L.T("zero numero k", "zero number k"),
                L.T("β dello zero inventato", "β of the invented zero"),
                L.T("γ inventato", "invented γ"),
                L.T("ψ con N zeri", "ψ with N zeros"),
                L.T("ψ(x) esatta", "exact ψ(x)"),
                L.T("ξ sulla retta (reale)", "ξ on the line (real)"),
                L.T("σ=1/2 a terra", "σ=1/2 on the ground"),
                L.T("0,8085 + 85,699 i", "0.8085 + 85.699 i"),
                L.T("0,1915 + 85,699 i", "0.1915 + 85.699 i"),
            };
            var m = new Dictionary<string, string>();
            for (int i = 0; i < Italian.Length; i++) m[Italian[i]] = here[i];
            return m;
        }

        public static Preset Find(string id) { return All().FirstOrDefault(p => p.Id == id); }

        public static List<Preset> All()
        {
            string g1 = L.T("La retta critica", "The critical line"), g2 = L.T("Zeri e primi", "Zeros and primes"),
                   g3 = L.T("Mettere alla prova", "Putting it to the test"), g4 = L.T("Criteri equivalenti a RH", "Criteria equivalent to RH");
            return new List<Preset>
            {
                new Preset("plane", g1, L.T("Il piano di Riemann: |ζ(σ+it)|", "The Riemann plane: |ζ(σ+it)|"),
                    L.T("Altezza = modulo, colore = fase. La riga bianca è la retta critica σ = 1/2: gli zeri (gialli) stanno tutti lì, fin dove si vede.", "Height = modulus, colour = phase. The white line is the critical line σ = 1/2: all the zeros (yellow) are there, as far as we can see."),
                    L.T("ζ prende un punto del piano (σ, t) e dà un numero complesso: in tutto quattro dimensioni reali. Qui tre sono nello spazio (σ, t, |ζ|) e la quarta, la fase, è il colore. Dove la superficie tocca terra c'è uno zero, e lì la fase fa un giro completo di colori. L'ipotesi di Riemann dice che nella striscia 0 < σ < 1 la superficie tocca terra solo sulla riga bianca. Si vede per i primi zeri, ma una figura non può dirlo per tutti.",
                        "ζ takes a point of the plane (σ, t) and gives a complex number: four real dimensions in all. Here three are in space (σ, t, |ζ|) and the fourth, the phase, is colour. Where the surface touches the ground there is a zero, and the phase makes a full turn of colours around it. The Riemann hypothesis says that in the strip 0 < σ < 1 the surface touches the ground only on the white line. You can see it for the first zeros, but a picture cannot say it for all of them."),
                    @"{'axes':{'x':{'label':'σ = Re s','range':[-0.5,1.5],'length':90},'y':{'label':'t = Im s','range':['t0','t0+40'],'length':190},'z':{'label':'|ζ(s)|','range':[0,4],'length':60}},
                    'params':[{'name':'t0','label':'t iniziale','min':0,'max':600,'step':1,'value':2}],'view':{'yaw':-28,'pitch':38},
                    'objects':[
                     {'type':'surface','name':'|ζ|','u':[-0.5,1.5,90],'v':['t0','t0+40',320],'z':'abs(zeta(u+i*v))','color':'arg(zeta(u+i*v))','colormap':'phase'},
                     {'type':'curve','name':'retta critica','t':['t0','t0+40',500],'x':'0.5','y':'t','z':'abs(zeta(0.5+i*t))','color':'#FFFFFF','width':1.3},
                     {'type':'curve','name':'σ=1/2 a terra','t':['t0','t0+40',2],'x':'0.5','y':'t','z':'0','color':'#FFFFFF','width':0.6},
                     {'type':'points','name':'zeri','n':['N(max(t0,1))+1','N(t0+40)'],'x':'0.5','y':'g(n)','z':'0.04','color':'#FFD84A','size':1.6,'label':'{g(n):0.00}'}]}"),

                new Preset("peaks", g1, L.T("Gli zeri come vette: −log|ζ|", "Zeros as peaks: −log|ζ|"),
                    L.T("Ogni zero è una vetta infinita (tagliata in alto). Le vette sono allineate sulla retta critica; il pozzo è il polo in s = 1.", "Each zero is an infinite peak (cut at the top). The peaks line up on the critical line; the pit is the pole at s = 1."),
                    L.T("Capovolgendo e prendendo il logaritmo gli zeri diventano vette impossibili da non vedere. È la stessa figura da confrontare con «Davenport–Heilbronn», dove alcune vette stanno fuori dalla retta.",
                        "Flipped and in logarithm, zeros become peaks you cannot miss. Compare this picture with \"Davenport–Heilbronn\", where some peaks are off the line."),
                    @"{'axes':{'x':{'label':'σ','range':[-1,2],'length':100},'y':{'label':'t','range':['t0','t0+50'],'length':190},'z':{'label':'−log|ζ(s)|','range':[-2,4],'length':60}},
                    'params':[{'name':'t0','label':'t iniziale','min':-10,'max':600,'step':1,'value':-5}],'view':{'yaw':-35,'pitch':34},
                    'objects':[
                     {'type':'surface','name':'−log|ζ|','u':[-1,2,120],'v':['t0','t0+50',400],'z':'-log(abs(zeta(u+i*v)))','color':'-log(abs(zeta(u+i*v)))','colormap':'heat','color_range':[-2,4]},
                     {'type':'curve','name':'retta critica','t':['t0','t0+50',900],'x':'0.5','y':'t','z':'min(4,-log(abs(zeta(0.5+i*t))))','color':'#4FB3FF','width':1.1}]}"),

                new Preset("graph4d", g1, L.T("Il grafico vero, in 4 dimensioni", "The true graph, in 4 dimensions"),
                    L.T("σ, t, Re ζ e — nella quarta dimensione W — Im ζ. Ctrl + trascina per ruotare nella quarta dimensione, o usa i cursori XW, YW, ZW.", "σ, t, Re ζ and — in the fourth dimension W — Im ζ. Ctrl + drag to rotate in the fourth dimension, or use the XW, YW, ZW sliders."),
                    L.T("Il grafico di ζ è una superficie a due dimensioni dentro lo spazio a quattro: nessuna proiezione in 3D la mostra intera. Ruotando nel piano ZW si passa con continuità dalla parte reale alla parte immaginaria. Uno zero è un punto in cui la superficie incontra il piano (Re ζ = 0, Im ζ = 0), quindi resta fermo qualunque sia la rotazione ZW: i punti gialli non si muovono.",
                        "The graph of ζ is a two-dimensional surface inside four-dimensional space: no 3D projection shows all of it. Rotating in the ZW plane moves continuously from the real part to the imaginary part. A zero is a point where the surface meets the plane (Re ζ = 0, Im ζ = 0), so it stays still under any ZW rotation: the yellow points do not move."),
                    @"{'axes':{'x':{'label':'σ','range':[0,1.2],'length':90},'y':{'label':'t','range':['t0','t0+36'],'length':180},'z':{'label':'Re ζ','range':[-4,4],'length':80},'w':{'label':'Im ζ','range':[-4,4],'length':80}},
                    'params':[{'name':'t0','label':'t iniziale','min':0,'max':400,'step':1,'value':8}],'view':{'yaw':-32,'pitch':26,'rot4':[0,0,30]},
                    'objects':[
                     {'type':'surface','name':'ζ in 4D','u':[0,1.2,60],'v':['t0','t0+36',320],'x':'u','y':'v','z':'re(zeta(u+i*v))','w':'im(zeta(u+i*v))','color':'arg(zeta(u+i*v))','colormap':'phase','opacity':0.9},
                     {'type':'curve','name':'retta critica in 4D','t':['t0','t0+36',700],'x':'0.5','y':'t','z':'re(zeta(0.5+i*t))','w':'im(zeta(0.5+i*t))','color':'#FFFFFF','width':1.4},
                     {'type':'curve','name':'Re ζ = Im ζ = 0','t':['t0','t0+36',2],'x':'0.5','y':'t','z':'0','w':'0','color':'#FFD84A','width':0.5},
                     {'type':'points','name':'zeri','n':['N(max(t0,1))+1','N(t0+36)'],'x':'0.5','y':'g(n)','z':'0','w':'0','color':'#FFD84A','size':1.4,'label':'γ{n}'}]}"),

                new Preset("spiral", g1, L.T("La spirale: ζ lungo una retta verticale", "The spiral: ζ along a vertical line"),
                    L.T("La curva (Re ζ, Im ζ, t) a σ fissato. Con σ = 1/2 attraversa l'asse centrale a ogni zero; sposta σ e smette di toccarlo.", "The curve (Re ζ, Im ζ, t) at fixed σ. With σ = 1/2 it crosses the central axis at every zero; move σ and it stops touching it."),
                    L.T("Muovi il cursore σ: solo a 1/2 la spirale passa per l'asse. RH dice che per ogni altro σ tra 0 e 1 non lo tocca mai, per t grande quanto si vuole. Per σ ≥ 1 è un teorema (Hadamard e de la Vallée Poussin, 1896): da lì discende il teorema dei numeri primi.",
                        "Move the σ slider: only at 1/2 does the spiral go through the axis. RH says that for any other σ between 0 and 1 it never touches it, however large t is. For σ ≥ 1 this is a theorem (Hadamard and de la Vallée Poussin, 1896): the prime number theorem follows from it."),
                    @"{'axes':{'x':{'label':'Re ζ','range':[-3,5],'length':80},'y':{'label':'Im ζ','range':[-4,4],'length':80},'z':{'label':'t','range':[0,'T'],'length':130}},
                    'params':[{'name':'sig','label':'σ','min':0,'max':1.5,'step':0.005,'value':0.5},{'name':'T','label':'t massimo','min':10,'max':150,'step':1,'value':50}],'view':{'yaw':-50,'pitch':14},
                    'objects':[
                     {'type':'curve','name':'asse dello zero','t':[0,'T',2],'x':'0','y':'0','z':'t','color':'#FFD84A','width':0.7},
                     {'type':'curve','name':'ζ(σ+it)','t':[0,'T',4000],'x':'re(zeta(sig+i*t))','y':'im(zeta(sig+i*t))','z':'t','color':'arg(zeta(sig+i*t))','colormap':'phase','width':1.1},
                     {'type':'points','name':'zeri (σ = 1/2)','n':[1,'N(T)'],'x':'0','y':'0','z':'g(n)','color':'#FFD84A','size':1,'label':'{g(n):0.00}'}]}"),

                new Preset("fan", g1, L.T("Il ventaglio: tutta la striscia in un colpo", "The fan: the whole strip at once"),
                    L.T("Le immagini di tutte le rette σ da 1/2 a 2. Il bordo bianco (σ = 1/2) è l'unico che arriva all'asse giallo.", "The images of all lines σ from 1/2 to 2. The white edge (σ = 1/2) is the only one reaching the yellow axis."),
                    L.T("La superficie è fatta dalle spirali di tutti i σ tra 1/2 e 2. Se esistesse uno zero con σ > 1/2, la superficie attraverserebbe l'asse giallo in un punto interno, non sul bordo.",
                        "The surface is made of the spirals for all σ between 1/2 and 2. If there were a zero with σ > 1/2, the surface would cross the yellow axis at an interior point, not at the edge."),
                    @"{'axes':{'x':{'label':'Re ζ','range':[-2,4],'length':80},'y':{'label':'Im ζ','range':[-3,3],'length':80},'z':{'label':'t','range':['t0','t0+25'],'length':120}},
                    'params':[{'name':'t0','label':'t iniziale','min':0,'max':300,'step':1,'value':8}],'view':{'yaw':-60,'pitch':18},
                    'objects':[
                     {'type':'surface','name':'striscia 1/2..2','u':[0.5,2,50],'v':['t0','t0+25',500],'x':'re(zeta(u+i*v))','y':'im(zeta(u+i*v))','z':'v','color':'u','colormap':'viridis','opacity':0.85},
                     {'type':'curve','name':'retta critica','t':['t0','t0+25',1500],'x':'re(zeta(0.5+i*t))','y':'im(zeta(0.5+i*t))','z':'t','color':'#FFFFFF','width':1.1},
                     {'type':'curve','name':'asse dello zero','t':['t0','t0+25',2],'x':'0','y':'0','z':'t','color':'#FFD84A','width':0.9}]}"),

                new Preset("xi", g1, L.T("La simmetria: la funzione ξ", "The symmetry: the function ξ"),
                    L.T("ξ(s) = ξ(1−s): la superficie è uno specchio rispetto alla retta critica. Un eventuale zero fuori dalla retta avrebbe per forza un gemello dall'altra parte.", "ξ(s) = ξ(1−s): the surface is a mirror about the critical line. Any zero off the line would necessarily have a twin on the other side."),
                    L.T("È ζ ripulita dal polo e dagli zeri banali (ingrandita per t grande, altrimenti non si vedrebbe). Sulla retta critica ξ è reale: lì uno zero è un cambio di segno, e i cambi di segno si contano con certezza. La simmetria è un teorema, ma da sola non basta: vale anche per Davenport–Heilbronn, che ha zeri fuori dalla retta.",
                        "This is ζ with the pole and the trivial zeros removed (magnified for large t, otherwise invisible). On the critical line ξ is real: there a zero is a sign change, and sign changes can be counted with certainty. The symmetry is a theorem, but not enough on its own: it also holds for Davenport–Heilbronn, which has zeros off the line."),
                    @"{'axes':{'x':{'label':'σ','range':[-0.5,1.5],'length':100},'y':{'label':'t','range':['t0','t0+45'],'length':190},'z':{'label':'Re ξ (scalata)','range':['-h','h'],'length':70}},
                    'params':[{'name':'t0','label':'t iniziale','min':0,'max':400,'step':1,'value':6},{'name':'h','label':'altezza','min':0.5,'max':30,'step':0.1,'value':7}],'view':{'yaw':-30,'pitch':30},
                    'objects':[
                     {'type':'surface','name':'Re ξ','u':[-0.5,1.5,90],'v':['t0','t0+45',360],'z':'re(xis(u+i*v))','color':'arg(xis(u+i*v))','colormap':'phase','opacity':0.95},
                     {'type':'curve','name':'ξ sulla retta (reale)','t':['t0','t0+45',1200],'x':'0.5','y':'t','z':'re(xis(0.5+i*t))','color':'#FFFFFF','width':1.4},
                     {'type':'points','name':'zeri','n':['N(max(t0,1))+1','N(t0+45)'],'x':'0.5','y':'g(n)','z':'0','color':'#FFD84A','size':1.2,'label':'γ{n}'}]}"),

                new Preset("primes", g2, L.T("Dagli zeri ai primi: la formula esplicita", "From zeros to primes: the explicit formula"),
                    L.T("La gradinata ψ(x) sale di log p a ogni potenza di un primo. Aggiungendo zeri (asse N) l'onda diventa la gradinata.", "The staircase ψ(x) climbs by log p at every prime power. Adding zeros (N axis) the wave becomes the staircase."),
                    L.T("ψ(x) = x − Σ x^ρ/ρ − log 2π − ½ log(1−x⁻²) (von Mangoldt, 1895: un teorema). Ogni zero ρ = ½ + iγ aggiunge un'onda di frequenza γ e ampiezza √x/γ. Muovi N: con pochi zeri si vede solo l'andamento, con cento si leggono i singoli primi.",
                        "ψ(x) = x − Σ x^ρ/ρ − log 2π − ½ log(1−x⁻²) (von Mangoldt, 1895: a theorem). Each zero ρ = ½ + iγ adds a wave of frequency γ and amplitude √x/γ. Move N: with few zeros you only see the trend, with a hundred you can read the individual primes."),
                    @"{'axes':{'x':{'label':'x','range':[2,50],'length':150},'y':{'label':'zeri usati N','range':[0,150],'length':110},'z':{'label':'ψ','range':[0,50],'length':80}},
                    'params':[{'name':'K','label':'N (taglio evidenziato)','min':0,'max':150,'step':1,'value':60}],'view':{'yaw':-76,'pitch':24},
                    'objects':[
                     {'type':'surface','name':'ψ con N zeri','u':[2,50,400],'v':[0,150,76],'z':'psiN(u,floor(v))','color':'psiN(u,floor(v))-psi(u)','colormap':'diverging','color_range':[-2.5,2.5],'opacity':0.9},
                     {'type':'curve','name':'taglio a N','t':[2,50,1600],'x':'t','y':'K','z':'psiN(t,K)+0.3','color':'#FFFFFF','width':1.2},
                     {'type':'curve','name':'ψ(x) esatta','t':[2,50,3000],'x':'t','y':'150','z':'psi(t)','color':'#7CDB5A','width':1.4},
                     {'type':'points','name':'primi','n':[2,50],'if':'isprime(n)','x':'n','y':'0','z':'0','color':'#FF8C28','size':1.2,'label':'{n}'}]}"),

                new Preset("primewave", g2, L.T("La musica dei primi", "The music of the primes"),
                    L.T("Sommando cos(γ log x) su tutti gli zeri, il silenzio si rompe solo sui primi e sulle loro potenze.", "Summing cos(γ log x) over all zeros, the silence breaks only at primes and their powers."),
                    L.T("Gli zeri «sanno» dove sono i primi: la somma −Σ cos(γ log x) cresce senza limite proprio in x = p, p², p³… (formula di Landau, 1911) e si cancella altrove. Attenzione: nella forma con x^ρ il fatto di Landau è un teorema che non suppone RH; quindi vedere le creste non dice nulla su RH.",
                        "The zeros \"know\" where the primes are: the sum −Σ cos(γ log x) grows without bound exactly at x = p, p², p³… (Landau's formula, 1911) and cancels elsewhere. Note: in the form with x^ρ Landau's result is a theorem that does not assume RH; so seeing the ridges says nothing about RH."),
                    @"{'axes':{'x':{'label':'x','range':[1.5,32],'length':160},'y':{'label':'zeri usati N','range':[10,'Nmax'],'length':110},'z':{'label':'−Σcos(γ log x) / N','range':[-0.1,0.45],'length':70}},
                    'params':[{'name':'Nmax','label':'zeri massimi','min':50,'max':2000,'step':10,'value':300}],'view':{'yaw':-66,'pitch':32},
                    'objects':[
                     {'type':'surface','name':'onda','u':[1.5,32,600],'v':[10,'Nmax',60],'z':'primewave(u,v)/v','color':'primewave(u,v)/v','colormap':'heat','color_range':[-0.02,0.25]},
                     {'type':'points','name':'primi','n':[2,32],'if':'isprime(n)','x':'n','y':'10','z':'-0.1','color':'#FF8C28','size':1.3,'label':'{n}'},
                     {'type':'points','name':'potenze di primi','n':[2,32],'if':'Lambda(n)*(1-isprime(n))','x':'n','y':'10','z':'-0.1','color':'#4FB3FF','size':1,'label':'{n}'}]}"),

                new Preset("zerowave", g2, L.T("Dai primi agli zeri (il viaggio inverso)", "From primes to zeros (the way back)"),
                    L.T("Una somma fatta solo con i primi fino a P: aggiungendo primi spuntano le creste, e stanno sugli zeri γ.", "A sum made only of primes up to P: adding primes, ridges appear, and they sit on the zeros γ."),
                    L.T("−Σ Λ(n)/√n · cos(t log n): i primi sono le note, gli zeri sono le risonanze. È la dualità di Fourier tra primi e zeri, la stessa della formula esplicita di Weil.",
                        "−Σ Λ(n)/√n · cos(t log n): primes are the notes, zeros are the resonances. This is the Fourier duality between primes and zeros, the same as in Weil's explicit formula."),
                    @"{'axes':{'x':{'label':'t','range':[8,55],'length':170},'y':{'label':'primi fino a P','range':[5,400],'length':100},'z':{'label':'somma sui primi','length':70}},
                    'params':[],'view':{'yaw':-64,'pitch':30},
                    'objects':[
                     {'type':'surface','name':'onda','u':[8,55,500],'v':[5,400,80],'z':'zerowave(u,v)','color':'zerowave(u,v)','colormap':'heat'},
                     {'type':'points','name':'zeri','n':[1,'N(55)'],'x':'g(n)','y':'5','z':'-5','color':'#FFD84A','size':1.2,'label':'{g(n):0.0}'}]}"),

                new Preset("dh", g3, L.T("Il controesempio: Davenport–Heilbronn", "The counterexample: Davenport–Heilbronn"),
                    L.T("Stessa simmetria di ζ, ma le due vette rosse sono zeri FUORI dalla retta. Ogni dimostrazione di RH deve usare qualcosa che questa funzione non ha.", "Same symmetry as ζ, but the two red peaks are zeros OFF the line. Any proof of RH must use something this function lacks."),
                    L.T("f(s) è una combinazione di due serie di Dirichlet modulo 5: ha un'equazione funzionale come ζ, infiniti zeri sulla retta… e infiniti fuori. Il primo fuori è a 0,8085 + 85,6993 i. Ciò che le manca è il prodotto di Eulero, cioè i numeri primi. Prova del nove: se un ragionamento (grafico o no) usa solo la simmetria e la crescita, varrebbe anche per f, quindi è sbagliato.",
                        "f(s) is a combination of two Dirichlet series modulo 5: it has a functional equation like ζ, infinitely many zeros on the line… and infinitely many off it. The first one off is at 0.8085 + 85.6993 i. What it lacks is the Euler product, i.e. the prime numbers. Acid test: if an argument (graphical or not) uses only symmetry and growth, it would also hold for f, so it is wrong."),
                    @"{'axes':{'x':{'label':'σ','range':[-0.2,1.2],'length':100},'y':{'label':'t','range':['t0','t0+16'],'length':150},'z':{'label':'−log|f(s)|','range':[-1.5,4],'length':65}},
                    'params':[{'name':'t0','label':'t iniziale','min':0,'max':300,'step':0.5,'value':77}],'view':{'yaw':-40,'pitch':36},
                    'objects':[
                     {'type':'surface','name':'−log|f|','u':[-0.2,1.2,120],'v':['t0','t0+16',280],'z':'-log(abs(dh(u+i*v)))','color':'-log(abs(dh(u+i*v)))','colormap':'heat','color_range':[-1.5,4]},
                     {'type':'curve','name':'retta critica','t':['t0','t0+16',900],'x':'0.5','y':'t','z':'min(4,-log(abs(dh(0.5+i*t))))','color':'#4FB3FF','width':1.2},
                     {'type':'points','name':'zero fuori dalla retta','n':[1,1],'x':'0.808517','y':'85.699348','z':'3.8','color':'#FF3B3B','size':2,'label':'0,8085 + 85,699 i'},
                     {'type':'points','name':'il suo gemello','n':[1,1],'x':'0.191483','y':'85.699348','z':'3.8','color':'#FF3B3B','size':2,'label':'0,1915 + 85,699 i'}]}"),

                new Preset("whatif", g3, L.T("E se uno zero fosse fuori? L'effetto sui primi", "What if a zero were off? The effect on primes"),
                    L.T("L'errore (ψ(x) − x)/√x vero è la curva verde. La superficie ci aggiunge uno zero inventato β + iγ: appena β > 1/2, esplode.", "The true error (ψ(x) − x)/√x is the green curve. The surface adds an invented zero β + iγ: as soon as β > 1/2, it blows up."),
                    L.T("RH ⇔ l'errore nel conto dei primi resta dell'ordine di √x (a meno di logaritmi). Uno zero con parte reale β > 1/2 produrrebbe un'oscillazione che cresce come x^(β−1/2): i primi sarebbero distribuiti in modo visibilmente più irregolare. Ma se γ fosse enorme l'ampiezza 1/γ sarebbe minuscola, e l'effetto si vedrebbe solo per x inimmaginabili: per questo i dati numerici non bastano.",
                        "RH ⇔ the error in counting primes stays of order √x (up to logarithms). A zero with real part β > 1/2 would produce an oscillation growing like x^(β−1/2): primes would be visibly more irregular. But if γ were huge the amplitude 1/γ would be tiny, and the effect would show only at unimaginable x: that is why numerical data is not enough."),
                    @"{'axes':{'x':{'label':'log x','range':[1,13.8],'length':150},'y':{'label':'β dello zero inventato','range':[0.5,1],'length':100},'z':{'label':'errore / √x','range':[-6,6],'length':80}},
                    'params':[{'name':'gam','label':'γ inventato','min':5,'max':200,'step':0.5,'value':20}],'view':{'yaw':-58,'pitch':26},
                    'objects':[
                     {'type':'surface','name':'con lo zero inventato','u':[1,13.8,360],'v':[0.5,1,60],'x':'u','y':'v','z':'(psi(exp(u))-exp(u))*exp(-u/2)-2*re(exp((v-0.5+i*gam)*u)/(v+i*gam))','color':'abs(2*re(exp((v-0.5+i*gam)*u)/(v+i*gam)))','colormap':'heat','color_range':[0,6],'opacity':0.92},
                     {'type':'curve','name':'errore vero','t':[1,13.8,2500],'x':'t','y':'0.5','z':'(psi(exp(t))-exp(t))*exp(-t/2)','color':'#7CDB5A','width':1.3}]}"),

                new Preset("flow", g3, L.T("Il flusso del calore: de Bruijn–Newman", "The heat flow: de Bruijn–Newman"),
                    L.T("H_λ lungo λ: rosso positivo, blu negativo. I bordi tra i colori sono gli zeri che si muovono. A λ = 0 (riga bianca) ci sono gli zeri di ζ.", "H_λ along λ: red positive, blue negative. The borders between colours are the moving zeros. At λ = 0 (white line) they are the zeros of ζ."),
                    L.T("Si fa scorrere il tempo λ: in avanti gli zeri si respingono e restano reali, all'indietro si attirano, collidono a coppie e lasciano la retta. Esiste una costante Λ oltre la quale sono tutti reali. RH ⇔ Λ ≤ 0. Si sa che Λ ≥ 0 (Rodgers–Tao, 2018) e Λ ≤ 0,2 (Platt–Trudgian, 2021): se RH è vera, lo è «per un soffio».",
                        "Let the time λ flow: forwards the zeros repel and stay real, backwards they attract, collide in pairs and leave the line. There is a constant Λ beyond which they are all real. RH ⇔ Λ ≤ 0. We know Λ ≥ 0 (Rodgers–Tao, 2018) and Λ ≤ 0.2 (Platt–Trudgian, 2021): if RH is true, it is \"barely\" true."),
                    @"{'axes':{'x':{'label':'t (H nel punto 2t)','range':['t0','t0+40'],'length':170},'y':{'label':'λ','range':[-0.4,0.6],'length':100},'z':{'label':'H_λ (scalata)','range':['-h','h'],'length':60}},
                    'params':[{'name':'t0','label':'t iniziale','min':0,'max':400,'step':1,'value':60},{'name':'h','label':'altezza','min':0.1,'max':4,'step':0.05,'value':1.5}],'view':{'yaw':-72,'pitch':50},
                    'objects':[
                     {'type':'surface','name':'H_λ','u':['t0','t0+40',420],'v':[-0.4,0.6,70],'z':'re(H(v,2u))','color':'re(H(v,2u))','colormap':'diverging','color_range':['-h/4','h/4']},
                     {'type':'curve','name':'λ = 0','t':['t0','t0+40',900],'x':'t','y':'0','z':'re(H(0,2t))','color':'#FFFFFF','width':1.2},
                     {'type':'points','name':'zeri di ζ','n':['N(max(t0,1))+1','N(t0+40)'],'x':'g(n)','y':'0','z':'0','color':'#FFD84A','size':1.2,'label':'γ{n}'}]}"),

                new Preset("collision", g3, L.T("Due zeri che si scontrano e lasciano la retta", "Two zeros colliding and leaving the line"),
                    L.T("−log|H_λ| attorno alla coppia γ315–γ316, molto vicina. Porta λ sotto lo zero: le due vette si fondono, poi si separano in verticale, fuori dall'asse reale.", "−log|H_λ| around the very close pair γ315–γ316. Take λ below zero: the two peaks merge, then split vertically, off the real axis."),
                    L.T("È il meccanismo con cui RH potrebbe fallire: una coppia di zeri che, tornando indietro nel tempo λ, si scontra PRIMA di arrivare a λ = 0. Ogni coppia molto vicina (di «Lehmer») è un quasi-controesempio, e dà un limite inferiore per Λ. La distanza tra gli zeri prevede il punto di scontro: λ ≈ −d²/8, con d la distanza in x = 2t. Qui la previsione è −0,0596 e lo scontro, calcolato, avviene a circa −0,0605.",
                        "This is the mechanism by which RH could fail: a pair of zeros that, going back in time λ, collides BEFORE reaching λ = 0. Every very close (\"Lehmer\") pair is a near-counterexample and gives a lower bound for Λ. The gap predicts the collision: λ ≈ −d²/8, with d the gap in x = 2t. Here the prediction is −0.0596 and the computed collision is at about −0.0605."),
                    @"{'axes':{'x':{'label':'Re z','range':['g(315)+g(316)-2','g(315)+g(316)+2'],'length':110},'y':{'label':'Im z','range':[-1,1],'length':80},'z':{'label':'−log|H_λ|','range':[-1.5,5],'length':60}},
                    'params':[{'name':'lam','label':'λ','min':-0.2,'max':0.1,'step':0.002,'value':-0.05}],'view':{'yaw':-60,'pitch':42},
                    'objects':[
                     {'type':'surface','name':'−log|H|','u':['g(315)+g(316)-2','g(315)+g(316)+2',140],'v':[-1,1,100],'z':'-log(abs(H(lam,u+i*v)))','color':'-log(abs(H(lam,u+i*v)))','colormap':'heat'},
                     {'type':'curve','name':'asse reale (retta critica)','t':['g(315)+g(316)-2','g(315)+g(316)+2',500],'x':'t','y':'0','z':'-log(abs(H(lam,t)))','color':'#4FB3FF','width':1.1}]}"),

                new Preset("pair", g3, L.T("Gli zeri si respingono: Montgomery e le matrici casuali", "Zeros repel: Montgomery and random matrices"),
                    L.T("Quanto spesso due zeri distano r (distanza media = 1): le barre sono gli zeri veri, la curva è 1 − (sin πr / πr)², quella degli autovalori di matrici casuali.", "How often two zeros are r apart (mean distance = 1): bars are the real zeros, the curve is 1 − (sin πr / πr)², that of random-matrix eigenvalues."),
                    L.T("L'accordo (congettura di Montgomery, 1973, supportata dai calcoli di Odlyzko) fa pensare che gli zeri siano lo spettro di un operatore autoaggiunto: se lo si trovasse, RH sarebbe dimostrata (Hilbert–Pólya). Finora nessuno l'ha trovato.",
                        "The agreement (Montgomery's conjecture, 1973, supported by Odlyzko's computations) suggests that zeros are the spectrum of a self-adjoint operator: if found, RH would be proved (Hilbert–Pólya). So far nobody has."),
                    @"{'axes':{'x':{'label':'distanza r','range':[0,3],'length':150},'y':{'label':'zeri usati','range':[0,'Nz'],'length':60},'z':{'label':'frequenza','range':[0,1.4],'length':80}},
                    'params':[{'name':'Nz','label':'numero di zeri','min':200,'max':5000,'step':100,'value':2000}],'view':{'yaw':-64,'pitch':26},
                    'objects':[
                     {'type':'surface','name':'correlazione delle coppie','u':[0.03,3,150],'v':[200,'Nz',30],'z':'pair(0.1*floor(u/0.1)+0.05,0.1,floor(v))','color':'pair(0.1*floor(u/0.1)+0.05,0.1,floor(v))','colormap':'viridis','opacity':0.95},
                     {'type':'curve','name':'GUE','t':[0.001,3,500],'x':'t','y':'0','z':'1-(sin(pi*t)/(pi*t))^2','color':'#FF5C7A','width':1.6},
                     {'type':'curve','name':'GUE (in fondo)','t':[0.001,3,500],'x':'t','y':'Nz','z':'1-(sin(pi*t)/(pi*t))^2','color':'#FF5C7A','width':1.6}]}"),

                new Preset("schoenfeld", g4, L.T("L'errore nei primi resta nel cono", "The prime error stays in the cone"),
                    L.T("RH ⇔ |ψ(x) − x| < √x log²x / 8π per x ≥ 73,2 (Schoenfeld, 1976). La curva dell'errore deve restare tra le pareti.", "RH ⇔ |ψ(x) − x| < √x log²x / 8π for x ≥ 73.2 (Schoenfeld, 1976). The error curve must stay between the walls."),
                    L.T("Le due pareti sono il limite di Schoenfeld diviso √x. La terza dimensione mostra l'errore ricostruito con i primi N zeri: la forma è tutta negli zeri.", "The two walls are Schoenfeld's bound divided by √x. The third dimension shows the error rebuilt from the first N zeros: the shape is all in the zeros."),
                    @"{'axes':{'x':{'label':'log x','range':[4.3,13.8],'length':170},'y':{'label':'zeri usati N','range':[0,200],'length':70},'z':{'label':'(ψ(x) − x) / √x','range':[-8,8],'length':90}},
                    'params':[],'view':{'yaw':-68,'pitch':18},
                    'objects':[
                     {'type':'surface','name':'limite superiore','u':[4.3,13.8,60],'v':[0,200,2],'z':'u^2/(8*pi)','color':'#FF5C7A','opacity':0.25},
                     {'type':'surface','name':'limite inferiore','u':[4.3,13.8,60],'v':[0,200,2],'z':'-u^2/(8*pi)','color':'#FF5C7A','opacity':0.25},
                     {'type':'surface','name':'errore con N zeri','u':[4.3,13.8,500],'v':[0,200,41],'z':'(psiN(exp(u),floor(v))-exp(u))*exp(-u/2)','color':'(psiN(exp(u),floor(v))-exp(u))*exp(-u/2)','colormap':'diverging','color_range':[-1,1]},
                     {'type':'curve','name':'errore vero','t':[4.3,13.8,4000],'x':'t','y':'200','z':'(psi(exp(t))-exp(t))*exp(-t/2)','color':'#7CDB5A','width':0.9}]}"),

                new Preset("robin", g4, L.T("Robin: la somma dei divisori", "Robin: the sum of divisors"),
                    L.T("RH ⇔ σ(n) < e^γ n log log n per ogni n > 5040 (Robin, 1984). I punti rossi superano il tetto: l'ultimo è 5040.", "RH ⇔ σ(n) < e^γ n log log n for every n > 5040 (Robin, 1984). The red points exceed the ceiling: the last is 5040."),
                    L.T("Un criterio fatto solo di numeri interi e divisori. Sono disegnati i multipli di 12; il secondo asse è σ(n)/n. Basterebbe un solo n > 5040 sopra il tetto per smentire RH.", "A criterion made only of integers and divisors. Multiples of 12 are drawn; the second axis is σ(n)/n. A single n > 5040 above the ceiling would disprove RH."),
                    @"{'axes':{'x':{'label':'log n','range':[2,11],'length':160},'y':{'label':'σ(n)/n','range':[1.5,5],'length':60},'z':{'label':'σ(n) / (n log log n)','range':[0.7,2.3],'length':90}},
                    'params':[],'view':{'yaw':-78,'pitch':12},
                    'objects':[
                     {'type':'surface','name':'tetto e^γ = 1,781','u':[2,11,2],'v':[1.5,5,2],'z':'exp(egamma)','color':'#4FB3FF','opacity':0.3},
                     {'type':'points','name':'sotto il tetto','n':[12,48000,12],'if':'sigma(n)<exp(egamma)*n*log(log(n))','x':'log(n)','y':'sigma(n)/n','z':'sigma(n)/(n*log(log(n)))','color':'sigma(n)/n','colormap':'viridis','size':0.45},
                     {'type':'points','name':'sopra il tetto','n':[12,48000,12],'if':'sigma(n)>=exp(egamma)*n*log(log(n))','x':'log(n)','y':'sigma(n)/n','z':'sigma(n)/(n*log(log(n)))','color':'#FF3B3B','size':1.2,'label':'{n:0}'}]}"),

                new Preset("li", g4, L.T("Li: una fila di numeri positivi", "Li: a row of positive numbers"),
                    L.T("RH ⇔ tutti i coefficienti λ_n sono ≥ 0 (Li, 1997). La superficie è il contributo di ciascuno dei primi zeri, i punti arancioni sono i λ_n (divisi per 60).", "RH ⇔ all coefficients λ_n are ≥ 0 (Li, 1997). The surface is the contribution of each of the first zeros, the orange points are λ_n (divided by 60)."),
                    L.T("λ_n = Σ [1 − (1 − 1/ρ)^n]. Se ρ è sulla retta, 1 − 1/ρ sta sul cerchio unitario e ogni addendo è ≥ 0: lo si vede dalla superficie, sempre sopra zero. Uno zero fuori dalla retta porterebbe un addendo che cresce esponenzialmente e prima o poi diventa negativo. Qui i λ_n sono calcolati dagli zeri trovati sulla retta, quindi sono positivi per costruzione: illustrano il criterio, non lo verificano.",
                        "λ_n = Σ [1 − (1 − 1/ρ)^n]. If ρ is on the line, 1 − 1/ρ is on the unit circle and every term is ≥ 0: the surface is always above zero. A zero off the line would bring a term growing exponentially that eventually becomes negative. Here the λ_n are computed from zeros found on the line, so they are positive by construction: they illustrate the criterion, they do not verify it."),
                    @"{'axes':{'x':{'label':'n','range':[0,120],'length':150},'y':{'label':'zero numero k','range':[1,60],'length':90},'z':{'label':'contributo a λ_n','range':[0,4.5],'length':60}},
                    'params':[],'view':{'yaw':-60,'pitch':32},
                    'objects':[
                     {'type':'surface','name':'2 Re[1−(1−1/ρ)^n]','u':[0,120,241],'v':[1,60,60],'z':'2*(1-cos(2*u*atan2(0.5,g(round(v)))))','color':'2*(1-cos(2*u*atan2(0.5,g(round(v)))))','colormap':'viridis'},
                     {'type':'points','name':'λ_n / 60','n':[1,120],'x':'n','y':'60','z':'lic(n)/60','color':'#FF8C28','size':0.9}]}"),

                new Preset("mertens", g4, L.T("Mertens: la passeggiata di μ(n)", "Mertens: the walk of μ(n)"),
                    L.T("RH ⇔ M(x) = Σ μ(n) cresce meno di x^(1/2+ε). Il cammino si arrotola nello spazio (log x, seno del primo zero, M/√x).", "RH ⇔ M(x) = Σ μ(n) grows slower than x^(1/2+ε). The path winds in space (log x, sine of the first zero, M/√x)."),
                    L.T("μ(n) vale ±1 o 0 e sembra un lancio di monete: la somma di x lanci si allontana di circa √x. La congettura più forte |M(x)| < √x è FALSA (Odlyzko–te Riele, 1985), anche se nessuno ha mai scritto un x che la viola: un ottimo promemoria di quanto i grafici possano ingannare. In piena vista c'è il primo zero: M/√x oscilla a ritmo γ₁ = 14,13.",
                        "μ(n) is ±1 or 0 and looks like coin flips: the sum of x flips wanders about √x away. The stronger conjecture |M(x)| < √x is FALSE (Odlyzko–te Riele, 1985), although nobody has ever written down an x that breaks it: an excellent reminder of how pictures can deceive. In plain sight is the first zero: M/√x oscillates at rate γ₁ = 14.13."),
                    @"{'axes':{'x':{'label':'log x','range':[2,13.8],'length':180},'y':{'label':'sin(γ₁ log x)','range':[-1.1,1.1],'length':60},'z':{'label':'M(x)/√x','range':[-1.1,1.1],'length':80}},
                    'params':[],'view':{'yaw':-70,'pitch':16},
                    'objects':[
                     {'type':'surface','name':'+1 (Mertens)','u':[2,13.8,2],'v':[-1.1,1.1,2],'z':'1','color':'#FF5C7A','opacity':0.2},
                     {'type':'surface','name':'−1 (Mertens)','u':[2,13.8,2],'v':[-1.1,1.1,2],'z':'-1','color':'#FF5C7A','opacity':0.2},
                     {'type':'curve','name':'M(x)/√x','t':[2,13.8,7000],'x':'t','y':'sin(g(1)*t)','z':'M(exp(t))*exp(-t/2)','color':'g(1)*t','colormap':'phase','width':0.7}]}")
            };
        }
    }
}
