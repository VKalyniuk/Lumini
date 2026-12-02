# Translation glossary

The shared terms of Quant's Spanish and Ukrainian text (DEC-440). Every translation by the recipe
(`docs/Architecture/quant/lab-framework.md`, *Text in every language*) reads this file first, uses
its terms, and adds the new terms it introduces; it never changes an existing one. An owner fix
that changes a term changes it here and on every page that uses it, in the same PR.

## Conventions

From spec Q-059's copy file, for both languages (DEC rows of Q-058/Q-059):

- Notation, units, `%`, the product name "Quant", query keys and cited titles stay as they are;
  a cited title on an es/uk page is wrapped in `lang="en"`. A plain-text string cannot mark one,
  so an essay describes a work in the page's language rather than quoting its English title.
- Numbers keep the fixed "en" profile (2.7; DEC-439): "5 000" is written with the same separator
  as the English source, the decimal point stays a point, and a translation keeps every number
  of the English in the same order.
- Spanish uses sentence case like the English and addresses the reader as *tú*; Ukrainian uses
  sentence case, addresses the reader as *ви*, and uses the typographic apostrophe U+2019.
- Quotation marks are « » in both languages.
- A person's name follows the language's usage; Ukrainian gives the Latin form in parentheses on
  its first use in a page's running text ("Карл Пірсон (Karl Pearson)"), not in a title or a
  citation. A paper's citation stays as published (DEC-445).
- Keycap names (Space, Home, End), symbols, the seed and share-link values stay as in English
  (DEC-445).
- A message names a parameter by its symbol at the start of the sentence; a parameter without a
  symbol is named by a noun phrase that can open it ("El número de intervalos", "Кількість
  інтервалів").

## Lab titles

A personal name in a title follows the language's usage, with no Latin form.

| Lab | es | uk |
|---|---|---|
| LAB01 Distributions | Distribuciones | Розподіли |
| LAB02 Law of large numbers | Ley de los grandes números | Закон великих чисел |
| LAB03 Central limit theorem | Teorema central del límite | Центральна гранична теорема |
| LAB04 Estimation and confidence intervals | Estimación e intervalos de confianza | Оцінювання та довірчі інтервали |
| LAB05 Hypothesis tests | Contrastes de hipótesis | Перевірка гіпотез |
| LAB06 Random walks | Paseos aleatorios | Випадкові блукання |
| LAB07 Monte Carlo | Monte Carlo | Монте-Карло |
| LAB08 Bachelier and Brownian motion | Bachelier y el movimiento browniano | Башельє і броунівський рух |
| LAB09 Sharpe and the CAPM | Sharpe y el CAPM | Шарп і CAPM |
| LAB10 Black–Scholes and replication | Black–Scholes y replicación | Блек–Шоулз і реплікація |
| LAB11 Dupire and local volatility | Dupire y la volatilidad local | Дюпір і локальна волатильність |
| LAB12 Carr–Madan and FFT pricing | Carr–Madan y la valoración con FFT | Карр–Мадан і ціноутворення через FFT |
| LAB13 Joint distributions, covariance and correlation | Distribuciones conjuntas, covarianza y correlación | Спільні розподіли, коваріація і кореляція |
| LAB14 Linear regression and least squares | Regresión lineal y mínimos cuadrados | Лінійна регресія і метод найменших квадратів |
| LAB15 Heston and stochastic volatility | Heston y la volatilidad estocástica | Гестон і стохастична волатильність |

Group labels: Probability & Statistics - es "Probabilidad y estadística", uk "Ймовірність і
статистика"; Quantitative Finance - es "Finanzas cuantitativas", uk "Кількісні фінанси".

## UI terms

| en | es | uk | note |
|---|---|---|---|
| lab | laboratorio | лабораторія | |
| What you see | Qué ves | Що ви бачите | block heading |
| Theory | Teoría | Теорія | block heading, readouts column |
| Try this | Prueba esto | Спробуйте | block heading |
| Caveats | Advertencias | Застереження | block heading |
| Presets | Ajustes predefinidos | Готові налаштування | |
| Reset to defaults | Restablecer valores predeterminados | Скинути до типових | |
| Parameters | Parámetros | Параметри | |
| Readouts | Lecturas | Показники | |
| Play / Pause / Step | Reproducir / Pausa / Paso | Відтворити / Пауза / Крок | playback bar |
| Restart / Run to end | Reiniciar / Ir al final | Спочатку / До кінця | playback bar |
| Speed / Progress | Velocidad / Progreso | Швидкість / Прогрес | |
| Seed / New seed | Semilla / Nueva semilla | Зерно / Нове зерно | |
| Share / Share link | Compartir / Compartir enlace | Поділитися / Поділитися посиланням | |
| Copy / Close | Copiar / Cerrar | Копіювати / Закрити | |
| Preview | Vista previa | Попередній перегляд | stage tag |
| About the paper / book | Sobre el artículo / el libro | Про статтю / книгу | |
| Engine version | Versión del motor | Версія рушія | |
| notice | aviso | повідомлення | |
| times 10 to the power (spoken E notation) | por 10 elevado a | помножене на 10 у степені | not 'power' (potencia/потужність) |

## Probability and statistics

| en | es | uk | note |
|---|---|---|---|
| distribution | distribución | розподіл | |
| sample / sample size n | muestra / tamaño de la muestra n | вибірка / обсяг вибірки n | |
| observation | observación | спостереження | uk plural after a count: 1-4 спостереження, else спостережень |
| draw (a value) | extracción | значення | uk avoids a noun for "draw" |
| mean / sample mean | media / media muestral | середнє / вибіркове середнє | |
| variance / sample variance | varianza / varianza muestral | дисперсія / вибіркова дисперсія | |
| std. deviation | desv. típica | станд. відхилення | abbreviated as in English |
| density | densidad | щільність | |
| frequency (share of observations) | frecuencia relativa | відносна частота | DEC-443 |
| probability mass | masa de probabilidad | імовірність | |
| bins (of a histogram) | intervalos | інтервали | |
| histogram | histograma | гістограма | |
| rate λ | tasa λ | інтенсивність λ | |
| trials / success probability | ensayos / probabilidad de éxito | випробування / імовірність успіху | |
| Normal / Uniform / Exponential | Normal / Uniforme / Exponencial | Нормальний / Рівномірний / Експоненційний | distribution names |
| Binomial / Poisson | Binomial / Poisson | Біноміальний / Пуассонівський | distribution names |
| below / above range | por debajo / por encima del rango | нижче / вище діапазону | |
| law of large numbers | ley de los grandes números | закон великих чисел | |
| method of moments | método de los momentos | метод моментів | |
| maximum likelihood | máxima verosimilitud | метод максимальної правдоподібності | |
| chi-squared test of fit | prueba de bondad de ajuste chi-cuadrado | критерій узгодженості хі-квадрат | |
| pseudo-random generator | generador pseudoaleatorio | генератор псевдовипадкових чисел | |
| joint distribution | distribución conjunta | спільний розподіл | LAB13 |
| marginal distribution | distribución marginal | маргінальний розподіл | LAB13 |
| conditional distribution | distribución condicional | умовний розподіл | LAB13 |
| covariance | covarianza | коваріація | LAB13 |
| correlation | correlación | кореляція | LAB13 |
| covariance matrix | matriz de covarianzas | коваріаційна матриця | LAB13 |
| Cholesky factor | factor de Cholesky | множник Холецького | LAB13 |
| family of distributions | familia | сімейство | LAB13; not LAB05's family of tests, сім’я |
| mixture | mezcla | суміш | LAB13 |
| sample moments | momentos muestrales | вибіркові моменти | LAB13 |
| divisor | divisor | дільник | LAB13 |
| rising / falling diagonal | diagonal ascendente / descendente | висхідна / спадна діагональ | LAB13 |
| parabola | parábola | парабола | LAB13 |

## Finance

| en | es | uk | note |
|---|---|---|---|
| measure P (real world) | medida P (mundo real) | міра P (реальний світ) | |
| measure Q (risk-neutral) | medida Q (neutral al riesgo) | міра Q (ризик-нейтральна) | |
| under P / under Q | bajo P / bajo Q | за мірою P / за мірою Q | |

## Names

| en | es | uk |
|---|---|---|
| Karl Pearson | Karl Pearson | Карл Пірсон (Karl Pearson) |
| Walter Weldon | Walter Weldon | Волтер Велдон (Walter Weldon) |
| Ronald Fisher | Ronald Fisher | Рональд Фішер (Ronald Fisher) |
| University College London | University College de Londres | Університетський коледж Лондона |
| Heston | Heston | Гестон (Heston) |
| Albrecher | Albrecher | Альбрехер (Albrecher) |
| Lewis | Lewis | Льюїс (Lewis) |

## Formula words

Every `<mtext>` word in `Text/Formulas` (DEC-444): a translated word is a `FormulaText` member,
translated for every lab once (spec Q-060, R7); a notation word stays literal in every language.

| en | es | uk | class |
|---|---|---|---|
| for | para | для | translated |
| otherwise | en otro caso | інакше | translated |
| frequency | frecuencia relativa | відносна частота | translated |
| density | densidad | щільність | translated |
| count | recuento | кількість | translated |
| bin width | ancho del intervalo | ширина інтервалу | translated |
| skewness of | asimetría de | асиметрія | translated |
| excess kurtosis of | exceso de curtosis de | ексцес | translated |
| Student t: | t de Student: | t Стьюдента: | translated |
| Naive z: | z ingenuo: | наївне z: | translated |
| coverage | cobertura | покриття | translated |
| width | ancho | ширина | translated |
| reject | rechazar | відхилити | translated |
| when | si | коли | translated |
| power | potencia | потужність | translated |
| at least one of / tests rejects | al menos uno de los / contrastes rechaza | хоча б один із / тестів відхиляє | translated |
| with probability | con probabilidad | з імовірністю | translated |
| hits | aciertos | влучання | translated |
| hit or miss | acierto o fallo | влучання чи промах | translated |
| mean value | valor medio | середнє значення | translated |
| GBM | MBG | ГБР | translated |
| theory | teoría | теорія | translated |
| estimate | estimación | оцінка | translated |
| leverage | palanca | важіль | translated |
| SE, BS, loc, imp, old, new, payoff, vega | - | - | notation |

## LAB02 Law of large numbers terms

| en | es | uk | note |
|---|---|---|---|
| running mean x̄ₖ | media acumulada x̄ₖ | поточне середнє x̄ₖ | es y title shortened to "Media x̄ₖ" (DEC-443) |
| sequence | secuencia | послідовність | |
| path (of a sequence) | trayectoria | траєкторія | |
| band (≈ 95 %) | banda | смуга | |
| normal approximation | aproximación normal | нормальне наближення | |
| coverage (of a band) | cobertura | покриття | |
| error | error | похибка | |
| standard error | error estándar | стандартна похибка | |
| typical error σ/√k | error típico | типова похибка | |
| reference line | recta de referencia | опорна лінія | |
| log-log axes | ejes log-log | подвійна логарифмічна шкала | |
| log scale | escala logarítmica | логарифмічна шкала | |
| Log / Linear (x-axis) | Log / Lineal | Логарифмічна / Лінійна | segmented control |
| Show band | Mostrar banda | Показати смугу | |
| Cauchy (distribution) | Cauchy | Коші | uk "Коші (Cauchy)" at first use in running text |
| location x₀ / scale γ | posición x₀ / escala γ | зсув x₀ / масштаб γ | Cauchy parameters |
| heavy tails | colas pesadas | важкі хвости | preset |
| run (of the lab) | ejecución | запуск | |
| draws (work warning) | extracciones | значення / значень | uk plural after a count |
| converge | converger | збігатися | |
| settle (averages) | asentarse | стабілізуватися | |
| finite mean | media finita | скінченне середнє | |
| Jakob Bernoulli | Jakob Bernoulli | Якоб Бернуллі (Jakob Bernoulli) | name |
| Pascal / Fermat / Huygens | Pascal / Fermat / Huygens | Паскаль / Ферма / Гюйгенс | names; uk Latin form at first use |
| Poisson | Poisson | Пуассон (Poisson) | name |
| Chebyshev / Markov / Kolmogorov | Chebyshev / Markov / Kolmogorov | Чебишов / Марков / Колмогоров | names; uk Latin form at first use |
| in Latin | en latín | латиною | language note |

## LAB03 Central limit theorem terms

| en | es | uk | note |
|---|---|---|---|
| replicate | réplica | повторення | uk after a count: 1-4 повторення, else повторень; not реплікація, which is LAB10's replication |
| Replicates R | Réplicas R | Повторення R | parameter |
| Observations per replicate n | Observaciones por réplica n | Спостереження на повторення n | parameter |
| Lower bound a / Upper bound b | Límite inferior a / Límite superior b | Нижня межа a / Верхня межа b | parameters |
| Histogram shows | El histograma muestra | Гістограма показує | parameter |
| Raw means | Medias brutas | Сирі середні | show choice; Z stays Z |
| central limit theorem | teorema central del límite | центральна гранична теорема |  |
| source (distribution) | distribución de origen | вихідний розподіл | the distribution averaged |
| standardised mean Z | media estandarizada Z | стандартизоване середнє Z |  |
| standard normal | normal estándar | стандартний нормальний (розподіл) |  |
| replicate mean x̄ | media de la réplica x̄ | середнє повторення x̄ |  |
| skewness | asimetría | асиметрія |  |
| excess kurtosis | exceso de curtosis | ексцес |  |
| skewed | asimétrico | скошений |  |
| standard error | error estándar | стандартна похибка |  |
| tail (of a distribution) | cola | хвіст |  |
| lattice (of possible values) | retícula | ґратка |  |
| filled bars / dashed curve | barras rellenas / curva discontinua | заповнені стовпці / пунктирна крива | legend, chart summary |
| outlined markers | marcadores huecos | контурні маркери | legend |
| SD / Skew | DT / Asim. | СВ / Асим. | phone strip abbreviations |
| Probability mass (LAB03 y title) | Masa de prob. | P(X = x) | width-forced short forms of masa de probabilidad and the notation (DEC-443), not new terms |
| in Latin | en latín | латиною | paper language note |
| Abraham de Moivre | Abraham de Moivre | Абрахам де Муавр (Abraham de Moivre) | name |
| Laplace | Laplace | Лаплас (Laplace) | name |
| Lyapunov / Lindeberg | Lyapunov / Lindeberg | Ляпунов (Lyapunov) / Ліндеберг (Lindeberg) | names |
| Pólya | Pólya | Пойа (Pólya) | name |

## LAB04 Estimation and confidence intervals terms

| en | es | uk | note |
|---|---|---|---|
| estimation | estimación | оцінювання | the lab's topic; an estimate is in *Formula words* |
| confidence interval | intervalo de confianza | довірчий інтервал | |
| confidence (level) 1 − α | confianza / nivel de confianza 1 − α | рівень довіри 1 − α | parameter label: es Confianza, uk Рівень довіри |
| replicate | réplica | повторення | uk plural after a count: 1-4 повторення, else повторень |
| population | población | генеральна сукупність | |
| true mean / true value | media verdadera / valor verdadero | справжнє середнє / справжнє значення | |
| cover / covers μ | cubrir / cubre μ | покривати / покриває μ | |
| miss (an interval that misses) | fallo / no cubre | промах / не покриває | canvas label: fallo, промах |
| running coverage | cobertura acumulada | поточне покриття | |
| theoretical coverage | cobertura teórica | теоретичне покриття | |
| nominal 1 − α | 1 − α nominal | номінальне 1 − α | |
| running mean | media acumulada | поточне середнє | |
| quantile | cuantil | квантиль | |
| Student t (method) | t de Student | t Стьюдента | as in *Formula words* |
| naive z (method) | z ingenuo | наївне z | as in *Formula words* |
| standard deviation | desviación típica | стандартне відхилення | running text; abbreviated in labels |
| estimator bias | sesgo del estimador | зміщення оцінок | chart heading |
| unbiased / biased | insesgado / sesgado | незміщена / зміщена | of an estimate |
| point estimate | estimación puntual | точкова оцінка | |
| pivotal quantity | cantidad pivotal | центральна статистика | "the procedure is pivotal" |
| fiducial probability | probabilidad fiducial | фідуціальна ймовірність | |
| frequency reading | interpretación frecuentista | частотне тлумачення | |
| mean width / E[width] | ancho medio / E[ancho] | середня ширина / E[ширина] | readouts |
| interval stack | pila de intervalos | стос інтервалів | legend group |
| miss column | columna de fallos | колонка промахів | |
| band | banda | смуга | coverage band |
| dashed / dotted / solid | discontinua / punteada / continua | пунктирна / крапкова / суцільна | line styles |
| thick / thin | gruesa / fina | товста / тонка | line styles |
| normal approximation | aproximación normal | нормальне наближення | |

## LAB05 Hypothesis tests terms

| en | es | uk | note |
|---|---|---|---|
| hypothesis test / test | contraste de hipótesis / contraste | перевірка гіпотез / тест | uk "тест" for one test |
| hypothesis H₀ / null distribution | hipótesis H₀ / distribución nula | гіпотеза H₀ / нульовий розподіл | |
| test statistic | estadístico de contraste | статистика тесту | |
| replicate | réplica | повторення | uk plural after a count: 1-4 повторення, else повторень |
| hypothesised mean / true mean | media hipotética / media verdadera | гіпотетичне середнє / справжнє середнє | |
| significance level | nivel de significación | рівень значущості | |
| critical value | valor crítico | критичне значення | |
| rejection region | región de rechazo | критична область | |
| reject / rejection | rechazar / rechazo | відхилити / відхилення | |
| false rejection | rechazo falso | хибне відхилення | |
| false rejection rate | tasa de rechazos falsos | частота хибних відхилень | |
| power / empirical power | potencia / potencia empírica | потужність / емпірична потужність | |
| power curve | curva de potencia | крива потужності | |
| p-value | valor p | p-значення | |
| two-sided test | contraste bilateral | двобічний тест | |
| effect (small / medium / large) | efecto (pequeño / mediano / grande) | ефект (малий / середній / великий) | Cohen's d |
| family of tests / family size | familia de contrastes / tamaño de la familia | сім’я тестів / розмір сім’ї | |
| complete / incomplete family | familia completa / incompleta | повна / неповна сім’я | |
| share of families | proporción de familias | частка сімей | |
| rate (share of tests) | tasa | частота | |
| Bonferroni correction | corrección de Bonferroni | поправка Бонферроні | |
| peeking | espiar los datos | підглядання | |
| Rejected / Not rejected | Rechazada / No rechazada | Відхилено / Не відхилено | readout decision |
| dashed / dotted (curve) | discontinua / punteada | пунктирна / крапкова | legend |
| beyond the axis | fuera del eje | за межами осі | |
| Jerzy Neyman / Egon Pearson | Jerzy Neyman / Egon Pearson | Єжи Нейман (Jerzy Neyman) / Егон Пірсон (Egon Pearson) | names |
| Cohen / Bonferroni | Cohen / Bonferroni | Коен (Cohen) / Бонферроні (Bonferroni) | names |

## LAB06 Random walks terms

| en | es | uk | note |
|---|---|---|---|
| random walk | paseo aleatorio | випадкове блукання | uk plural after a count: 1 блукання, 2-4 блукання, else блукань |
| walk (one random walk) | paseo | блукання | |
| crowd (of walks) | multitud | натовп | |
| walker | caminante | блукач | |
| path | trayectoria | траєкторія | |
| step | paso | крок | uk plural after a count: 1 крок, 2-4 кроки, else кроків |
| up-probability p | probabilidad de subida p | імовірність кроку вгору p | |
| up-step | paso hacia arriba | крок угору | |
| position Sₖ | posición Sₖ | положення Sₖ | |
| expected position | posición esperada | очікуване положення | |
| mean position | posición media | середнє положення | |
| drift | deriva | дрейф | |
| spread | dispersión | розкид | |
| band (± 2 standard deviations) | banda | смуга | |
| standard deviation | desviación típica | стандартне відхилення | unabbreviated |
| fair coin | moneda equilibrada | симетрична монета | |
| coin flip | lanzamiento de moneda | підкидання монети | |
| parity | paridad | парність | |
| arcsine law / curve | ley / curva del arcoseno | закон / крива арксинуса | |
| share (of paths, of steps) | proporción | частка | |
| time above 0 | tiempo por encima de 0 | час вище 0 | |
| above 0 / below 0 | por encima de 0 / por debajo de 0 | вище 0 / нижче 0 | |
| binomial probabilities | probabilidades binomiales | біноміальні імовірності | |
| highlighted | resaltada | виділена | legend |
| dashed / shaded | discontinua / sombreada | пунктир / затінена | legend |
| filled bars / outlined markers | barras rellenas / marcadores huecos | заповнені стовпці / контурні маркери | legend |
| readout (one value) | lectura | показник | |
| theory (strip pair) | teoría | теорія | |

## LAB07 Monte Carlo terms

| en | es | uk | note |
|---|---|---|---|
| Monte Carlo method | método de Monte Carlo | метод Монте-Карло | |
| point (random, in the square) | punto | точка | uk plural after a count: 1 точка, 2-4 точки, else точок |
| unit square | cuadrado unidad | одиничний квадрат | |
| quarter circle | cuarto de círculo | чверть кола | |
| estimator | estimador | метод оцінювання | uk prose may say оцінка |
| estimate / estimate π̂ | estimación / estimación π̂ | оцінка / оцінка π̂ | |
| hit or miss (estimator) | acierto o fallo | влучання чи промах | as the formula word |
| mean value (estimator) | valor medio | середнє значення | as the formula word |
| hits (readout) | aciertos | влучання | |
| run / main run | ejecución / ejecución principal | запуск / основний запуск | |
| replicate / replicates R | réplica / réplicas R | повторення / кількість повторень R | |
| points N | puntos N | кількість точок N | parameter label |
| standard error | error estándar | стандартна похибка | |
| error (of an estimate) | error | похибка | |
| spread (of the replicates) | dispersión | розкид | readout, chart and legend group |
| standard deviation | desviación típica | стандартне відхилення | unabbreviated |
| convergence | convergencia | збіжність | chart heading |
| band (π ± 1.96·√(v/k)) | banda | смуга | |
| trace (of the estimate) | trayectoria | траєкторія | |
| log scale | escala logarítmica | логарифмічна шкала | |
| variance per point | varianza por punto | дисперсія на одну точку | |
| normal curve | curva normal | нормальна крива | |
| height (of the curve) | altura | висота | y title |
| shaded / dashed / filled | sombreada / discontinua / relleno | затінено / пунктир / заповнена | legend marks |
| dots (drawn one by one) | uno a uno | крапками | the square's first 20 000 points |

## LAB08 Bachelier and Brownian motion terms

| en | es | uk | note |
|---|---|---|---|
| Brownian motion | movimiento browniano | броунівський рух | |
| geometric Brownian motion (GBM) | movimiento browniano geométrico (MBG) | геометричний броунівський рух (ГБР) | abbreviation as in Formula words |
| (price) path | trayectoria | траєкторія | uk after a count: 1 траєкторія, 2-4 траєкторії, else траєкторій |
| step (of time) | paso | крок | uk after a count: 1 крок, 2-4 кроки, else кроків |
| time grid | malla temporal | часова сітка | |
| drift ν | deriva ν | дрейф ν | |
| volatility σ | volatilidad σ | волатильність σ | |
| horizon T | horizonte T | горизонт T | |
| initial price S₀ | precio inicial S₀ | початкова ціна S₀ | |
| shock | perturbación | шок | a random normal increment |
| increment | incremento | приріст | |
| spread (of prices) | dispersión | розкид | |
| standard deviation | desviación típica | стандартне відхилення | in full where not abbreviated |
| standard normal | normal estándar | стандартний нормальний розподіл | |
| band ±2σ√t | banda ±2σ√t | смуга ±2σ√t | |
| GBM overlay | superposición MBG | накладання ГБР | parameter label |
| geometric twin | gemela geométrica | геометричний двійник | es feminine, agrees with trayectoria |
| arithmetic / geometric model | modelo aritmético / geométrico | арифметична / геометрична модель | |
| share below 0 | proporción por debajo de 0 | частка нижче 0 | readout |
| moments (of W) | momentos | моменти | |
| price/√yr, price/yr, years | precio/√año, precio/año, años | ціна/√рік, ціна/рік, роки | units in a parameter label |
| Mean (√yr) and variance (yr) of Wₜ | Media (√año) y var. (año) de Wₜ | Середнє і дисперсія Wₜ (√рік, рік) | y title, shortened to fit (DEC-443) |
| Density (y title of an 800 x 200 plot) | Dens. | Щільн. | abbreviated to fit at 320 px (DEC-443, DEC-190) |
| dashed / shaded / highlighted | discontinua / sombreada / resaltada | пунктир / затінена / виділена | legend marks |
| Paris Bourse | Bolsa de París | Паризька біржа | |
| rentes (French government bonds) | rentas | ренти | |
| interest rates / commodities | tipos de interés / materias primas | процентні ставки / сировинні товари | |
| Louis Bachelier | Louis Bachelier | Луї Башельє (Louis Bachelier) | name |
| Henri Poincaré | Henri Poincaré | Анрі Пуанкаре (Henri Poincaré) | name |
| Kolmogorov | Kolmogorov | Колмогоров (Kolmogorov) | name |
| Leonard Savage / Paul Samuelson | Leonard Savage / Paul Samuelson | Леонард Севідж / Пол Семюелсон | name; uk Latin form at first use |

## LAB09 Sharpe and the CAPM terms

| en | es | uk | note |
|---|---|---|---|
| return / excess return | rentabilidad / rentabilidad en exceso | дохідність / надлишкова дохідність |  |
| raw returns (with R_f) | rentabilidades totales | повні дохідності | LAB09's raw toggle |
| expected return | rentabilidad esperada | очікувана дохідність |  |
| beta / alpha | beta / alfa | бета / альфа | es la beta, el alfa; uk both feminine |
| true (value of a parameter) | verdadero, verdadera | справжній, справжня |  |
| market risk / own risk | riesgo de mercado / riesgo propio | ринковий ризик / власний ризик |  |
| risk split | división del riesgo | розклад ризику |  |
| volatility / idiosyncratic volatility | volatilidad / volatilidad idiosincrática | волатильність / ідіосинкратична волатильність |  |
| risk-free rate | tasa libre de riesgo | безризикова ставка |  |
| Security Market Line / SML | línea del mercado de valores / LMV | лінія ринку цінних паперів / SML |  |
| least squares | mínimos cuadrados | метод найменших квадратів |  |
| slope / intercept | pendiente / ordenada en el origen | нахил / вільний член |  |
| true line / fitted line | recta verdadera / recta ajustada | справжня пряма / підігнана пряма |  |
| standard error | error estándar | стандартна похибка | SE stays notation |
| t-statistic / p-value | estadístico t / valor p | t-статистика / p-значення |  |
| two-sided | bilateral | двобічний |  |
| degrees of freedom | grados de libertad | ступені вільності |  |
| significant at 5 % | significativo al 5 % | значуще на рівні 5 % |  |
| false positive | falso positivo | хибнопозитивний результат |  |
| estimation noise | ruido de estimación | шум оцінювання |  |
| residuals | residuos | залишки |  |
| spread (of values) | dispersión | розкид |  |
| portfolio / diversification | cartera / diversificación | портфель / диверсифікація |  |
| equilibrium | equilibrio | рівновага |  |
| cost of capital | coste de capital | вартість капіталу |  |
| stock / index fund | acción / fondo indexado | акція / індексний фонд | presets |
| scatter | dispersión | діаграма розсіювання | legend group |
| studied asset | activo estudiado | досліджуваний актив |  |
| run (of a simulation) | ejecución | запуск |  |
| Periods / months | Periodos / meses | Періоди / місяці | uk plural after a count: місяць, місяці, місяців |
| % per month | % al mes | % на місяць | uk y titles: % на міс. (DEC-443) |
| dashed (line) | discontinua | пунктир | legend |
| beyond the chart's edges | fuera de los bordes del gráfico | за межами графіка |  |
| Harry Markowitz, William Sharpe | Harry Markowitz, William Sharpe | Гаррі Марковіц (Harry Markowitz), Вільям Шарп (William Sharpe) | name; uk Latin form at first use |
| Jack Treynor, John Lintner, Jan Mossin, Merton Miller | Jack Treynor, John Lintner, Jan Mossin, Merton Miller | Джек Трейнор (Jack Treynor), Джон Лінтнер (John Lintner), Ян Моссін (Jan Mossin), Мертон Міллер (Merton Miller) | name; uk Latin form at first use |

## Methodology terms

| en | es | uk | note |
|---|---|---|---|
| Methodology | Metodología | Методологія | page title |
| stream (of random numbers) | flujo | потік | |
| replicate | réplica | повторення | |
| a uniform / a normal (drawn number) | número uniforme / número normal | рівномірне число / нормальне число | |
| path | trayectoria | траєкторія | |
| walk | paseo | блукання | |
| shock | perturbación | шок | |
| run (of a simulation) | ejecución | запуск | |
| engine version | versión del motor | версія рушія | |
| cumulative distribution function | función de distribución acumulada | функція розподілу | |
| standard deviation | desviación típica | стандартне відхилення | |
| running mean / running statistics | media acumulada / estadísticas acumuladas | поточне середнє / поточні статистики | |
| bias-adjusted estimator | estimador con corrección de sesgo | оцінка з поправкою на зміщення | |
| half-width | semiamplitud | півширина | |
| pivotal quantity | pivotal | центральна статистика | |
| quantile | cuantil | квантиль | |
| degrees of freedom | grados de libertad | ступені вільності | |
| continued fraction | fracción continua | ланцюговий дріб | |
| bisection | bisección | бісекція | |
| test statistic / critical value | estadístico de contraste / valor crítico | статистика тесту / критичне значення | |
| p-value | valor p | p-значення | |
| family (of tests) | familia | сім’я | |
| closed form | forma cerrada | замкнений вигляд | |
| strike | precio de ejercicio | ціна виконання | |
| maturity | vencimiento | строк до погашення | "at maturity": al vencimiento / у момент погашення |
| call / put | call / put (opción call / opción put) | опціон кол / опціон пут | |
| discounted payoff | pago descontado | дисконтована виплата | |
| hedging / hedge volatility | cobertura / volatilidad de cobertura | хеджування / волатильність хеджування | |
| rebalancing | rebalanceo | перебалансування | |
| trading days | días hábiles | торгові дні | |
| quote | cotización | котирування | |
| implied volatility / local volatility | volatilidad implícita / volatilidad local | імпліцитна волатильність / локальна волатильність | |
| stochastic volatility | volatilidad estocástica | стохастична волатильність | |
| Gauss–Legendre quadrature | cuadratura de Gauss–Legendre | квадратура Гаусса–Лежандра | |
| forward price | precio forward | форвардна ціна | |
| forward equation | ecuación forward | пряме рівняння | Dupire |
| standard error | error estándar | стандартна похибка | |
| Greeks | griegas | греки | |
| Security Market Line | línea del mercado de valores | лінія ринку цінних паперів | |
| relative error / significant digits | error relativo / cifras significativas | відносна похибка / значущі цифри | |
| References | Referencias | Література | heading |

## LAB10 Black-Scholes and replication terms

| en | es | uk | note |
|---|---|---|---|
| option (European) | opción (europea) | опціон (європейський) | |
| call / put | call / put | кол / пут | segment labels Call / Put, Кол / Пут |
| spot price S₀ | precio spot S₀ | спот-ціна S₀ | |
| strike K | precio de ejercicio K | ціна виконання K | |
| maturity | vencimiento | строк до погашення / дата погашення | uk "на дату погашення" |
| payoff | pago | виплата | |
| premium V₀ | prima V₀ | премія V₀ | |
| discounted | descontado | дисконтований | |
| riskless rate r | tasa libre de riesgo r | безризикова ставка r | parameter label: Tipo de interés r / Ставка r |
| expected return μ | rentabilidad esperada μ | очікувана дохідність μ | |
| drift | deriva | дрейф | |
| volatility σ | volatilidad σ | волатильність σ | |
| at / in / out of the money | en / dentro del / fuera del dinero | при грошах / у грошах / поза грошима | |
| arbitrage-free price | precio libre de arbitraje | безарбітражна ціна | |
| riskless profit | beneficio sin riesgo | безризиковий прибуток | |
| replicate / copy (the option) | replicar / réplica | відтворити / копія | |
| hedge / hedging | cobertura / cubrir | хеджування / хеджувальний портфель | uk "хедж" only in a short heading |
| delta hedging | cobertura delta | дельта-хеджування | |
| hedger | quien cubre | хеджер | |
| hedge error | error de cobertura | похибка хеджування | |
| spread (of the error) | dispersión | розкид | |
| rebalance / rebalancing | rebalanceo | перебалансування | |
| transaction cost κ | coste de transacción κ | транзакційні витрати κ | |
| hedge volatility σₕ | volatilidad de cobertura σₕ | волатильність хеджування σₕ | |
| model value | valor de modelo | модельна вартість | |
| option value | valor de la opción | вартість опціону | |
| Greeks: Delta, Gamma, Vega, Theta | griegas: Delta, Gamma, Vega, Theta | греки: дельта, гамма, вега, тета | |
| put–call parity | paridad put–call | паритет пут–кол | |
| path (simulated) | trayectoria | траєкторія | uk plural after a count: 1 траєкторія, 2-4 траєкторії, else траєкторій |
| step | paso | крок | uk 1 крок, 2-4 кроки, else кроків |
| running estimate | estimación acumulada | поточна оцінка | |
| standard error | error estándar | стандартна похибка | SE stays as notation |
| lognormal density | densidad lognormal | логнормальна щільність | |
| Density (y title of the 800 x 200 distribution of S_T) | Dens. | Щільн. | DEC-443: "Densidad" and "Щільність" exceed three lines at 320 px there |
| log scale | escala logarítmica | логарифмічна шкала | |
| shares / cash | acciones / efectivo | акції / грошові кошти | |
| trade (noun) | operación | угода | |
| reference (approximate rule) | referencia | орієнтир | |
| Daily / Weekly / Monthly / Quarterly | Diario / Semanal / Mensual / Trimestral | Щодня / Щотижня / Щомісяця / Щокварталу | rebalancing labels |
| tab | pestaña | вкладка | |
| Black, Scholes, Merton | Black, Scholes, Merton | Блек (Black), Шоулз (Scholes), Мертон (Merton) | uk Latin form at first use |
| Kamal and Derman | Kamal y Derman | Камал (Kamal) і Дерман (Derman) | uk Latin form at first use |
| Paul Samuelson | Paul Samuelson | Пол Семюелсон (Paul Samuelson) | |

## LAB11 Dupire and local volatility terms

| en | es | uk | note |
|---|---|---|---|
| strike K | precio de ejercicio K | ціна виконання K | |
| maturity T | vencimiento T | строк до погашення T | uk "року" after a decimal T |
| local volatility | volatilidad local | локальна волатильність | |
| implied volatility | volatilidad implícita | імпліцитна волатильність | |
| true / recovered (volatility) | verdadera / recuperada | справжня / відновлена | |
| volatility surface | superficie de volatilidad | поверхня волатильності | |
| volatility smile | sonrisa de volatilidad | усмішка волатильності | |
| skew | asimetría | перекіс | es keeps "sesgo" for bias |
| bias | sesgo | зміщення | |
| term structure / term slope | estructura temporal / pendiente temporal | строкова структура / нахил строкової структури | |
| curvature | curvatura | кривина | |
| call / call price | call / precio de la call | опціон кол / ціна опціону кол | |
| quote / quote noise | cotización / ruido de cotización | котирування / шум котирувань | |
| smoothing / smoothing bandwidth | suavizado / ancho de suavizado | згладжування / ширина згладжування | |
| heatmap | mapa de calor | теплова карта | |
| colour scale | escala de colores | шкала кольорів | |
| slice | corte | зріз | |
| cell / grid | celda / malla | комірка / сітка | |
| hatched | rayada | заштрихована | |
| invalid / undefined (cell) | no válida / sin definir | недійсна / невизначена | |
| valid (cell) | válida | допустима | |
| wings | alas | крила | |
| near / away from the money | cerca del dinero / lejos del dinero | біля грошей / далеко від грошей | |
| risk-neutral density | densidad neutral al riesgo | ризик-нейтральна щільність | |
| convex / convexity | convexa / convexidad | опукла / опуклість | |
| no-arbitrage checks | comprobaciones de no arbitraje | перевірки на відсутність арбітражу | |
| violation | violación | порушення | |
| repricing | revaloración | переоцінка | |
| time value | valor temporal | часова вартість | |
| interest rate | tipo de interés | процентна ставка | |
| Volatility (%) | Volatilidad (%) | Волатильн. (%) | y title; uk shortened to fit the slice at 320 px (DEC-443) |
| Dupire | Dupire | Дюпір (Dupire) | name |

## LAB12 Carr-Madan and FFT pricing terms

| en | es | uk | note |
|---|---|---|---|
| strike / strike K | precio de ejercicio / precio de ejercicio K | ціна виконання / ціна виконання K |  |
| call / European call | call / opción call europea | опціон кол / європейський опціон кол |  |
| call price | precio de la call | ціна опціону кол | y title |
| spot S₀ | precio spot S₀ | спот-ціна S₀ | parameter |
| rate r (interest) | tipo de interés r | процентна ставка r | parameter |
| volatility σ | volatilidad σ | волатильність σ |  |
| maturity T (years) | vencimiento T (años) | строк до погашення T (роки) | parameter |
| short-dated / long-dated | vencimiento corto / vencimiento largo | короткий строк / довгий строк | presets |
| at the money | en el dinero | «при грошах» |  |
| grid / grid size N | malla / tamaño de la malla N | сітка / розмір сітки N |  |
| grid strikes | precios de ejercicio de la malla | ціни виконання сітки |  |
| node (of the grid) | nodo | вузол |  |
| frequency step η | paso de frecuencia η | крок за частотою η |  |
| damping a / damped | amortiguamiento a / amortiguado | демпфування a / демпфований |  |
| truncation Nη | truncamiento Nη | усічення Nη |  |
| quadrature / quadrature rule | cuadratura / regla de cuadratura | квадратура / квадратурна формула |  |
| trapezoid rule / Simpson's rule | regla del trapecio / regla de Simpson | формула трапецій / формула Сімпсона |  |
| interpolation (cubic / linear) | interpolación (cúbica / lineal) | інтерполяція (кубічна / лінійна) |  |
| integrand | integrando | підінтегральна функція |  |
| characteristic function | función característica | характеристична функція |  |
| fast Fourier transform (FFT) | transformada rápida de Fourier (FFT) | швидке перетворення Фур’є (FFT) | FFT stays as the abbreviation |
| log strike | logaritmo del precio de ejercicio | логарифм ціни виконання |  |
| strip (of strikes) | serie | серія |  |
| accuracy window | ventana de precisión | вікно точності |  |
| absolute error / analytic price | error absoluto / precio analítico | абсолютна похибка / аналітична ціна |  |
| Monte Carlo paths | trayectorias de Monte Carlo | траєкторії Монте-Карло |  |
| standard error / half width | error estándar / semiamplitud | стандартна похибка / півширина |  |
| discounted payoff | pago descontado | дисконтована виплата |  |
| geometric Brownian motion | movimiento browniano geométrico | геометричний броунівський рух |  |
| Fourier pricing | valoración por Fourier | ціноутворення через перетворення Фур’є |  |
| closed form | forma cerrada | замкнений вигляд |  |
| nanoseconds ... seconds (spoken) | nanosegundos ... segundos | наносекунди ... секунди | the symbols ns, µs, ms, s stay; uk agrees with the number |

## LAB13 Joint distributions, covariance and correlation terms

| en | es | uk | note |
|---|---|---|---|
| pair (X, Y) | par | пара | uk after a count: 1 пара, 2-4 пари, else пар |
| scale σₓ, σᵧ | escala | масштаб | parameter |
| slice centre x₀ / slice band | centro del corte / banda del corte | центр зрізу / смуга зрізу | slice as LAB11's |
| independent pair (Z₁, Z₂) | par independiente | незалежна пара | |
| covariance ellipses | elipses de covarianza | еліпси коваріації | |
| marginal histograms | histogramas marginales | маргінальні гістограми | |
| conditional mean / standard deviation | media / desviación típica condicional | умовне середнє / стандартне відхилення | |
| outlier cluster | grupo de valores atípicos | кластер викидів | the mixture family's |
| bivariate normal | normal bivariante | двовимірний нормальний розподіл | |
| positive semidefinite | semidefinida positiva | додатно напіввизначена | of a matrix |
| lower-triangular | triangular inferior | нижньотрикутна | of a matrix |
| singular (matrix) | singular | вироджена | |
| linear dependence | dependencia lineal | лінійна залежність | |
| index of co-relation | índice de co-relación | індекс ко-реляції | Galton's term |
| product-moment correlation | correlación producto-momento | кореляція моментів добутку | |
| Francis Galton / Charles Spearman / Anscombe | Francis Galton / Charles Spearman / Anscombe | Френсіс Гальтон (Francis Galton) / Чарлз Спірмен (Charles Spearman) / Анскомб (Anscombe) | names; uk Latin form at first use |
| Royal Society | Royal Society | Королівське товариство | |

## LAB14 Linear regression and least squares terms

"Least squares", "slope", "intercept" and "residual" are LAB09's terms above.

| en | es | uk | note |
|---|---|---|---|
| leverage (regression) | palanca | важіль | es "efecto palanca" in running text; never "apalancamiento", the financial sense |
| heteroskedasticity | heterocedasticidad | гетероскедастичність | |
| normal equations | ecuaciones normales | нормальні рівняння | |
| line (a straight line) | recta | пряма | |
| your line / trial line | tu recta | ваша пряма | |
| point (x, y) | punto | точка | uk after a count: 1 точка, 2-4 точки, else точок |
| extra point | punto extra | додаткова точка | |
| errors / squared errors | errores / errores al cuadrado | похибки / квадрати похибок | your line's vertical errors |
| SSE (sum of squared errors) | la SSE | SSE | notation; es and uk feminine (suma, сума) |
| SSE map / bowl | mapa de la SSE / cuenco | карта SSE / чаша | |
| contour lines | curvas de nivel | лінії рівня | |
| (drag) handle | tirador | ручка | |
| Fit OLS (button) | Ajustar MCO | Підігнати МНК | OLS: es MCO, uk МНК |
| regression of x on y / reverse regression | regresión de x sobre y / regresión inversa | регресія x на y / обернена регресія | |
| product of slopes | producto de pendientes | добуток нахилів | |
| residual SE | SE residual | залишкова SE | SE stays notation |
| constant noise / noise that grows | ruido constante / ruido que crece | сталий шум / шум, що зростає | |
| outlier | valor atípico | викид | |
| slider range | rango de los deslizadores | діапазон повзунків | |
| Adrien-Marie Legendre / Carl Friedrich Gauss / Galton | Adrien-Marie Legendre / Carl Friedrich Gauss / Galton | Адрієн-Марі Лежандр (Adrien-Marie Legendre) / Карл Фрідріх Гаусс (Carl Friedrich Gauss) / Гальтон (Galton) | names; uk Latin form at first use |

## LAB15 Heston and stochastic volatility terms

From the title, the card and the Methodology paragraphs (specs Q-069, DEC-561, and Q-070) and
the page text (translation by recipe). "Stochastic volatility", "Gauss–Legendre quadrature" and
"forward price" are the Methodology terms above; "characteristic function" is LAB12's; Heston,
Albrecher and Lewis are in *Names*.

| en | es | uk | note |
|---|---|---|---|
| Heston model | modelo de Heston | модель Гестона (Heston) | uk Latin form at first use |
| log price | logaritmo del precio | логарифм ціни | |
| out-of-the-money option | opción fuera del dinero | опціон поза грошима | |
| put–call parity | paridad put–call | паритет пут–кол | |
| Black–Scholes inversion | inversión de Black–Scholes | обернення формули Блека–Шоулза | the implied volatility from a price |
| infinite / finite range (of an integral) | intervalo infinito / finito | нескінченний / скінченний проміжок | |
| Albrecher and others | Albrecher y otros | Альбрехер (Albrecher) та інші | the citation's "et al." in running text |
| seed | semilla | зерно | |
| semi-closed form | forma semicerrada | напівзамкнений вигляд | |
| full-truncation Euler scheme | esquema de Euler con truncamiento completo | схема Ейлера з повним усіченням | |
| positive part | parte positiva | додатна частина | of the variance |
| vol of vol | volatilidad de la volatilidad | волатильність волатильності | ξ |
| mean reversion | reversión a la media | повернення до середнього | κ |
| long-run variance | varianza de largo plazo | довгострокова дисперсія | θ |
| Feller condition | condición de Feller | умова Феллера | |
| every 2 days | cada 2 días | кожні 2 дні | steps ladder |
| twice daily | dos veces al día | двічі на день | steps ladder |
| at-the-money volatility | volatilidad en el dinero | волатильність при грошах | the term structure's line and readout |
| check strike K | precio de ejercicio de control K | контрольна ціна виконання K | the Paths check |
| percentage points (pp) | p. p. | в. п. | the skew readout's unit |
| vol (beside a variance: "≈ 20.0 % vol") | vol. | волатильн. | the approximate volatility of a variance |
| long run (chart label: √θ, θ) | a largo plazo | довгостроково | |
| equity skew | asimetría de renta variable | перекіс ринку акцій | preset |
| mean-reverting square-root process | proceso de raíz cuadrada con reversión a la media | процес квадратного кореня з поверненням до середнього | the variance's dynamics |
| path-steps | pasos de trayectoria | кроки траєкторій | work warning, as LAB10's |
| highlight colour | color de resaltado | колір виділення | a path whose variance reached 0 |
| quadrature error | error de cuadratura | похибка квадратури | the semi-closed-form price's bound |
| updates on release | se actualiza al soltar | оновиться, коли відпустите | held-panel tags |
| Implied volatility (y title of the smile and term structure) | Volatilidad implícita | Імпліцитна волатильн. | DEC-443: "Імпліцитна волатильність" exceeds three lines at 320 px there |
| Variance v (y title of the variance paths) | Varianza v | Дисп. v | DEC-443: "Дисперсія v" exceeds three lines at 320 px there |
| Spot S (y title of the spot paths) | Precio S | Ціна S | as LAB08's and LAB10's price paths |
| Steven Heston / Carr and Madan | Steven Heston / Carr y Madan | Стівен Гестон (Steven Heston) / Карр (Carr) і Мадан (Madan) | names; uk Latin form at first use |
