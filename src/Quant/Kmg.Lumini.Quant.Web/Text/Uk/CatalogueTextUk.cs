namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// The catalogue's strings in Ukrainian (spec Q-059, R16; the copy file's *CatalogueText*): lab
/// titles and group labels from the glossary (DEC-440), questions and prerequisites per lab.
/// </summary>
public sealed class CatalogueTextUk : CatalogueText
{
    /// <inheritdoc />
    public override string PageTitle => "Лабораторії - Quant";

    /// <inheritdoc />
    public override string Description =>
        "Усі лабораторії Quant: інтерактивні моделі з теорії ймовірностей, статистики та кількісних фінансів, "
        + "кожна - з необхідними знаннями й орієнтовним часом.";

    /// <inheritdoc />
    public override string Heading => "Лабораторії";

    /// <inheritdoc />
    public override string Intro =>
        "Кожна лабораторія - це одна модель, з якою можна гратися. Змініть параметр - і зображення відразу "
        + "відповідає; натисніть «Відтворити» - і подивіться, як накопичується випадковість. Кожна лабораторія "
        + "каже, що потрібно знати перед початком.";

    /// <inheritdoc />
    public override string PrerequisitesLabel => "Потрібні знання";

    /// <inheritdoc />
    public override string EstimatedTimeLabel => "Орієнтовний час";

    /// <inheritdoc />
    public override string Lab01Title => "Розподіли";

    /// <inheritdoc />
    public override string Lab01Question =>
        "Який вигляд має вибірка з розподілу і як вона наближається до форми розподілу?";

    /// <inheritdoc />
    public override string Lab01Prerequisites => "шкільна алгебра";

    /// <inheritdoc />
    public override string Lab02Title => "Закон великих чисел";

    /// <inheritdoc />
    public override string Lab02Question => "Чому середнє багатьох значень стабілізується і як швидко?";

    /// <inheritdoc />
    public override string Lab02Prerequisites => "шкільна алгебра; допоможе лабораторія «Розподіли»";

    /// <inheritdoc />
    public override string Lab03Title => "Центральна гранична теорема";

    /// <inheritdoc />
    public override string Lab03Question => "Чому середні майже будь-чого схожі на нормальний розподіл?";

    /// <inheritdoc />
    public override string Lab03Prerequisites => "шкільна алгебра; допоможе лабораторія «Закон великих чисел»";

    /// <inheritdoc />
    public override string Lab04Title => "Оцінювання та довірчі інтервали";

    /// <inheritdoc />
    public override string Lab04Question => "Що насправді обіцяє «довіра 95 %»?";

    /// <inheritdoc />
    public override string Lab04Prerequisites =>
        "шкільна алгебра; допоможе лабораторія «Центральна гранична теорема»";

    /// <inheritdoc />
    public override string Lab05Title => "Перевірка гіпотез";

    /// <inheritdoc />
    public override string Lab05Question => "Що означають рівень значущості, хибні відхилення і потужність?";

    /// <inheritdoc />
    public override string Lab05Prerequisites =>
        "шкільна алгебра; допоможе лабораторія «Оцінювання та довірчі інтервали»";

    /// <inheritdoc />
    public override string Lab06Title => "Випадкові блукання";

    /// <inheritdoc />
    public override string Lab06Question =>
        "Як далеко забрідає випадкове блукання і наскільки передбачуваніший натовп блукань, ніж одне блукання?";

    /// <inheritdoc />
    public override string Lab06Prerequisites =>
        "шкільна алгебра; допоможе лабораторія «Центральна гранична теорема»";

    /// <inheritdoc />
    public override string Lab07Title => "Монте-Карло";

    /// <inheritdoc />
    public override string Lab07Question =>
        "Як випадковість обчислює детерміноване число і наскільки точно після N значень?";

    /// <inheritdoc />
    public override string Lab07Prerequisites => "шкільна алгебра; допоможе лабораторія «Закон великих чисел»";

    /// <inheritdoc />
    public override string Lab08Title => "Башельє і броунівський рух";

    /// <inheritdoc />
    public override string Lab08Question =>
        "Що таке броунівський рух і який вигляд має модель цін, побудована на ньому?";

    /// <inheritdoc />
    public override string Lab08Prerequisites =>
        "математичний аналіз першого курсу та основи теорії ймовірностей; допоможе лабораторія «Випадкові блукання»";

    /// <inheritdoc />
    public override string Lab09Title => "Шарп і CAPM";

    /// <inheritdoc />
    public override string Lab09Question =>
        "Яка частина ризику активу - ринковий ризик, що означають α і β і наскільки точно їх можна оцінити?";

    /// <inheritdoc />
    public override string Lab09Prerequisites =>
        "основи статистики (середнє, дисперсія, лінійна регресія); допоможе лабораторія «Перевірка гіпотез»";

    /// <inheritdoc />
    public override string Lab10Title => "Блек–Шоулз і реплікація";

    /// <inheritdoc />
    public override string Lab10Question =>
        "Чому опціон має єдину ціну, яка не залежить від очікуваної дохідності, і що стається, коли хеджування не "
        + "неперервне?";

    /// <inheritdoc />
    public override string Lab10Prerequisites =>
        "основи теорії ймовірностей і нормальний розподіл; допоможе лабораторія «Башельє і броунівський рух»";

    /// <inheritdoc />
    public override string Lab11Title => "Дюпір і локальна волатильність";

    /// <inheritdoc />
    public override string Lab11Question =>
        "Як цілу поверхню цін опціонів перетворити назад на волатильність, що залежить від часу й ціни, і чому це "
        + "крихко?";

    /// <inheritdoc />
    public override string Lab11Prerequisites =>
        "частинні похідні та імплайд-волатильність; допоможе лабораторія «Блек–Шоулз і реплікація»";

    /// <inheritdoc />
    public override string Lab12Title => "Карр–Мадан і ціноутворення через FFT";

    /// <inheritdoc />
    public override string Lab12Question =>
        "Як обчислити цілу смугу цін опціонів одразу з характеристичної функції і що визначає її точність?";

    /// <inheritdoc />
    public override string Lab12Prerequisites =>
        "математичний аналіз першого курсу, основи теорії ймовірностей і комплексні числа; допоможе лабораторія "
        + "«Блек–Шоулз і реплікація»";

    /// <inheritdoc />
    public override string Lab13Title => "Спільні розподіли, коваріація і кореляція";

    /// <inheritdoc />
    public override string Lab13Question =>
        "Як дві випадкові величини змінюються разом, що вимірюють коваріація і кореляція і чого вони не помічають?";

    /// <inheritdoc />
    public override string Lab13Prerequisites => "шкільна алгебра; допоможе лабораторія «Розподіли»";

    /// <inheritdoc />
    public override string Lab14Title => "Лінійна регресія і метод найменших квадратів";

    /// <inheritdoc />
    public override string Lab14Question =>
        "Яка пряма найкраще описує хмару точок, наскільки можна довіряти її нахилу і що може її зіпсувати?";

    /// <inheritdoc />
    public override string Lab14Prerequisites =>
        "базова статистика (середнє, дисперсія, перевірка гіпотез); допоможе лабораторія «Спільні розподіли, "
        + "коваріація і кореляція»";

    /// <inheritdoc />
    public override string Lab15Title => "Гестон і стохастична волатильність";

    /// <inheritdoc />
    public override string Lab15Question =>
        "Що відбувається з цінами опціонів, коли сама волатильність випадкова, і який параметр формує усмішку "
        + "імпліцитної волатильності?";

    /// <inheritdoc />
    public override string Lab15Prerequisites =>
        "ціни опціонів, імпліцитна волатильність і броунівський рух; допоможе лабораторія «Дюпір і локальна "
        + "волатильність»";

    /// <inheritdoc />
    public override string ProbabilityAndStatisticsLabel => "Ймовірність і статистика";

    /// <inheritdoc />
    public override string QuantitativeFinanceLabel => "Кількісні фінанси";

    /// <inheritdoc />
    public override string Time(int minutes) => $"Близько {minutes} хв";
}
