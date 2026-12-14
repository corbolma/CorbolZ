[Italiano](Ragionare-su-Riemann) · **English**

# Reasoning about Riemann

## The hypothesis in short
The zeta function is ζ(s) = 1 + 1/2^s + 1/3^s + ... for σ = Re s > 1, and extends to the whole complex plane except s = 1. Euler (1737) links it to the **prime numbers**: ζ(s) = Π 1/(1 − p^−s). Riemann (1859) finds that the **zeros** of ζ tell how the primes are distributed.

The trivial zeros are −2, −4, −6... The others are in the strip 0 < σ < 1. **The Riemann hypothesis: they are all on the line σ = 1/2.** It is equivalent to saying that the error in counting primes is as small as possible, about √x.

## What is known
| Fact | Status |
|---|---|
| zeros are symmetric about the line (Riemann, 1859) | theorem |
| no zeros on σ = 1 (Hadamard, de la Vallée Poussin, 1896) | theorem |
| infinitely many zeros on the line (Hardy, 1914), a positive proportion (Selberg, 1942), more than 5/12 (Pratt, Robles, Zaharescu, Zeindler, 2020) | theorem |
| all on the line up to height 3·10¹² (Platt, Trudgian, 2021) | rigorous computer verification, on a finite range |
| 0 ≤ Λ ≤ 0.2 (Rodgers–Tao, 2018; Platt–Trudgian, 2021); RH ⇔ Λ ≤ 0 | theorem |
| **all zeros on the line** | **open** |

## Why a picture is not enough
- a picture shows a finite piece; the hypothesis is about **infinitely many** zeros
- numerical intuition has already failed here: |M(x)| < √x and π(x) < li(x) look true as far as one computes and are **false**
- some quantities, like S(t), grow so slowly that no computation reaches where things change

A picture is for finding ideas, refuting them and understanding **what** should be proved.

## The Davenport–Heilbronn test
There is a function with a functional equation of the same kind as ζ, infinitely many zeros on the line... and infinitely many **off** it: the first at 0.808517 + 85.699348 i. It lacks the Euler product, i.e. the primes.

For every idea ask: **would it also apply to this function?**
- *yes* → it cannot prove the hypothesis (D–H test **failed**)
- *no* → it uses something extra that ζ has, probably the primes (test **passed**: necessary, not sufficient)

Example: "ξ is symmetric, so the zeros are on the line". Symmetry says that the mirror image of a zero is a zero, not that they coincide. Between t = 80 and t = 92 CorbolZ counts 4 zeros for ζ, all on the line; for Davenport–Heilbronn 8, of which 2 off the line, mirror images of each other. The argument applies to both, so it proves nothing.

![Davenport–Heilbronn](https://raw.githubusercontent.com/corbolma/CorbolZ/main/docs/dh.png)

## The notebook
| Status | Meaning |
|---|---|
| **known theorem** | proved in the literature, with author and year |
| **deduction (to be checked)** | follows from the steps above, if the argument is right |
| **numerical check** | checked on a range, in double precision |
| **conjecture** | believed, not known |
| **gap** | the missing piece |
| **refuted** | does not work: kept so as not to redo it |
| **idea** | to be tested |

A new sheet starts with what is known and with the goal as a gap.

## How to proceed
1. Look at **Davenport–Heilbronn**, then **Two zeros colliding**: a simple zero cannot leave the line alone, it must first collide with another.
2. Write your idea in the notebook as an **idea**.
3. Ask the assistant to refute it, with computations and the D–H test.
4. If it survives, write down **what** should be proved: that is the gap.
5. Use **Find the flaw**.

If you think you have a proof, the next step is to have experts read it: neither CorbolZ nor an AI can certify it.
