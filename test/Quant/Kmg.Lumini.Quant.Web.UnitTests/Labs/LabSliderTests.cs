using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.Logging.Abstractions;

// The render tree types are how a renderer sees what a render writes; this test is one.
#pragma warning disable BL0006

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The slider's field regroups on every applied commit, also when the value did not change: the
// field's value is bound, so Blazor records the typed text the browser sends with the change and
// the next render's canonical text differs from it. Rendered by an in-memory renderer, no browser.
public class LabSliderTests
{
    [Fact]
    public async Task FieldChange_TypedValueEqualsCurrentUngrouped_FieldRewrittenGrouped()
    {
        var definition = Lab03.Definition.Parameters.Single(p => p.Id == Lab03.ReplicatesId);
        var values = Lab03.Definition.Defaults().With(Lab03.ReplicatesId, 4096);
        var spec = new ControlSpec(Step: 1, PageStep: 10, Decimals: 0, Ladder: null);

        var written = await CommitAsync(definition, spec, values, "4096");

        written.ShouldBe([NumberFormat.Plain(4096)]);
        written[0].ShouldNotBe("4096");
    }

    [Fact]
    public async Task FieldChange_PercentFieldTypedEqualValueOtherForm_FieldRewrittenToPercentText()
    {
        var definition = Lab03.Definition.Parameters.Single(p => p.Id == Lab03.ProbabilityId);
        var values = Lab03.Definition.Defaults().With(Lab03.ProbabilityId, 0.25);
        var spec = new ControlSpec(Step: 0.01, PageStep: 0.1, Decimals: 2, Ladder: null, DisplayScale: 100, DisplayUnit: "%");

        var written = await CommitAsync(definition, spec, values, "25.0");

        written.ShouldBe(["25"]);
    }

    [Fact]
    public async Task Render_WithSecondaryText_ShowsItBesideTheField()
    {
        var (definition, spec, values) = Replicates(4096);
        using var renderer = new CapturingRenderer();

        var componentId = await renderer.Dispatcher.InvokeAsync(() => renderer.RenderAsync(Parameters(
            definition, spec, values, secondary: v => $"x{v}")));

        renderer.SecondaryTextOf(componentId).ShouldBe("x4096");
        renderer.AttributeValuesOf(componentId, "aria-describedby")
            .ShouldContain(v => v.Contains("lab03-" + definition.Id + "-secondary"));
    }

    [Fact]
    public async Task RangeInput_WithSecondaryText_RendersTheNewValuesText()
    {
        var (definition, spec, values) = Replicates(4096);
        using var renderer = new CapturingRenderer();
        var current = values;
        var parameters = Parameters(definition, spec, values, secondary: v => $"x{v}", getValues: () => current,
            onDrag: (id, position) =>
            {
                current = current.With(id, position);
                return false;
            });

        var componentId = await renderer.Dispatcher.InvokeAsync(() => renderer.RenderAsync(parameters));
        var handlerId = renderer.HandlerOf(componentId, $"lab03-{definition.Id}-range", "oninput");

        await renderer.Dispatcher.InvokeAsync(() => renderer.DispatchEventAsync(
            handlerId,
            new EventFieldInfo { ComponentId = componentId, FieldValue = "100" },
            new ChangeEventArgs { Value = "100" }));

        renderer.SecondaryTextOf(componentId).ShouldBe("x100");
    }

    [Fact]
    public async Task Render_WithoutSecondaryText_RendersNoSecondary()
    {
        var (definition, spec, values) = Replicates(4096);
        using var renderer = new CapturingRenderer();

        var componentId = await renderer.Dispatcher.InvokeAsync(() => renderer.RenderAsync(Parameters(definition, spec, values)));

        renderer.SecondaryTextOf(componentId).ShouldBeNull();
        renderer.AttributeValuesOf(componentId, "aria-describedby")
            .ShouldNotContain(v => v.Contains("-secondary"));
    }

    private static (ParameterDefinition Definition, ControlSpec Spec, ParameterValues Values) Replicates(double value) =>
        (Lab03.Definition.Parameters.Single(p => p.Id == Lab03.ReplicatesId),
         new ControlSpec(Step: 1, PageStep: 10, Decimals: 0, Ladder: null),
         Lab03.Definition.Defaults().With(Lab03.ReplicatesId, value));

    private static ParameterView Parameters(
        ParameterDefinition definition, ControlSpec spec, ParameterValues values,
        Func<double, string>? secondary = null, Func<ParameterValues>? getValues = null,
        Func<string, double, bool>? onDrag = null)
    {
        var map = new Dictionary<string, object?>
        {
            [nameof(LabSlider.Values)] = getValues ?? (() => values),
            [nameof(LabSlider.Definition)] = definition,
            [nameof(LabSlider.Spec)] = spec,
            [nameof(LabSlider.Label)] = ((string Name, string? Symbol))("Name", null),
            [nameof(LabSlider.IdPrefix)] = "lab03",
        };
        if (secondary is not null)
        {
            map[nameof(LabSlider.SecondaryText)] = secondary;
        }

        if (onDrag is not null)
        {
            map[nameof(LabSlider.OnDrag)] = onDrag;
        }

        return ParameterView.FromDictionary(map);
    }

    // Renders a slider at values, commits typed in its field (an applied change that leaves the
    // value as it is), and returns the values the render after the commit writes to the field.
    private static async Task<IReadOnlyList<string>> CommitAsync(
        ParameterDefinition definition, ControlSpec spec, ParameterValues values, string typed)
    {
        using var renderer = new CapturingRenderer();
        var fieldId = $"lab03-{definition.Id}-field";
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            [nameof(LabSlider.Values)] = (Func<ParameterValues>)(() => values),
            [nameof(LabSlider.Definition)] = definition,
            [nameof(LabSlider.Spec)] = spec,
            [nameof(LabSlider.Label)] = ((string Name, string? Symbol))("Name", null),
            [nameof(LabSlider.IdPrefix)] = "lab03",
            [nameof(LabSlider.OnTyped)] = (Func<string, string?, LabChange>)((_, _) => LabChange.To(Transition.None)),
        });

        var componentId = await renderer.Dispatcher.InvokeAsync(() => renderer.RenderAsync(parameters));
        var handlerId = renderer.ChangeHandlerOf(componentId, fieldId);

        renderer.ValueWrites.Clear();
        await renderer.Dispatcher.InvokeAsync(() => renderer.DispatchEventAsync(
            handlerId,
            new EventFieldInfo { ComponentId = componentId, FieldValue = typed },
            new ChangeEventArgs { Value = typed }));

        return [.. renderer.ValueWrites];
    }

    private sealed class CapturingRenderer() : Renderer(new EmptyServices(), NullLoggerFactory.Instance)
    {
        public List<string> ValueWrites { get; } = [];

        public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();

        // Renders the slider inside the cascading English bundle an island gives it (spec Q-060,
        // R4) and returns the slider's component id.
        public async Task<int> RenderAsync(ParameterView parameters)
        {
            var root = InstantiateComponent(typeof(CascadingValue<QuantText>));
            var rootId = AssignRootComponentId(root);
            RenderFragment slider = builder =>
            {
                builder.OpenComponent<LabSlider>(0);
                foreach (var parameter in parameters)
                {
                    builder.AddComponentParameter(1, parameter.Name, parameter.Value);
                }

                builder.CloseComponent();
            };
            await RenderRootComponentAsync(rootId, ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(CascadingValue<QuantText>.Value)] = QuantText.For(QuantLanguage.En),
                [nameof(CascadingValue<QuantText>.IsFixed)] = true,
                [nameof(CascadingValue<QuantText>.ChildContent)] = slider,
            }));

            var frames = GetCurrentRenderTreeFrames(rootId);
            for (var i = 0; i < frames.Count; i++)
            {
                if (frames.Array[i].FrameType == RenderTreeFrameType.Component)
                {
                    return frames.Array[i].ComponentId;
                }
            }

            throw new InvalidOperationException("The slider was not rendered.");
        }

        // The change handler of the element whose id is elementId, from the current frames.
        public ulong ChangeHandlerOf(int componentId, string elementId) => HandlerOf(componentId, elementId, "onchange");

        // The text of the secondary span, or null when none is rendered.
        public string? SecondaryTextOf(int componentId)
        {
            var frames = GetCurrentRenderTreeFrames(componentId);
            for (var i = 0; i < frames.Count; i++)
            {
                if (frames.Array[i].FrameType == RenderTreeFrameType.Attribute
                    && frames.Array[i].AttributeName == "data-slider-secondary")
                {
                    for (var j = i + 1; j < frames.Count; j++)
                    {
                        if (frames.Array[j].FrameType == RenderTreeFrameType.Text)
                        {
                            return frames.Array[j].TextContent;
                        }
                    }
                }
            }

            return null;
        }

        // The string values of every attribute called name in the current frames.
        public List<string> AttributeValuesOf(int componentId, string name)
        {
            var frames = GetCurrentRenderTreeFrames(componentId);
            var found = new List<string>();
            for (var i = 0; i < frames.Count; i++)
            {
                if (frames.Array[i].FrameType == RenderTreeFrameType.Attribute
                    && frames.Array[i].AttributeName == name
                    && frames.Array[i].AttributeValue is string text)
                {
                    found.Add(text);
                }
            }

            return found;
        }

        public ulong HandlerOf(int componentId, string elementId, string eventName)
        {
            var frames = GetCurrentRenderTreeFrames(componentId);
            var inElement = false;
            for (var i = 0; i < frames.Count; i++)
            {
                var frame = frames.Array[i];
                if (frame.FrameType == RenderTreeFrameType.Element)
                {
                    inElement = false;
                }
                else if (frame.FrameType == RenderTreeFrameType.Attribute)
                {
                    if (frame.AttributeName == "id" && Equals(frame.AttributeValue, elementId))
                    {
                        inElement = true;
                    }
                    else if (inElement && frame.AttributeName == eventName)
                    {
                        return frame.AttributeEventHandlerId;
                    }
                }
            }

            throw new InvalidOperationException($"No change handler on #{elementId}.");
        }

        protected override void HandleException(Exception exception) => throw exception;

        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch)
        {
            for (var c = 0; c < renderBatch.UpdatedComponents.Count; c++)
            {
                var diff = renderBatch.UpdatedComponents.Array[c];
                for (var e = 0; e < diff.Edits.Count; e++)
                {
                    var edit = diff.Edits.Array[diff.Edits.Offset + e];
                    if (edit.Type != RenderTreeEditType.SetAttribute)
                    {
                        continue;
                    }

                    var frame = renderBatch.ReferenceFrames.Array[edit.ReferenceFrameIndex];
                    if (frame.AttributeName == "value" && frame.AttributeValue is string text)
                    {
                        ValueWrites.Add(text);
                    }
                }
            }

            return Task.CompletedTask;
        }
    }

    private sealed class EmptyServices : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }
}
