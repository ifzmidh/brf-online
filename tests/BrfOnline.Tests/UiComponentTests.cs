using Bunit;
using BrfOnline.Components.Models;
using BrfOnline.Components.UI;
using BrfOnline.Components.UI.Variants;
using Microsoft.AspNetCore.Components;

namespace BrfOnline.Tests;

public class UiComponentTests : BunitContext
{
    [Fact]
    public void Button_RendersLoadingState_AndDisablesClick()
    {
        var clicked = false;
        var cut = Render<Button>(parameters => parameters
            .Add(p => p.IsLoading, true)
            .Add(p => p.Variant, ButtonVariant.Destructive)
            .Add(p => p.OnClick, EventCallback.Factory.Create<Microsoft.AspNetCore.Components.Web.MouseEventArgs>(this, _ => clicked = true))
            .AddChildContent("Simpan"));

        var button = cut.Find("button");
        Assert.True(button.HasAttribute("disabled"));
        Assert.Contains("bg-destructive", button.GetAttribute("class"));
        Assert.Contains("Simpan", button.TextContent);
        Assert.False(clicked);
    }

    [Fact]
    public void Field_ShowsLabelRequiredAndError()
    {
        var cut = Render<Field>(parameters => parameters
            .Add(p => p.Label, "Usulan Kebutuhan")
            .Add(p => p.Required, true)
            .Add(p => p.Description, "Deskripsi bantuan")
            .Add(p => p.Error, "Wajib diisi")
            .AddChildContent("<input id='f1' />"));

        Assert.Contains("Usulan Kebutuhan", cut.Markup);
        Assert.Contains("Wajib diisi", cut.Markup);
        Assert.Contains("*", cut.Markup);
    }

    [Fact]
    public void Stepper_RendersSteps_AndInvokesStepChange()
    {
        var selectedStep = 2;
        List<StepItem> steps =
        [
            new() { Title = "Langkah 1", IsCompleted = true },
            new() { Title = "Langkah 2", Description = "Perlu dilengkapi" },
            new() { Title = "Langkah 3" }
        ];

        var cut = Render<Stepper>(parameters => parameters
            .Add(p => p.StepItems, steps)
            .Add(p => p.CurrentStep, 2)
            .Add(p => p.ShowNavigation, false)
            .Add(p => p.CurrentStepChanged, EventCallback.Factory.Create<int>(this, idx => selectedStep = idx)));

        var buttons = cut.FindAll("button");
        Assert.Equal(3, buttons.Count);

        buttons[0].Click();
        Assert.Equal(0, selectedStep);
    }
}
