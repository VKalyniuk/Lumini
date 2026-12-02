# Q-046 - copy

Used by rule 13 and the task that changes `MethodologyText.LocalVolatility` and
`MethodologyTextTests.Lab11_StreamsAndLocalVolatility_AreVerbatim`.

## Methodology, LAB11 local volatility

The sentence "Implied volatility inverts the Black–Scholes price by bisection to 1e-12." becomes:

> Implied volatility inverts the Black–Scholes price by Newton's method, kept inside a bracket that
> always contains the answer and falling back to bisection whenever a step would leave it, to 1e-12
> in volatility.

The XML summary of `LocalVolatility` says "the implied volatility by Newton's method" in place of
"by bisection". The rest of the paragraph is unchanged.
