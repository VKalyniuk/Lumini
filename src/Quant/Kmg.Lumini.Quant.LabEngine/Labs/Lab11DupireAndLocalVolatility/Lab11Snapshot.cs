namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB11 shows (spec Q-037 Domain items 3-9), at the quote cells <c>(m, q)</c>, <c>m</c>
/// 0..49 and <c>q</c> 0..50: the true local volatility, the forward prices, the smoothed quotes,
/// their implied volatility, the recovered local volatility with its status and error, the
/// repriced prices, the counts, both maxima, the no-arbitrage checks and the theory. Only the
/// stages in <see cref="CompleteStages"/> are exposed; a member of another stage throws. Every
/// array it holds is its own copy; it depends only on the parameters and, with noise, the seed.
/// Every accessor is O(1) and allocates nothing.
/// </summary>
public sealed class Lab11Snapshot
{
    private const int QuoteStrikes = Lab11Grid.QuoteStrikeCount;
    private const int QuoteMaturities = Lab11Grid.QuoteMaturityCount;
    private const int Cells = QuoteMaturities * QuoteStrikes;

    // The checks' absolute slack in price units (item 9) and the quote strike spacing.
    private const double Slack = 1e-10;
    private const double QuoteStrikeSpacing = 4.5;

    private static readonly Estimate Undefined = Estimate.Undefined(new NoValidCell());

    private readonly double[]? _prices;
    private readonly double[]? _quotes;
    private readonly Lab11CellStatus[]? _statuses;
    private readonly double[]? _recovered;
    private readonly double[]? _errors;
    private readonly double[]? _repriced;
    private readonly double[]? _implied;
    private readonly bool[]? _impliedDefined;
    private readonly int _invalidCount;
    private readonly int _substitutedCount;
    private readonly Estimate? _maxInteriorError;
    private readonly Estimate? _maxInteriorRepricingDifference;
    private readonly Lab11ArbitrageChecks? _checks;

    // The arrays are the snapshot's own; those of a stage not complete are null. repriced is null
    // as well when the repricing had no valid cell.
    internal Lab11Snapshot(
        Lab11Stages completeStages,
        Lab11Theory theory,
        double[]? prices,
        double[]? quotes,
        Lab11CellStatus[]? statuses,
        double[]? recovered,
        double[]? repriced,
        int substitutedCount,
        double[]? implied,
        bool[]? impliedDefined)
    {
        CompleteStages = completeStages;
        Theory = theory;
        _prices = prices;
        _quotes = quotes;
        _statuses = statuses;
        _recovered = recovered;
        _repriced = repriced;
        _implied = implied;
        _impliedDefined = impliedDefined;

        if (quotes is not null)
        {
            _checks = ChecksOf(quotes);
        }

        if (statuses is not null && recovered is not null)
        {
            _errors = new double[Cells];
            var any = false;
            var max = 0.0;
            for (var m = 0; m < QuoteMaturities; m++)
            {
                for (var q = 0; q < QuoteStrikes; q++)
                {
                    var c = m * QuoteStrikes + q;
                    if (statuses[c] != Lab11CellStatus.Valid)
                    {
                        _invalidCount += 1;
                        continue;
                    }

                    var error = Math.Abs(recovered[c] - TrueLocalVolatilityAt(m, q));
                    _errors[c] = error;
                    if (Lab11Grid.IsInterior(m, q))
                    {
                        max = any ? Math.Max(max, error) : error;
                        any = true;
                    }
                }
            }

            _maxInteriorError = any ? Estimate.Of(max) : Undefined;
        }

        if ((completeStages & Lab11Stages.Repriced) != 0)
        {
            _substitutedCount = substitutedCount;
            if (repriced is null || prices is null)
            {
                _maxInteriorRepricingDifference = Undefined;
            }
            else
            {
                var max = 0.0;
                for (var m = 0; m < QuoteMaturities; m++)
                {
                    for (var q = 0; q < QuoteStrikes; q++)
                    {
                        if (Lab11Grid.IsInterior(m, q))
                        {
                            var c = m * QuoteStrikes + q;
                            max = Math.Max(max, Math.Abs(repriced[c] - prices[c]));
                        }
                    }
                }

                _maxInteriorRepricingDifference = Estimate.Of(max);
            }
        }
    }

    /// <summary><c>true</c> while a stage is not complete: the snapshot shows only some of the run.</summary>
    public bool IsProvisional => CompleteStages != (Lab11Stages.Forward | Lab11Stages.Quotes
        | Lab11Stages.Recovered | Lab11Stages.Repriced | Lab11Stages.Implied);

    /// <summary>The stages whose values the snapshot exposes.</summary>
    public Lab11Stages CompleteStages { get; }

    /// <summary>The theory of the parameters.</summary>
    public Lab11Theory Theory { get; }

    /// <summary>
    /// The number of cells whose <see cref="RecoveredStatus"/> is not <c>Valid</c>, edges included.
    /// </summary>
    /// <exception cref="InvalidOperationException">The recovered stage is not complete.</exception>
    public int InvalidCount
    {
        get
        {
            Require(Lab11Stages.Recovered);
            return _invalidCount;
        }
    }

    /// <summary>The number of cells the repricing table took from the nearest valid cell.</summary>
    /// <exception cref="InvalidOperationException">The repricing stage is not complete.</exception>
    public int SubstitutedCount
    {
        get
        {
            Require(Lab11Stages.Repriced);
            return _substitutedCount;
        }
    }

    /// <summary>
    /// The largest <see cref="TryError"/> over valid interior cells (<see cref="Lab11Grid.IsInterior"/>);
    /// undefined with <see cref="Kmg.Lumini.Quant.LabEngine.NoValidCell"/> when there is none.
    /// </summary>
    /// <exception cref="InvalidOperationException">The recovered stage is not complete.</exception>
    public Estimate MaxInteriorError
    {
        get
        {
            Require(Lab11Stages.Recovered);
            return _maxInteriorError!;
        }
    }

    /// <summary>
    /// The largest <c>|RepricedPrice - Price|</c> over interior cells; undefined with
    /// <see cref="Kmg.Lumini.Quant.LabEngine.NoValidCell"/> when no cell is valid.
    /// </summary>
    /// <exception cref="InvalidOperationException">The repricing stage is not complete.</exception>
    public Estimate MaxInteriorRepricingDifference
    {
        get
        {
            Require(Lab11Stages.Repriced);
            return _maxInteriorRepricingDifference!;
        }
    }

    /// <summary>The no-arbitrage checks on the smoothed quotes.</summary>
    /// <exception cref="InvalidOperationException">The quote stage is not complete.</exception>
    public Lab11ArbitrageChecks Checks
    {
        get
        {
            Require(Lab11Stages.Quotes);
            return _checks!;
        }
    }

    /// <summary>The true local volatility at the cell's maturity and strike; needs no stage.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The cell is outside the quote grid.</exception>
    public double TrueLocalVolatility(int m, int q)
    {
        CheckCell(m, q);
        return TrueLocalVolatilityAt(m, q);
    }

    /// <summary>The forward solve's call price at the cell, <c>C_(2m+1)(K_(4q))</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The cell is outside the quote grid.</exception>
    /// <exception cref="InvalidOperationException">The forward stage is not complete.</exception>
    public double Price(int m, int q) => _prices![Index(m, q, Lab11Stages.Forward)];

    /// <summary>The smoothed quote at the cell (item 5).</summary>
    /// <exception cref="ArgumentOutOfRangeException">The cell is outside the quote grid.</exception>
    /// <exception cref="InvalidOperationException">The quote stage is not complete.</exception>
    public double Quote(int m, int q) => _quotes![Index(m, q, Lab11Stages.Quotes)];

    /// <summary>
    /// The Black-Scholes implied volatility of the smoothed quote; <c>false</c>, with 0, when the
    /// quote cannot be inverted.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The cell is outside the quote grid.</exception>
    /// <exception cref="InvalidOperationException">The implied stage is not complete.</exception>
    public bool TryImpliedVolatility(int m, int q, out double sigma)
    {
        var c = Index(m, q, Lab11Stages.Implied);
        sigma = _implied![c];
        return _impliedDefined![c];
    }

    /// <summary>The recovered cell's status: the first failing rule, or <c>Valid</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The cell is outside the quote grid.</exception>
    /// <exception cref="InvalidOperationException">The recovered stage is not complete.</exception>
    public Lab11CellStatus RecoveredStatus(int m, int q) => _statuses![Index(m, q, Lab11Stages.Recovered)];

    /// <summary>The recovered local volatility <c>sqrt(v)</c>; <c>false</c>, with 0, on a cell that is not valid.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The cell is outside the quote grid.</exception>
    /// <exception cref="InvalidOperationException">The recovered stage is not complete.</exception>
    public bool TryRecovered(int m, int q, out double sigma)
    {
        var c = Index(m, q, Lab11Stages.Recovered);
        var valid = _statuses![c] == Lab11CellStatus.Valid;
        sigma = valid ? _recovered![c] : 0;
        return valid;
    }

    /// <summary>
    /// <c>|sigma_hat - sigma_loc(T_m, K_q)|</c>; <c>false</c>, with 0, on a cell that is not valid.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The cell is outside the quote grid.</exception>
    /// <exception cref="InvalidOperationException">The recovered stage is not complete.</exception>
    public bool TryError(int m, int q, out double error)
    {
        var c = Index(m, q, Lab11Stages.Recovered);
        var valid = _statuses![c] == Lab11CellStatus.Valid;
        error = valid ? _errors![c] : 0;
        return valid;
    }

    /// <summary>
    /// The second solve's call price at the cell, on the recovered surface; <c>false</c>, with 0,
    /// when no cell was valid.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The cell is outside the quote grid.</exception>
    /// <exception cref="InvalidOperationException">The repricing stage is not complete.</exception>
    public bool TryRepricedPrice(int m, int q, out double price)
    {
        var c = Index(m, q, Lab11Stages.Repriced);
        if (_repriced is null)
        {
            price = 0;
            return false;
        }

        price = _repriced[c];
        return true;
    }

    // The checks of item 9, each counting the failing quotes, pairs or triples.
    private static Lab11ArbitrageChecks ChecksOf(double[] quotes)
    {
        int bounds = 0, monotonicity = 0, convexity = 0, calendar = 0;
        for (var m = 0; m < QuoteMaturities; m++)
        {
            var row = m * QuoteStrikes;
            for (var q = 0; q < QuoteStrikes; q++)
            {
                var quote = quotes[row + q];
                var intrinsic = Math.Max(Lab11.InitialPrice - Lab11Grid.QuoteStrike(q), 0);
                if (!(intrinsic - Slack <= quote && quote <= Lab11.InitialPrice + Slack))
                {
                    bounds += 1;
                }

                if (q < QuoteStrikes - 1)
                {
                    var step = quotes[row + q + 1] - quote;
                    if (!(-QuoteStrikeSpacing - Slack <= step && step <= Slack))
                    {
                        monotonicity += 1;
                    }
                }

                if (q > 0 && q < QuoteStrikes - 1)
                {
                    if (!(quotes[row + q - 1] - 2 * quote + quotes[row + q + 1] >= -Slack))
                    {
                        convexity += 1;
                    }
                }

                if (m < QuoteMaturities - 1)
                {
                    if (!(quotes[row + QuoteStrikes + q] - quote >= -Slack))
                    {
                        calendar += 1;
                    }
                }
            }
        }

        return new Lab11ArbitrageChecks(bounds, monotonicity, convexity, calendar);
    }

    private double TrueLocalVolatilityAt(int m, int q) =>
        Theory.LocalVolatility(Lab11Grid.QuoteMaturity(m), Lab11Grid.QuoteStrike(q));

    private int Index(int m, int q, Lab11Stages stage)
    {
        CheckCell(m, q);
        Require(stage);
        return m * QuoteStrikes + q;
    }

    private void Require(Lab11Stages stage)
    {
        if ((CompleteStages & stage) == 0)
        {
            throw new InvalidOperationException($"The {stage} stage is not complete in this snapshot.");
        }
    }

    private static void CheckCell(int m, int q)
    {
        if (m < 0 || m >= QuoteMaturities)
        {
            throw new ArgumentOutOfRangeException(nameof(m), m, $"Must be in 0..{QuoteMaturities - 1}.");
        }

        if (q < 0 || q >= QuoteStrikes)
        {
            throw new ArgumentOutOfRangeException(nameof(q), q, $"Must be in 0..{QuoteStrikes - 1}.");
        }
    }
}
