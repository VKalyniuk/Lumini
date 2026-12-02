# Q-049 - copy

Used by rules W1, E1 and E3 and the task that writes `Lab01Text`..`Lab07Text`: each essay verbatim
as `LabNNText.PaperParagraphs`, one string per block quote, in order; each citation verbatim as the
lab's citation; the `Noun:` and `Language:` lines are not part of the citation (they set W2). The sources after each essay are for the reviewers and are not shown on the page.

## LAB01, Pearson 1895

Citation: K. Pearson, "Contributions to the mathematical theory of evolution. II. Skew variation in
homogeneous material", Philosophical Transactions of the Royal Society of London A 186, 1895.

> In the late nineteenth century the normal curve was taken as the shape of almost every set of
> measurements, from the heights of soldiers to the errors of astronomers. Biologists gathering data on
> evolution, such as Walter Weldon with his measurements of crabs from the Bay of Naples, kept finding
> counts that were lopsided or had two humps, which the normal curve could not describe. Karl Pearson,
> a mathematician at University College London, took up the problem in a series of memoirs he called
> Contributions to the Mathematical Theory of Evolution.

> The second memoir, of 1895, proposed a family of curves wide enough to fit skewed data as well as
> symmetric. Each curve is chosen by matching a few summary numbers of the sample - its mean, its
> spread and its lopsidedness - and Pearson sorted the curves into types by the shapes they take. He
> fitted them to observed frequency tables, drawn as bars over intervals, and set each curve against
> its bars. In a footnote he explained that he had introduced the word histogram in his lectures for
> exactly this kind of chart.

> The Pearson curves spread quickly through biology and later economics, and the method of moments he
> used to choose them stayed in use for decades, although Ronald Fisher later showed that maximum
> likelihood usually picks the parameters better. The question underneath - how closely a sample's bars
> follow a curve - led Pearson in 1900 to the chi-squared test of fit. In the lab, a larger sample from
> the chosen distribution shows the bars of the histogram settling onto the curve drawn over them.

Sources: K. Pearson, Phil. Trans. A 186, 1895, 343-414 (the histogram footnote); K. Pearson, Phil.
Trans. A 185, 1894 (Weldon's crabs); K. Pearson, Philosophical Magazine 50, 1900 (chi-squared);
R. A. Fisher, Phil. Trans. A 222, 1922; S. M. Stigler, *The History of Statistics* (Harvard, 1986),
chapter 10.

## LAB02, Bernoulli 1713

Citation: J. Bernoulli, "Ars conjectandi", Thurneysen, Basel, 1713.
Noun: book.
Language: in Latin.

> Games of chance gave probability its first calculations in the seventeenth century, through Pascal,
> Fermat and Huygens, but in a game the chances are known in advance: a fair die shows each face
> equally often. Jakob Bernoulli, professor of mathematics at Basel, asked the reverse question, which
> matters for nearly everything outside games: when the chances are unknown, as for the weather or the
> length of a life, can they be learned from how often something has happened before?

> His answer, which he said he had pondered for twenty years, appeared in Ars conjectandi, The Art of
> Conjecturing, printed in 1713, eight years after his death and seen through the press by his nephew
> Nicolaus. Its fourth part proves that as the number of trials grows, the share of successes comes as
> close as one likes to the true chance, with a probability as near to certainty as one likes.
> Bernoulli did not stop at the limit: he worked out how many trials would be enough for a given
> closeness and certainty, and found the number uncomfortably large.

> Poisson gave the result the name law of large numbers in the 1830s, and Chebyshev, Markov and
> Kolmogorov later proved it under ever weaker conditions. The law is why an average of many draws can
> be trusted at all, and also why it can fail: it needs the distribution to have a mean, which the
> Cauchy distribution does not. The lab plots the running means of many sequences of draws, so the band
> can be seen tightening around the mean while the Cauchy averages never settle.

Sources: J. Bernoulli, *Ars conjectandi* (1713), part IV, in the translation by E. D. Sylla, *The Art of
Conjecturing* (Johns Hopkins, 2006); S. D. Poisson, *Recherches sur la probabilité des jugements*
(1837); S. M. Stigler, *The History of Statistics* (1986), chapter 2.

## LAB03, de Moivre 1733

Citation: A. de Moivre, "Approximatio ad summam terminorum binomii (a+b)ⁿ in seriem expansi", privately
printed, London, 1733.
Language: in Latin.

> Abraham de Moivre, a French Protestant who had settled in London after leaving France, earned his
> living by tutoring mathematics and solving problems for gamblers and insurers, and wrote The Doctrine
> of Chances, the standard English book on probability. One problem resisted him: the chance that a
> few thousand coin flips land heads within some range around half requires adding thousands of
> enormous binomial terms, far beyond calculation by hand. He worked on it, on and off, for more than
> a decade.

> In 1733 he printed a short Latin paper, Approximatio ad summam terminorum binomii, An Approximation to
> the Sum of the Terms of the Binomial, and gave it to friends. It showed that for many trials the
> binomial probabilities follow a smooth bell-shaped curve, the one now called normal, whose width grows
> with the square root of the number of trials, so that a sum of many terms becomes an area under the
> curve. He added the result in English to the 1738 edition of his book.

> Laplace extended the result around 1810 from coin flips to sums of almost any independent
> quantities; Lyapunov in 1901 and Lindeberg in 1922 proved it under general conditions, and Pólya
> named it the central limit theorem in 1920. It is why averages of very different sources look normal
> once there are enough draws. The lab averages draws from the source chosen, so a skewed or flat source
> can be watched turning into a bell as the number of observations per replicate grows.

Sources: A. de Moivre, *The Doctrine of Chances*, 2nd ed. (1738), translation of the 1733 paper; S. M.
Stigler, *The History of Statistics* (1986), chapter 2; H. Fischer, *A History of the Central Limit
Theorem* (Springer, 2011); G. Pólya, Mathematische Zeitschrift 8, 1920.

## LAB04, Neyman 1937

Citation: J. Neyman, "Outline of a theory of statistical estimation based on the classical theory of
probability", Philosophical Transactions of the Royal Society of London A 236, 1937.

> By the 1930s statisticians routinely reported an estimate with a margin around it, but what the
> margin meant was disputed. William Gosset, writing as Student in 1908, had shown how to allow for the
> extra uncertainty when the spread itself is estimated from a small sample, the Student t that the lab
> offers. Ronald Fisher read such ranges as fiducial probabilities about the unknown value itself, a
> reading many found hard to pin down.

> Jerzy Neyman, a Polish statistician then at University College London, gave the margin a meaning that
> needs no belief about the unknown value. In his 1937 paper a confidence interval is a rule that builds
> an interval from the data so that, over repeated samples, it covers the true value with a stated
> frequency, such as 95 times in 100. The promise is about the method, not about any one interval: once
> computed, a given interval either covers the true mean or it does not.

> Neyman moved to Berkeley in 1938 and built one of the leading statistics departments there. His
> frequency reading became the standard one in textbooks and in reported results, though mistaking it
> for a probability about the unknown value is still a common error. The lab builds interval after
> interval from new samples, so the share that covers the true mean can be watched settling near the
> confidence chosen, and the naive z intervals can be seen falling short for small samples.

Sources: J. Neyman, Phil. Trans. A 236, 1937, 333-380; Student, "The probable error of a mean",
Biometrika 6(1), 1908; R. A. Fisher, "Inverse probability", Proc. Cambridge Phil. Soc. 26, 1930;
C. Reid, *Neyman - from Life* (Springer, 1982).

## LAB05, Neyman and Pearson 1933

Citation: J. Neyman, E. S. Pearson, "On the problem of the most efficient tests of statistical
hypotheses", Philosophical Transactions of the Royal Society of London A 231, 1933.

> Tests of significance, as Ronald Fisher set them out in his 1925 book for research workers, asked one
> question: would the data be surprising if a hypothesis were true? A small enough probability counted
> against the hypothesis. But a test built only that way says nothing about what happens when the
> hypothesis is false, and different tests of the same hypothesis could disagree, with no rule for
> choosing among them, other than a statistician's sense of what was reasonable.

> Jerzy Neyman and Egon Pearson, the son of Karl Pearson, worked on an answer from the late 1920s, by
> letter and in visits between Warsaw and London. In their 1933 paper a test can err in two ways:
> rejecting a true hypothesis, whose rate the significance level fixes in advance, and keeping a false
> one. The power of a test is its chance of rejecting when a stated alternative is true. Their lemma
> shows which test has the greatest power at a given significance level, by comparing how likely the
> data are under each hypothesis.

> Their framework became the basis for planning experiments, from choosing a sample large enough for
> the power wanted to clinical trials that fix both error rates before they begin. Fisher rejected it,
> and the dispute between the two views lasted for decades; textbooks today often blend them. The lab
> runs many tests of the same hypothesis, so the share of false rejections can be seen matching the
> significance level when there is no effect, and the power can be seen rising with more data.

Sources: J. Neyman, E. S. Pearson, Phil. Trans. A 231, 1933, 289-337; R. A. Fisher, *Statistical
Methods for Research Workers* (1925); C. Reid, *Neyman - from Life* (1982); E. L. Lehmann, *Fisher,
Neyman, and the Creation of Classical Statistics* (Springer, 2011).

## LAB06, Pearson 1905

Citation: K. Pearson, "The problem of the random walk", Nature 72(1865), 1905.

> In the summer of 1905 Karl Pearson, working on how mosquitoes might carry malaria through a forest,
> needed to know how far a creature that moves at random travels. He put the question to the readers of
> Nature in a short letter headed The problem of the random walk: a man walks a fixed distance, turns in
> a random direction, walks the same distance again, and so on; what is the chance that after many
> such steps he is within a given distance of where he began?

> Lord Rayleigh replied in the next issue that he had solved the same problem in 1880, for sound waves
> of one pitch and random phase: after many steps the distance from the start is spread in a bell shape
> whose width grows with the square root of the number of steps. Pearson drew the lesson that in open
> country the most probable place to find a drunken man who can still keep on his feet is somewhere
> near his starting point.

> The random walk became one of the central models of probability. Bachelier had used the same idea
> for prices five years before, Einstein used it that same year for particles in a liquid, and in 1921
> George Pólya proved that a walker on a line or a flat grid is sure to return home, while in three
> dimensions it may not. The lab moves each walk up or down one step at a time, so a single walk can be
> seen wandering while the crowd of walks spreads like the square root of the steps.

Sources: K. Pearson, Nature 72, 1905, 294 and 342; Lord Rayleigh, Nature 72, 1905, 318; K. Pearson,
J. Blakeman, *A Mathematical Theory of Random Migration* (Drapers' Company Research Memoirs, 1906);
G. Pólya, Mathematische Annalen 84, 1921.

## LAB07, Metropolis and Ulam 1949

Citation: N. Metropolis, S. Ulam, "The Monte Carlo method", Journal of the American Statistical
Association 44(247), 1949.

> Sampling had been used to estimate numbers long before computers: in 1777 Buffon described dropping a
> needle onto ruled floorboards, and others later used his needle to estimate π. But the idea stayed a
> curiosity until the 1940s, when physicists at Los Alamos needed to know how neutrons travel through
> matter, a problem with too many random steps for any formula. Each neutron scatters, is absorbed or
> splits a nucleus, and the chances of each step depend on its speed and on what it meets.

> Stanislaw Ulam, recovering from an illness in 1946 and playing solitaire, wondered whether the chance
> of winning was easier to find by playing many games than by counting. With John von Neumann he turned
> the idea into a way of following thousands of simulated neutrons on the new electronic computer
> ENIAC, and Nicholas Metropolis suggested the name Monte Carlo, after the casino. Their 1949 paper set
> out the method in general: estimate a quantity as the average of many random trials, with an error
> that can itself be estimated from the trials.

> Monte Carlo methods spread to physics, engineering, finance and statistics as computers grew faster,
> and the Metropolis algorithm of 1953 extended them to distributions known only up to a constant.
> Their strength is that the error shrinks at the same rate whatever the number of dimensions; their
> weakness is that halving it takes four times the points. The lab estimates π from random points in a
> square, by hit or miss and by mean value, so the error can be seen shrinking as the points grow.

Sources: N. Metropolis, S. Ulam, JASA 44(247), 1949, 335-341; N. Metropolis, "The beginning of the
Monte Carlo method", Los Alamos Science 15, 1987; R. Eckhardt, "Stan Ulam, John von Neumann, and the
Monte Carlo method", Los Alamos Science 15, 1987; G.-L. Leclerc de Buffon, *Essai d'arithmétique
morale* (1777).
