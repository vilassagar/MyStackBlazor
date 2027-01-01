using System.Globalization;
using MyStackBlazor.Components.Form;

namespace MyStackBlazor.UnitTests.Components;

public class NumericStepAndSliderCultureTests : TestContext
{
    [Theory]
    [InlineData(0.2, 0.1, true, "0.3")]
    [InlineData(0.3, 0.1, false, "0.2")]
    [InlineData(1.1, 2.2, true, "3.3")]
    [InlineData(1e300, 1e299, true, "1.1E+300")]
    [InlineData(0, 1e-40, true, "1E-40")]
    public void Numeric_Stepper_Does_Not_Show_Binary_Rounding_Noise(double value, double step, bool up, string expected)
    {
        double? result = null;
        var cut = RenderComponent<StackNumericInput>(p => p
            .Add(c => c.Value, value).Add(c => c.Step, step)
            .Add(c => c.ValueChanged, v => result = v));
        cut.Find(up ? "button[aria-label='Increase value']" : "button[aria-label='Decrease value']").Click();
        result.Should().Be(double.Parse(expected, CultureInfo.InvariantCulture));
        cut.Find("input").GetAttribute("value").Should().Be(expected);
    }

    [Fact]
    public void Range_Slider_Keeps_Thumbs_One_Clean_Step_Apart()
    {
        double low = 0, high = 0;
        var cut = RenderComponent<StackRangeSlider>(p => p
            .Add(c => c.Min, 0).Add(c => c.Max, 1).Add(c => c.Step, 0.1)
            .Add(c => c.LowValue, 0.1).Add(c => c.HighValue, 0.3)
            .Add(c => c.LowValueChanged, v => low = v)
            .Add(c => c.HighValueChanged, v => high = v));
        cut.FindAll("input")[0].Input("0.9");
        low.Should().Be(0.2);
        cut.FindAll("input")[1].Input("0");
        high.Should().Be(0.3);
    }

    [Fact]
    public void Slider_Uses_Invariant_Html_And_Css_Numbers() => WithCulture("de-DE", () =>
    {
        double result = 0;
        var cut = RenderComponent<StackSlider>(p => p
            .Add(c => c.Min, 0.5).Add(c => c.Max, 2.5).Add(c => c.Step, 0.25).Add(c => c.Value, 0.75)
            .Add(c => c.ValueChanged, v => result = v));
        var input = cut.Find("input");
        new[] { "min", "max", "step", "value" }.Select(input.GetAttribute)
            .Should().Equal("0.5", "2.5", "0.25", "0.75");
        cut.Markup.Should().Contain("width: 12.5%").And.Contain("calc(12.5% - 10px)");
        input.Input("1.25");
        result.Should().Be(1.25);
    });

    [Fact]
    public void Range_Slider_Uses_Invariant_Html_And_Css_Numbers() => WithCulture("de-DE", () =>
    {
        double low = 0, high = 0;
        var cut = RenderComponent<StackRangeSlider>(p => p
            .Add(c => c.Min, 0.5).Add(c => c.Max, 2.5).Add(c => c.Step, 0.25)
            .Add(c => c.LowValue, 0.75).Add(c => c.HighValue, 2.25)
            .Add(c => c.LowValueChanged, v => low = v)
            .Add(c => c.HighValueChanged, v => high = v));
        foreach (var (input, value) in cut.FindAll("input").Zip(["0.75", "2.25"]))
            new[] { "min", "max", "step", "value" }.Select(input.GetAttribute)
                .Should().Equal("0.5", "2.5", "0.25", value);
        cut.Markup.Should().Contain("left:12.5%; width:75%");
        // Text shown to people still follows their culture.
        cut.FindAll("span").Select(s => s.TextContent).Should().Equal("0,5", "2,5", "0,75", "2,25");
        cut.FindAll("input")[0].Input("1.25");
        cut.FindAll("input")[1].Input("1.75");
        (low, high).Should().Be((1.25, 1.75));
    });

    private static void WithCulture(string name, Action test)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
            test();
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }
}
