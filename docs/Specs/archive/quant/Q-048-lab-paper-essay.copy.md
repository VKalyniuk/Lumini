# Q-048 - copy

Used by rules E1-E3 and task 2, which holds each essay verbatim as `LabNNText.PaperParagraphs`, one
string per paragraph, in this order. Each block quote below is one paragraph. The sources after each
essay are for the reviewers and are not shown on the page.

## LAB08, Bachelier 1900

> At the end of the nineteenth century the Paris Bourse traded French government bonds, the rentes,
> together with forward contracts and options on them, and their prices moved every day for no reason
> anyone could predict. Louis Bachelier, who had studied mathematics at the Sorbonne, made this market
> the subject of his doctoral thesis, Théorie de la spéculation, written under Henri Poincaré and
> defended in March 1900. Poincaré's report observed that the subject lay a little apart from those
> candidates usually chose, and the jury gave the thesis the grade honorable, short of the highest.

> Bachelier treated a price as the sum of many small, independent shocks. From that he derived the law
> of the price at a later date: a normal distribution centred on today's price, whose spread grows with
> the square root of the time ahead and which diffuses like heat in Fourier's equation, a comparison he
> drew himself. He used the law to value the options traded on the Bourse and set his results against
> market data. The mathematics is what is now called Brownian motion, five years before Einstein used
> it for particles in a liquid. The model is arithmetic: prices move by amounts, not percentages, so
> they can fall below zero.

> Mathematicians took the work further - Kolmogorov cited it in 1931 when he laid the foundations of
> continuous-time Markov processes - but economists overlooked it for half a century. In the 1950s
> Leonard Savage came across the thesis and drew Paul Samuelson's attention to it; Samuelson later
> replaced the arithmetic model with a geometric one, in which prices cannot turn negative, and that
> model became the ground of Black–Scholes. The lab simulates Bachelier's arithmetic paths, so the
> spread growing with √t and the paths that cross zero can be watched as they form.

Sources: L. Bachelier, thesis (1900) and Poincaré's report, in M. Davis, A. Etheridge, *Louis
Bachelier's Theory of Speculation* (Princeton, 2006); J.-M. Courtault et al., "Louis Bachelier on the
centenary of Théorie de la spéculation", Mathematical Finance 10(3), 2000; A. Kolmogorov, "Über die
analytischen Methoden in der Wahrscheinlichkeitsrechnung", Math. Annalen 104, 1931; P. Samuelson,
"Rational theory of warrant pricing", Industrial Management Review 6, 1965.

## LAB09, Sharpe 1964

> In 1952 Harry Markowitz showed how an investor should choose a portfolio: by weighing expected return
> against variance, and by holding many assets whose ups and downs partly cancel. His method needed the
> covariance of every pair of assets, a heavy load for the computers of the time, and it said nothing
> about the prices that would result if every investor followed it. William Sharpe, a doctoral student
> at UCLA, met Markowitz at the RAND Corporation, and his thesis simplified the method by tying each
> asset to a single market index.

> The 1964 paper took the next step, from one investor to the whole market. If all investors agree on
> the prospects of every asset and can lend and borrow at one riskless rate, they all hold the same mix
> of risky assets - in equilibrium, the market itself - and differ only in how much they lend or
> borrow. The expected excess return of any asset is then its beta, the part of its risk that moves
> with the market, times the market's excess return. Risk that diversification removes earns no
> premium at all.

> Jack Treynor, John Lintner and Jan Mossin reached the same model independently within a few years,
> and in 1990 Sharpe shared the Nobel Memorial Prize in Economic Sciences with Markowitz and Merton
> Miller. Tests on real returns found the relation flatter than the theory predicts, and later work
> added factors besides the market, yet the model remains the usual starting point for a cost of
> capital and for judging a fund's performance. The lab draws monthly returns from the model itself,
> so a fitted beta can be set against the true one.

Sources: H. Markowitz, "Portfolio selection", Journal of Finance 7(1), 1952; W. F. Sharpe, "A
simplified model for portfolio analysis", Management Science 9(2), 1963, and his Nobel autobiography
(1990); J. Lintner, Review of Economics and Statistics 47(1), 1965; J. Mossin, Econometrica 34(4),
1966; F. Black, M. Jensen, M. Scholes, "The capital asset pricing model: some empirical tests", 1972.

## LAB10, Black and Scholes 1973

> Options are old, but before 1973 nobody could say what one should cost without guessing how fast the
> stock was expected to grow and how much investors disliked risk. Earlier formulas, Paul Samuelson's
> for warrants among them, needed both. Fischer Black and Myron Scholes worked on the problem from the
> late 1960s, and journals at first turned their paper down; the Journal of Political Economy published
> it in 1973, the year the Chicago Board Options Exchange opened as the first exchange for listed stock
> options.

> Their insight was that the option can be copied. Holding a certain number of shares, changed
> continuously as the price moves, and borrowing or lending the rest makes a portfolio that pays
> exactly what the option pays. If the copy and the option cost different amounts, buying one and
> selling the other would give a riskless profit, so the option's price is the cost of the copy. That
> price depends on the stock's volatility but not on its expected return. Robert Merton gave another
> derivation the same year and extended it.

> Traders took the formula up quickly, and within a few years many carried calculators programmed with
> it. The 1987 crash showed its limit: one volatility no longer fitted options at every strike, the
> problem the Dupire lab takes up. Merton and Scholes received the Nobel Memorial Prize in Economic
> Sciences in 1997; Black had died in 1995. The lab prices a call by the formula and by Monte Carlo,
> and runs the copy itself, so the hedge's error can be seen to shrink as it is rebalanced more often.

Sources: F. Black, M. Scholes, Journal of Political Economy 81(3), 1973; F. Black, "How we came up with
the option formula", Journal of Portfolio Management 15(2), 1989; R. C. Merton, "Theory of rational
option pricing", Bell Journal of Economics 4(1), 1973; P. L. Bernstein, *Capital Ideas* (1992),
chapter 11.

## LAB11, Dupire 1994

> Until October 1987 the volatilities implied by index option prices were roughly the same at every
> strike, as Black–Scholes assumes. After the crash they were not: options that protect against a
> fall, at low strikes, became dearer, and the implied volatility took the shape of a smile tilted
> towards low strikes. A trader could still quote each option with a volatility of its own, but that
> is a different model for every strike, and it says nothing consistent about options whose value
> depends on the whole path of the price.

> Douglas Breeden and Robert Litzenberger had shown in 1978 that call prices across strikes reveal the
> market's distribution of the price at each maturity. In "Pricing with a smile", published in Risk in
> January 1994, Bruno Dupire went further: if calls are known for every strike and maturity, exactly
> one diffusion whose volatility depends only on time and the price reproduces all of them, and a
> formula in the prices' derivatives by maturity and strike recovers it. The same year Emanuel Derman
> and Iraj Kani, and separately Mark Rubinstein, built tree versions of the idea.

> Local volatility became a standard way to price exotic equity options consistently with listed
> ones. Its limits are known too: the smile it predicts for later dates moves the wrong way when the
> price moves, which led to stochastic and mixed local-stochastic volatility models, and the formula
> divides by a second derivative, so noise in the quotes is amplified. The lab samples prices from a
> known surface, adds noise if asked, and marks the cells where the recovered volatility cannot be
> trusted.

Sources: B. Dupire, Risk 7(1), 1994; D. Breeden, R. Litzenberger, Journal of Business 51(4), 1978;
E. Derman, I. Kani, "Riding on a smile", Risk 7(2), 1994; M. Rubinstein, "Implied binomial trees",
Journal of Finance 49(3), 1994; P. Hagan et al., "Managing smile risk", Wilmott, 2002.

## LAB12, Carr and Madan 1999

> By the 1990s many models had gone beyond Black–Scholes: Steven Heston's stochastic volatility of
> 1993, the variance gamma process of Dilip Madan and his co-authors, models with jumps. Most had no
> closed-form option price, but for each the characteristic function of the log price - the Fourier
> transform of its distribution - was known exactly. Heston had priced options by numerical Fourier
> integrals, one for every strike, which is slow when a model is fitted to hundreds of quotes.

> Peter Carr and Dilip Madan, in the Journal of Computational Finance in 1999, priced a whole strip of
> strikes at once. A call price, written as a function of the log strike k, does not die away as the
> strike falls, so they multiplied it by a damping factor e^{ak}; the damped price has a Fourier
> transform in closed form, and one fast Fourier transform of length N - the algorithm of Cooley and
> Tukey from 1965 - turns it back into prices at N strikes in about N log N steps.

> The method made Fourier pricing a routine tool for fitting such models to market prices, and later
> work refined it, among it the COS method of Fang Fang and Cornelis Oosterlee in 2008. Its choices
> still matter: the damping a must keep the transform finite, and the grid ties the spacing of strikes
> to the spacing of the integral, so making one finer makes the other coarser. The lab runs the method
> under Black–Scholes, where the exact price is known, so its error can be seen as N and the damping a change.

Sources: P. Carr, D. B. Madan, Journal of Computational Finance 2(4), 1999; S. Heston, Review of
Financial Studies 6(2), 1993; D. Madan, P. Carr, E. Chang, "The variance gamma process and option
pricing", European Finance Review 2, 1998; J. W. Cooley, J. W. Tukey, Mathematics of Computation
19(90), 1965; F. Fang, C. W. Oosterlee, SIAM Journal on Scientific Computing 31(2), 2008.
