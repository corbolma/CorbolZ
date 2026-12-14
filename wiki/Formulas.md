[Italiano](Formule) · **English**

# Formulas

Used in the **Calculate** tab, in scenes and in the assistant's computations. Numbers are complex, in double precision (about 10–12 digits for |t| up to a few thousand). The decimal separator is the **point**.

## Syntax
`+ - * / ^`, parentheses, `|z|`, comparisons (`< <= > >= == !=`), implicit product (`2i`, `3t`, `2(x+1)`). Constants: `i`, `pi`, `e`, `egamma`. You can also type `ζ`, `ξ`, `π`, `ρ`, `≤`.

| Construct | Meaning |
|---|---|
| `if(cond, a, b)` | a if the condition is true, otherwise b |
| `sum(k, 1, 20, f)`, `prod(k, 1, 20, f)` | sum, product |

## Elementary
`re im abs arg conj exp log (ln) log10 sqrt sin cos tan sinh cosh tanh asin acos atan atan2 floor ceil round sign min max mod clamp`

## Zeta and relatives
| Function | What |
|---|---|
| `zeta(s)`, `dzeta(s)` | zeta and derivative |
| `eta(s)`, `xi(s)`, `xis(s)` | Dirichlet eta, ξ, ξ magnified for large t |
| `dh(s)`, `ddh(s)` | Davenport–Heilbronn and derivative |
| `L3(s)`, `L4(s)` | Dirichlet L modulo 3 and 4 |
| `gamma(s)`, `lgamma(s)`, `hurwitz(s,a)` | Gamma, log Gamma, Hurwitz zeta |
| `Z(t)`, `theta(t)`, `S(t)` | Hardy Z, Riemann–Siegel θ, S(t) |
| `H(lambda, z)` | de Bruijn–Newman, multiplied by e^(π\|Re z\|/8)(1+\|Re z\|/4)^(−7/4); \|Re z\| ≤ 1200 |

## Zeros
| Function | What |
|---|---|
| `g(n)`, `rho(n)` | n-th zero: imaginary part, 1/2 + i g(n); n ≤ 10000 |
| `N(T)` | zeros in the table up to T |
| `Narg(T)` | zeros of the **whole strip** up to T, from the argument of ζ: the independent check |
| `count(s0,s1,t0,t1)`, `countdh(...)`, `countL4(...)` | zeros in the rectangle, by the argument principle. `NaN` = the border passes through a zero |
| `root(s)`, `rootdh(s)` | the zero near s |
| `gap(n)`, `pair(r, width, N)` | normalised spacing, pair correlation |
| `lic(n)` | Li coefficients (from zeros on the line) |

## Primes (up to 1,000,000)
| Function | What |
|---|---|
| `p(n)`, `isprime(n)`, `pix(x)` | n-th prime, is it prime?, π(x) |
| `psi(x)`, `thetax(x)`, `Lambda(n)` | Chebyshev, von Mangoldt |
| `mu(n)`, `M(x)`, `sigma(n)`, `harm(n)` | Möbius, Mertens, sum of divisors, harmonic |
| `li(x)`, `Ei(x)`, `R(x)` | logarithmic integral, Riemann R |
| `psiN(x,N)`, `piN(x,N)` | ψ and π rebuilt from N zeros |
| `primewave(x,N)`, `zerowave(t,P)` | from zeros to primes and back |

## Examples
```
zeta(2) - pi^2/6
count(0, 1, 0.5, 100)          29 zeros in the strip up to t = 100
N(100) - Narg(100)             0: they are all on the line
rootdh(0.8 + 85.7i)            a zero off the line
psiN(1000.5, 2000) - psi(1000)
sum(k, 1, 100, 1/k^2)
```
