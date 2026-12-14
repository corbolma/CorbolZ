**Italiano** · [English](Reasoning-about-Riemann)

# Ragionare su Riemann

## L'ipotesi in breve
La funzione zeta è ζ(s) = 1 + 1/2^s + 1/3^s + ... per σ = Re s > 1, e si prolunga a tutto il piano complesso tranne s = 1. Eulero (1737) la lega ai **numeri primi**: ζ(s) = Π 1/(1 − p^−s). Riemann (1859) scopre che gli **zeri** di ζ dicono come sono distribuiti i primi.

Gli zeri banali sono −2, −4, −6... Gli altri stanno nella striscia 0 < σ < 1. **L'ipotesi di Riemann: stanno tutti sulla retta σ = 1/2.** È equivalente a dire che l'errore nel conto dei primi è il più piccolo possibile, circa √x.

## Che cosa si sa
| Fatto | Stato |
|---|---|
| gli zeri sono simmetrici rispetto alla retta (Riemann, 1859) | teorema |
| nessuno zero su σ = 1 (Hadamard, de la Vallée Poussin, 1896) | teorema |
| infiniti zeri sulla retta (Hardy, 1914), una frazione positiva (Selberg, 1942), più di 5/12 (Pratt, Robles, Zaharescu, Zeindler, 2020) | teorema |
| tutti sulla retta fino all'altezza 3·10¹² (Platt, Trudgian, 2021) | verifica rigorosa al computer, su un intervallo finito |
| 0 ≤ Λ ≤ 0,2 (Rodgers–Tao, 2018; Platt–Trudgian, 2021); RH ⇔ Λ ≤ 0 | teorema |
| **tutti gli zeri sulla retta** | **aperto** |

## Perché un grafico non basta
- una figura mostra un pezzo finito; l'ipotesi parla di **infiniti** zeri
- l'intuizione numerica qui ha già ingannato: |M(x)| < √x e π(x) < li(x) sembrano vere fin dove si calcola e sono **false**
- alcune quantità, come S(t), crescono così piano che nessun calcolo arriva dove le cose cambiano

Un grafico serve a trovare le idee, a smentirle e a capire **che cosa** andrebbe dimostrato.

## La prova di Davenport–Heilbronn
Esiste una funzione con un'equazione funzionale dello stesso tipo di ζ, infiniti zeri sulla retta... e infiniti **fuori**: il primo a 0,808517 + 85,699348 i. Le manca il prodotto di Eulero, cioè i primi.

Per ogni idea chiediti: **varrebbe anche per lei?**
- *sì* → non può dimostrare l'ipotesi (prova D–H **non superata**)
- *no* → sta usando qualcosa che ζ ha in più, probabilmente i primi (prova **superata**: condizione necessaria, non sufficiente)

Esempio: «ξ è simmetrica, quindi gli zeri stanno sulla retta». La simmetria dice che il riflesso di uno zero è uno zero, non che coincidono. Tra t = 80 e t = 92 CorbolZ conta per ζ 4 zeri, tutti sulla retta; per Davenport–Heilbronn 8, di cui 2 fuori, uno il riflesso dell'altro. L'argomento vale per tutte e due, quindi non prova niente.

![Davenport–Heilbronn](https://raw.githubusercontent.com/corbolma/CorbolZ/main/docs/dh.png)

## Il taccuino
| Stato | Vuol dire |
|---|---|
| **teorema noto** | dimostrato in letteratura, con autore e anno |
| **deduzione (da controllare)** | segue dai passi sopra, se il ragionamento è giusto |
| **verifica numerica** | controllato in un intervallo, in doppia precisione |
| **congettura** | si crede, non si sa |
| **lacuna** | il pezzo che manca |
| **smentito** | non funziona: resta scritto per non rifarlo |
| **idea** | da mettere alla prova |

Un foglio nuovo parte con ciò che si sa e con l'obiettivo come lacuna.

## Come procedere
1. Guarda **Davenport–Heilbronn**, poi **Due zeri che si scontrano**: uno zero semplice non può lasciare la retta da solo, deve prima scontrarsi con un altro.
2. Scrivi l'idea nel taccuino come **idea**.
3. Chiedi all'assistente di smentirla, con i conti e con la prova D–H.
4. Se resiste, scrivi **che cosa** andrebbe dimostrato: quella è la lacuna.
5. Usa **Cerca la falla**.

Se pensi di avere una dimostrazione, il passo dopo è farla leggere a chi se ne occupa: né CorbolZ né un'IA possono certificarla.
