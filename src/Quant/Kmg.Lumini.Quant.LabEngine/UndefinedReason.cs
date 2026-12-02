namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// Why an <see cref="Estimate"/> has no value (UX-42, ENG-54). The engine returns a reason
/// code, never text; the UI owns the wording so it can be localised (O-01).
/// </summary>
public abstract record UndefinedReason;

/// <summary>
/// The estimate needs at least <paramref name="Count"/> observations: 1 for a mean and for every
/// histogram frequency, density, mass and share; 2 for a variance or standard deviation; 3 for a
/// skewness; 4 for an excess kurtosis.
/// </summary>
/// <param name="Count">The number of observations the estimate needs.</param>
public sealed record NeedsAtLeastObservations(int Count) : UndefinedReason;

/// <summary>
/// The estimate needs a finite theoretical mean, and the distribution has none (Cauchy). It takes
/// precedence over <see cref="NeedsAtLeastObservations"/>.
/// </summary>
public sealed record NoFiniteMean : UndefinedReason;

/// <summary>
/// The estimate divides by a spread, and every value is the same: the second central moment is
/// exactly 0. <see cref="NeedsAtLeastObservations"/> takes precedence over it.
/// </summary>
public sealed record NoSpread : UndefinedReason;

/// <summary>
/// The value needs the geometric volatility <c>sigma_abs / S0</c>, and there is none: the initial
/// price S0 is 0, or so small that the volatility's square is not finite (LAB08's GBM overlay,
/// DEC-209).
/// </summary>
public sealed record NoGeometricVolatility : UndefinedReason;

/// <summary>
/// The value needs a diffusion, and there is none: the maturity T or the volatility sigma is 0,
/// or <c>sigma * sqrt(T)</c> underflows to 0 (LAB10's Greeks and terminal density, DEC-276).
/// </summary>
public sealed record NoTimeOrVolatility : UndefinedReason;

/// <summary>
/// The value is taken over the recovered volatility's valid cells, and there is none (LAB11's
/// largest interior error and repricing difference, spec Q-037).
/// </summary>
public sealed record NoValidCell : UndefinedReason;

/// <summary>
/// The value needs a grid price that is not finite: a node of LAB12's FFT strip whose damping
/// factor <c>e^(-a k)</c> or price overflowed (spec Q-039). Valid parameters never reach it in the
/// strike window.
/// </summary>
public sealed record NonFiniteGridPrice : UndefinedReason;

/// <summary>
/// The implied volatility has no value: the out-of-the-money price LAB15's pricer gives is below
/// its floor, the larger of <see cref="Labs.Lab15.ImpliedPriceFloor"/> times S0 and
/// <see cref="Labs.Lab15.TruncationFloorMultiple"/> times the truncation bound of the node set that
/// priced it, or Black-Scholes cannot invert it (outside the no-arbitrage interval or the bracket
/// [1e-4, 5]) (spec Q-067 Domain 5).
/// </summary>
public sealed record NoImpliedVolatility : UndefinedReason;

/// <summary>
/// The value needs a positive definite sample covariance matrix, and it is singular: its
/// determinant is at most <see cref="Labs.Lab13.SingularThreshold"/> times the product of the two
/// variances, as at two points or zero spread (LAB13's sample Cholesky factor, spec Q-063).
/// <see cref="NeedsAtLeastObservations"/> takes precedence over it.
/// </summary>
public sealed record SingularCovariance : UndefinedReason;
