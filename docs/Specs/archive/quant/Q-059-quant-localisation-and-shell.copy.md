# Q-059 copy - Spanish and Ukrainian shell text

Used by Q-059 task 3 and rules R16-R18. One entry per member of the English
class it translates (`Text/<Class>.cs` or, for strings that are literals in Razor today, the
member Q-059 creates for them). English stays in the base class and is not repeated here except
where a member is new. Agent-written; the owner reviews it at the spec review.

Conventions for both languages (DEC rows of Q-058/Q-059):

- Notation, units, `%`, the product name "Quant", query keys and cited titles stay as they are;
  a cited title on an es/uk page is wrapped in `lang="en"`.
- Numbers keep the fixed "en" profile (2.7): "5 000" is written with the same separator as the
  English source (U+202F in `HomeText.HeroAlternative`).
- Spanish uses sentence case like the English; Ukrainian uses sentence case and the typographic
  apostrophe U+2019.

## Glossary - lab titles

Every later translation spec reuses these. A personal name follows the language's usage; Ukrainian
gives the Latin form in parentheses on its first use in a page's running text, not in a title.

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

Group labels (`CatalogueText.GroupLabel`): Probability & Statistics - es "Probabilidad y estadística",
uk "Ймовірність і статистика"; Quantitative Finance - es "Finanzas cuantitativas", uk "Кількісні фінанси".

## SiteText and the top bar

| Member | es | uk |
|---|---|---|
| Labs | Laboratorios | Лабораторії |
| AllLabs | Todos los laboratorios | Усі лабораторії |
| Methodology | Metodología | Методологія |
| About | Acerca de | Про проєкт |
| FooterLine | Cada laboratorio se ejecuta en tu navegador. El mismo enlace, los mismos números. | Кожна лабораторія працює у вашому браузері. Те саме посилання - ті самі числа. |
| RoadmapLine | Vienen más laboratorios: consulta la hoja de ruta. | Незабаром будуть нові лабораторії - дивіться дорожню карту. |
| Theme (new; Razor literal today) | Tema | Тема |
| Motion (new) | Movimiento | Анімація |
| Display (new) | Visualización | Вигляд |
| ThemeSystem / MotionSystem (new, "System") | Sistema | Як у системі |
| ThemeLight (new, "Light") | Claro | Світла |
| ThemeDark (new, "Dark") | Oscuro | Темна |
| MotionReduced (new, "Reduced") | Reducido | Зменшена |
| MotionFull (new, "Full") | Completo | Повна |
| FooterNav (new, `aria-label` "Footer") | Pie de página | Нижній колонтитул |
| Language (new, switcher's name prefix "Language") | Idioma | Мова |
| EnglishTag (new, the tag on a link to an English-only page: "English") | Inglés | Англійською |

The switcher's item labels are endonyms in every language: "English", "Español", "Українська".
Its accessible name is `<Language>: <endonym of the current language>`.

## HomeText

| Member | es | uk |
|---|---|---|
| Title | Quant - laboratorios interactivos de probabilidad, estadística y finanzas cuantitativas | Quant - інтерактивні лабораторії з теорії ймовірностей, статистики та кількісних фінансів |
| Description | Laboratorios interactivos de probabilidad, estadística y finanzas cuantitativas. Cambia un parámetro, observa cómo responde el modelo y comparte cualquier estado con un enlace. | Інтерактивні лабораторії з теорії ймовірностей, статистики та кількісних фінансів. Змініть параметр, подивіться, як відповідає модель, і поділіться будь-яким станом за посиланням. |
| Headline | Mira cómo ocurre la probabilidad. | Побачте ймовірність у дії. |
| Pitch | Quant es un conjunto de laboratorios interactivos de probabilidad, estadística y finanzas cuantitativas. Arrastra un parámetro y el modelo cambia de forma ante tus ojos; pulsa reproducir y observa cómo se forma una muestra, un sorteo aleatorio cada vez. Todos los laboratorios son gratuitos, se ejecutan en tu navegador y te dan un enlace que reproduce exactamente lo que ves. | Quant - це набір інтерактивних лабораторій з теорії ймовірностей, статистики та кількісних фінансів. Потягніть параметр - і модель змінює форму просто перед вами; натисніть «Відтворити» - і вибірка наростає, по одному випадковому значенню за раз. Кожна лабораторія безкоштовна, працює у вашому браузері й дає посилання, яке відтворює саме те, що ви бачите. |
| PrimaryAction | Empieza por Distribuciones | Почніть із розподілів |
| SecondaryAction | Ver todos los laboratorios | Усі лабораторії |
| StartHereHeading | Empieza aquí | Почніть звідси |
| PauseAnimation | Pausar animación | Призупинити анімацію |
| PlayAnimation | Reproducir animación | Відтворити анімацію |
| ReplayAnimation | Repetir animación | Повторити анімацію |
| OpenInLab | Abrir esto en el laboratorio | Відкрити це в лабораторії |
| HeroAlternative | Ejemplo animado: 5 000 sorteos aleatorios de una distribución normal llenan un histograma que se asienta sobre la campana. | Анімований приклад: 5 000 випадкових значень із нормального розподілу заповнюють гістограму, яка лягає на дзвоноподібну криву. |

The hero's chart strings (`Lab01ChartText`, moved from `Lab01Text`, rule R16; the LAB01 translation
spec reuses them):

| Member | es | uk |
|---|---|---|
| AxisX | Valor x | Значення x |
| AxisYDensity | Densidad | Щільність |
| AxisYFrequency | Frecuencia relativa | Відносна частота |
| AxisYProbabilityMass | Masa de probabilidad | Імовірність |
| ChartLabel ("Histogram of the sample with the theory") | Histograma de la muestra con la teoría | Гістограма вибірки з теоретичною кривою |

## CatalogueText

| Member | es | uk |
|---|---|---|
| PageTitle | Laboratorios - Quant | Лабораторії - Quant |
| Description | Todos los laboratorios de Quant: modelos interactivos de probabilidad, estadística y finanzas cuantitativas, cada uno con sus requisitos previos y su tiempo estimado. | Усі лабораторії Quant: інтерактивні моделі з теорії ймовірностей, статистики та кількісних фінансів, кожна - з необхідними знаннями й орієнтовним часом. |
| Heading | Laboratorios | Лабораторії |
| Intro | Cada laboratorio es un modelo con el que puedes jugar. Cambia un parámetro y la imagen responde al instante; pulsa reproducir y observa cómo se acumula el azar. Cada laboratorio indica lo que necesitas saber antes de empezar. | Кожна лабораторія - це одна модель, з якою можна гратися. Змініть параметр - і зображення відразу відповідає; натисніть «Відтворити» - і подивіться, як накопичується випадковість. Кожна лабораторія каже, що потрібно знати перед початком. |
| PrerequisitesLabel | Requisitos previos | Потрібні знання |
| EstimatedTimeLabel | Tiempo estimado | Орієнтовний час |
| Time(m) | Unos {m} min | Близько {m} хв |

Lab titles are the glossary's. Questions (`LabNNQuestion`, which for LAB07-LAB12 is today the
lab's `HeaderQuestion`; Q-059 gives the catalogue its own es/uk member, the lab's own header
question stays untranslated until its lab spec, which reuses this wording):

| Lab | es | uk |
|---|---|---|
| LAB01 | ¿Cómo es una muestra de una distribución y cómo se acerca a la forma de la distribución? | Який вигляд має вибірка з розподілу і як вона наближається до форми розподілу? |
| LAB02 | ¿Por qué se estabiliza la media de muchos sorteos, y a qué velocidad? | Чому середнє багатьох значень стабілізується і як швидко? |
| LAB03 | ¿Por qué las medias de casi cualquier cosa parecen normales? | Чому середні майже будь-чого схожі на нормальний розподіл? |
| LAB04 | ¿Qué promete realmente una «confianza del 95 %»? | Що насправді обіцяє «довіра 95 %»? |
| LAB05 | ¿Qué significan el nivel de significación, los rechazos falsos y la potencia? | Що означають рівень значущості, хибні відхилення і потужність? |
| LAB06 | ¿Cuánto se aleja un paseo aleatorio, y cuánto más predecible es la multitud de paseos que un solo paseo? | Як далеко забрідає випадкове блукання і наскільки передбачуваніший натовп блукань, ніж одне блукання? |
| LAB07 | ¿Cómo calcula el azar un número determinista, y con qué precisión tras N sorteos? | Як випадковість обчислює детерміноване число і наскільки точно після N значень? |
| LAB08 | ¿Qué es el movimiento browniano y cómo es un modelo de precios basado en él? | Що таке броунівський рух і який вигляд має модель цін, побудована на ньому? |
| LAB09 | ¿Qué parte del riesgo de un activo es riesgo de mercado, qué significan α y β, y con qué precisión podemos estimarlos? | Яка частина ризику активу - ринковий ризик, що означають α і β і наскільки точно їх можна оцінити? |
| LAB10 | ¿Por qué una opción tiene un precio único que no depende del rendimiento esperado, y qué ocurre cuando la cobertura no es continua? | Чому опціон має єдину ціну, яка не залежить від очікуваної дохідності, і що стається, коли хеджування не неперервне? |
| LAB11 | ¿Cómo se convierte toda una superficie de precios de opciones en una volatilidad que depende del tiempo y del precio, y por qué es frágil? | Як цілу поверхню цін опціонів перетворити назад на волатильність, що залежить від часу й ціни, і чому це крихко? |
| LAB12 | ¿Cómo se calcula de una vez toda una franja de precios de opciones a partir de una función característica, y qué controla su precisión? | Як обчислити цілу смугу цін опціонів одразу з характеристичної функції і що визначає її точність? |

Prerequisites (`LabNNPrerequisites`):

| Lab | es | uk |
|---|---|---|
| LAB01 | álgebra de secundaria | шкільна алгебра |
| LAB02 | álgebra de secundaria; ayuda el laboratorio Distribuciones | шкільна алгебра; допоможе лабораторія «Розподіли» |
| LAB03 | álgebra de secundaria; ayuda el laboratorio Ley de los grandes números | шкільна алгебра; допоможе лабораторія «Закон великих чисел» |
| LAB04 | álgebra de secundaria; ayuda el laboratorio Teorema central del límite | шкільна алгебра; допоможе лабораторія «Центральна гранична теорема» |
| LAB05 | álgebra de secundaria; ayuda el laboratorio Estimación e intervalos de confianza | шкільна алгебра; допоможе лабораторія «Оцінювання та довірчі інтервали» |
| LAB06 | álgebra de secundaria; ayuda el laboratorio Teorema central del límite | шкільна алгебра; допоможе лабораторія «Центральна гранична теорема» |
| LAB07 | álgebra de secundaria; ayuda el laboratorio Ley de los grandes números | шкільна алгебра; допоможе лабораторія «Закон великих чисел» |
| LAB08 | cálculo de primer curso y probabilidad básica; ayuda el laboratorio Paseos aleatorios | математичний аналіз першого курсу та основи теорії ймовірностей; допоможе лабораторія «Випадкові блукання» |
| LAB09 | estadística básica (media, varianza, ajuste de una recta); ayuda el laboratorio Contrastes de hipótesis | основи статистики (середнє, дисперсія, лінійна регресія); допоможе лабораторія «Перевірка гіпотез» |
| LAB10 | probabilidad básica y la distribución normal; ayuda el laboratorio Bachelier y el movimiento browniano | основи теорії ймовірностей і нормальний розподіл; допоможе лабораторія «Башельє і броунівський рух» |
| LAB11 | derivadas parciales y volatilidad implícita; ayuda el laboratorio Black–Scholes y replicación | частинні похідні та імплайд-волатильність; допоможе лабораторія «Блек–Шоулз і реплікація» |
| LAB12 | cálculo de primer curso, probabilidad básica y números complejos; ayuda el laboratorio Black–Scholes y replicación | математичний аналіз першого курсу, основи теорії ймовірностей і комплексні числа; допоможе лабораторія «Блек–Шоулз і реплікація» |

## AboutText

| Member | es | uk |
|---|---|---|
| Title | Acerca de - Quant | Про проєкт - Quant |
| Description | Qué es Quant, qué está disponible ahora, qué viene después, y los artículos y fuentes en los que se basa. | Що таке Quant, що доступно зараз, що буде далі, а також статті й джерела, на яких він ґрунтується. |
| Heading | Acerca de Quant | Про Quant |
| WhatQuantIsHeading | Qué es Quant | Що таке Quant |
| WhatQuantIs | Quant es un lugar para aprender las matemáticas del azar y de los mercados jugando con ellas. Cada laboratorio toma una idea - una distribución, una media, un paseo aleatorio, el precio de una opción - y la convierte en un modelo que puedes cambiar y ejecutar. Ves lo que predice la teoría junto a lo que hace realmente una muestra aleatoria, y puedes compartir cualquier estado con un enlace. Quant es para personas curiosas, estudiantes, desarrolladores y analistas, y para docentes que quieren mostrar una idea en clase. Todos los laboratorios son gratuitos y no necesitan cuenta. | Quant - це місце, де можна вивчати математику випадковості й ринків, граючися з нею. Кожна лабораторія бере одну ідею - розподіл, середнє, випадкове блукання, ціну опціону - і перетворює її на модель, яку можна змінювати й запускати. Ви бачите, що передбачає теорія, поруч із тим, що насправді робить випадкова вибірка, і можете поділитися будь-яким станом за посиланням. Quant - для допитливих, студентів, розробників і аналітиків, а також для викладачів, які хочуть показати ідею на занятті. Кожна лабораторія безкоштовна й не потребує облікового запису. |
| RoadmapHeading | Hoja de ruta | Дорожня карта |
| NowLabel | Disponible ahora | Доступно зараз |
| NextLabel | Próximamente | Далі |
| Next | un Portfolio Lab para explorar carteras a largo plazo. | Portfolio Lab - лабораторія для дослідження довгострокових портфелів. |
| CreditsHeading | Créditos y referencias | Подяки та джерела |
| VideoLead | Los laboratorios de finanzas siguen el vídeo de Roman Paolucci | Фінансові лабораторії йдуть за відео Романа Паолуччі (Roman Paolucci) |
| MethodologyLead | Cómo funcionan las simulaciones, con sus propias referencias: consulta | Як працюють симуляції, з власними джерелами: дивіться |

`VideoTitle`, `VideoUrl`, `References` and `RoadmapId` stay as they are; `VideoTitle` and each
reference are marked `lang="en"` (or the reference's own language) on es/uk pages.

## NotFound

| Member (new, `SiteText` or a `NotFoundText`) | en | es | uk |
|---|---|---|---|
| Heading | Page not found | Página no encontrada | Сторінку не знайдено |
| HomeLink | Go to the home page | Ir a la página de inicio | На головну сторінку |
