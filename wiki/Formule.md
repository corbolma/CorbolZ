**Italiano** · [English](Formulas)

# Formule

Si usano nella scheda **Calcola**, nelle scene e nei conti dell'assistente. I numeri sono complessi, in doppia precisione (circa 10–12 cifre per |t| fino a qualche migliaio). Il separatore decimale è il **punto**.

## Scrittura
`+ - * / ^`, parentesi, `|z|`, confronti (`< <= > >= == !=`), prodotto sottinteso (`2i`, `3t`, `2(x+1)`). Costanti: `i`, `pi`, `e`, `egamma`. Si può scrivere anche `ζ`, `ξ`, `π`, `ρ`, `≤`.

| Costrutto | Significato |
|---|---|
| `if(cond, a, b)` | a se la condizione è vera, altrimenti b |
| `sum(k, 1, 20, f)`, `prod(k, 1, 20, f)` | somma, prodotto |

## Elementari
`re im abs arg conj exp log (ln) log10 sqrt sin cos tan sinh cosh tanh asin acos atan atan2 floor ceil round sign min max mod clamp`

## Zeta e sorelle
| Funzione | Cosa |
|---|---|
| `zeta(s)`, `dzeta(s)` | zeta e derivata |
| `eta(s)`, `xi(s)`, `xis(s)` | eta di Dirichlet, ξ, ξ ingrandita per t grande |
| `dh(s)`, `ddh(s)` | Davenport–Heilbronn e derivata |
| `L3(s)`, `L4(s)` | L di Dirichlet modulo 3 e 4 |
| `gamma(s)`, `lgamma(s)`, `hurwitz(s,a)` | Gamma, log Gamma, zeta di Hurwitz |
| `Z(t)`, `theta(t)`, `S(t)` | Z di Hardy, θ di Riemann–Siegel, S(t) |
| `H(lambda, z)` | de Bruijn–Newman, moltiplicata per e^(π\|Re z\|/8)(1+\|Re z\|/4)^(−7/4); \|Re z\| ≤ 1200 |

## Zeri
| Funzione | Cosa |
|---|---|
| `g(n)`, `rho(n)` | n-esimo zero: parte immaginaria, 1/2 + i g(n); n ≤ 10000 |
| `N(T)` | zeri della tabella fino a T |
| `Narg(T)` | zeri di **tutta la striscia** fino a T, dall'argomento di ζ: il controllo indipendente |
| `count(s0,s1,t0,t1)`, `countdh(...)`, `countL4(...)` | zeri nel rettangolo, col principio dell'argomento. `NaN` = il bordo passa su uno zero |
| `root(s)`, `rootdh(s)` | lo zero vicino a s |
| `gap(n)`, `pair(r, larghezza, N)` | distanza normalizzata, correlazione delle coppie |
| `lic(n)` | coefficienti di Li (dagli zeri sulla retta) |

## Primi (fino a 1 000 000)
| Funzione | Cosa |
|---|---|
| `p(n)`, `isprime(n)`, `pix(x)` | n-esimo primo, è primo?, π(x) |
| `psi(x)`, `thetax(x)`, `Lambda(n)` | Chebyshev, von Mangoldt |
| `mu(n)`, `M(x)`, `sigma(n)`, `harm(n)` | Möbius, Mertens, somma dei divisori, armonici |
| `li(x)`, `Ei(x)`, `R(x)` | logaritmo integrale, R di Riemann |
| `psiN(x,N)`, `piN(x,N)` | ψ e π ricostruite con N zeri |
| `primewave(x,N)`, `zerowave(t,P)` | dagli zeri ai primi e viceversa |

## Esempi
```
zeta(2) - pi^2/6
count(0, 1, 0.5, 100)          29 zeri nella striscia fino a t = 100
N(100) - Narg(100)             0: sono tutti sulla retta
rootdh(0.8 + 85.7i)            uno zero fuori dalla retta
psiN(1000.5, 2000) - psi(1000)
sum(k, 1, 100, 1/k^2)
```
