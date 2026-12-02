using System.Numerics;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// One node set of LAB15's pricer (spec Q-067 Domain 2): the Gauss-Legendre nodes of Lewis's
/// integral for one model and maturity, the characteristic function at each node
/// <c>phi(u_j - i/2)</c>, and the truncation bound E of the tail it leaves out. Built once per
/// maturity and reused by all its strikes (Domain 3). Immutable.
/// </summary>
/// <remarks>
/// For a log-moneyness span k-hat and a highest strike K_hi: <c>s = sqrt(v-bar T)</c>,
/// <c>h = min(12 / k-hat, 4 / s)</c> (12 / k-hat = +infinity at k-hat = 0); breakpoints
/// <c>b0 = 0</c>, <c>b1 = 1/2</c>, <c>b(n+1) = bn + min(bn, h)</c>. After each new breakpoint b the
/// tail check <c>T_b = (sqrt(F K_hi) e^(-rT) / pi) |phi(b - i/2)| / b</c> (not finite counts as
/// +infinity) stops the set when <c>T_b &lt;= 1e-14 S0</c> (E = 0) or when it has 512 panels
/// (E = T_b). Each panel gets the 16 Gauss-Legendre nodes of <see cref="Lab15Quadrature"/>.
/// </remarks>
internal sealed class Lab15Nodes
{
    private Lab15Nodes(
        double[] abscissas, double[] weights, Complex[] values, int panelCount, double truncationBound, int tailChecks)
    {
        Abscissas = abscissas;
        Weights = weights;
        Values = values;
        PanelCount = panelCount;
        TruncationBound = truncationBound;
        CharacteristicFunctionCount = values.Length + tailChecks;
    }

    /// <summary>The nodes <c>u_j</c>, ascending.</summary>
    public double[] Abscissas { get; }

    /// <summary>The Gauss-Legendre weights scaled to each node's panel.</summary>
    public double[] Weights { get; }

    /// <summary>The characteristic function at each node, <c>phi(u_j - i/2)</c>.</summary>
    public Complex[] Values { get; }

    /// <summary>The number of panels, at most <see cref="Lab15Quadrature.MaxPanels"/>.</summary>
    public int PanelCount { get; }

    /// <summary>
    /// The truncation bound E in price units: the last tail check when the set stopped at
    /// <see cref="Lab15Quadrature.MaxPanels"/> panels, 0 when it converged.
    /// </summary>
    public double TruncationBound { get; }

    /// <summary>The characteristic-function values the set computed: one per node plus one per tail check.</summary>
    public int CharacteristicFunctionCount { get; }

    /// <summary>
    /// The set every grid strike of <paramref name="maturity"/> uses: k-hat the largest
    /// <c>|rT - ln m|</c> over the moneyness window [0.7, 1.4], K_hi = 1.4 S0 (1.4 at unit spot).
    /// </summary>
    public static Lab15Nodes ForGrid(in Lab15Model m, double maturity) => Complete(Builder.ForGrid(m, maturity));

    /// <summary>The set of the single strike <paramref name="strike"/>: k-hat = <c>|ln(F / K)|</c>, K_hi = K.</summary>
    public static Lab15Nodes ForStrike(in Lab15Model m, double strike, double maturity) =>
        Complete(Builder.ForStrike(m, strike, maturity));

    private static Lab15Nodes Complete(Builder builder)
    {
        builder.Step(int.MaxValue);
        return builder.Build();
    }

    /// <summary>
    /// A node set built in steps (spec Q-071 rules 1-3), so a frame budget can stop between them.
    /// Phase 1 evaluates the sequential tail checks, one phi each; phase 2 the panels' node values,
    /// one whole panel (16 phi) at a time, each node written at <c>k = p * 16 + j</c>. The built set
    /// equals the one built in a single call bit for bit, whatever the budgets: every value is the
    /// same operation sequence, only the points between them where the caller may stop differ.
    /// <see cref="ForGrid"/> and <see cref="ForStrike"/> are this builder run to completion.
    /// </summary>
    internal sealed class Builder
    {
        private readonly Lab15Model _model;
        private readonly double _maturity;
        private readonly double _tailScale;
        private readonly double _tolerance;
        private readonly double _width;
        private readonly List<double> _breakpoints = [0.0];
        private double _breakpoint = 0.5;
        private double _truncationBound;
        private bool _tailsChecked;
        private int _panelCount;
        private int _panelsEvaluated;
        private double[] _abscissas = [];
        private double[] _weights = [];
        private Complex[] _values = [];
        private Lab15Nodes? _built;

        private Builder(in Lab15Model m, double maturity, double span, double highestStrike)
        {
            _model = m;
            _maturity = maturity;
            var forward = m.Spot * Math.Exp(m.Rate * maturity);
            _tailScale = Math.Sqrt(forward * highestStrike) * Math.Exp(-m.Rate * maturity) / Math.PI;
            _tolerance = Lab15Quadrature.TailTolerance * m.Spot;
            var spread = Math.Sqrt(Lab15Heston.AverageVariance(m, maturity) * maturity);
            _width = Math.Min(
                span == 0 ? double.PositiveInfinity : Lab15Quadrature.OscillationWidth / span,
                Lab15Quadrature.DecayWidth / spread);
        }

        /// <summary>True once every tail check and every panel has been evaluated.</summary>
        public bool IsComplete => _tailsChecked && _panelsEvaluated == _panelCount;

        /// <summary>The builder of <see cref="Lab15Nodes.ForGrid"/>'s set.</summary>
        public static Builder ForGrid(in Lab15Model m, double maturity)
        {
            var rt = m.Rate * maturity;
            var span = Math.Max(
                Math.Abs(rt - Math.Log(Lab15.MoneynessLow)), Math.Abs(rt - Math.Log(Lab15.MoneynessHigh)));
            return new Builder(m, maturity, span, Lab15.MoneynessHigh * m.Spot);
        }

        /// <summary>The builder of <see cref="Lab15Nodes.ForStrike"/>'s set.</summary>
        public static Builder ForStrike(in Lab15Model m, double strike, double maturity)
        {
            var forward = m.Spot * Math.Exp(m.Rate * maturity);
            return new Builder(m, maturity, Math.Abs(Math.Log(forward / strike)), strike);
        }

        /// <summary>
        /// Evaluates tail checks, then whole panels, until at least <paramref name="budget"/> phi
        /// have been evaluated or the set is complete; at least one tail check or one panel when
        /// the set is not complete, so a budget below one unit still advances.
        /// </summary>
        /// <returns>The number of characteristic-function values this call evaluated.</returns>
        public int Step(int budget)
        {
            var spent = 0;
            while (!IsComplete && (spent == 0 || spent < budget))
            {
                if (!_tailsChecked)
                {
                    CheckNextTail();
                    spent++;
                }
                else
                {
                    EvaluateNextPanel();
                    spent += Lab15Quadrature.PanelNodeCount;
                }
            }

            return spent;
        }

        /// <summary>The finished set; the same instance on every call.</summary>
        /// <exception cref="InvalidOperationException">The set is not complete.</exception>
        public Lab15Nodes Build()
        {
            if (!IsComplete)
            {
                throw new InvalidOperationException("The node set is not complete.");
            }

            return _built ??= new Lab15Nodes(_abscissas, _weights, _values, _panelCount, _truncationBound, _panelCount);
        }

        private void CheckNextTail()
        {
            _breakpoints.Add(_breakpoint);
            var tail = _tailScale
                * Complex.Abs(Lab15Heston.CharacteristicFunction(new Complex(_breakpoint, -0.5), _model, _maturity))
                / _breakpoint;
            if (!double.IsFinite(tail))
            {
                tail = double.PositiveInfinity;
            }

            if (tail <= _tolerance)
            {
                EndTails();
                return;
            }

            if (_breakpoints.Count - 1 == Lab15Quadrature.MaxPanels)
            {
                _truncationBound = tail;
                EndTails();
                return;
            }

            _breakpoint += Math.Min(_breakpoint, _width);
        }

        private void EndTails()
        {
            _tailsChecked = true;
            _panelCount = _breakpoints.Count - 1;
            var nodeCount = _panelCount * Lab15Quadrature.PanelNodeCount;
            _abscissas = new double[nodeCount];
            _weights = new double[nodeCount];
            _values = new Complex[nodeCount];
        }

        private void EvaluateNextPanel()
        {
            var p = _panelsEvaluated;
            var start = _breakpoints[p];
            var panelWidth = _breakpoints[p + 1] - start;
            for (var j = 0; j < Lab15Quadrature.PanelNodeCount; j++)
            {
                var k = p * Lab15Quadrature.PanelNodeCount + j;
                _abscissas[k] = start + panelWidth * Lab15Quadrature.Nodes[j];
                _weights[k] = panelWidth * Lab15Quadrature.Weights[j];
                _values[k] = Lab15Heston.CharacteristicFunction(new Complex(_abscissas[k], -0.5), _model, _maturity);
            }

            _panelsEvaluated++;
        }
    }
}
