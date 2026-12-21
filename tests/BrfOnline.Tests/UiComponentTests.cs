using Bunit;
using BrfOnline.Components.Ui;
using Microsoft.AspNetCore.Components;

namespace BrfOnline.Tests;

public class UiComponentTests : BunitContext
{
    [Fact]
    public void Button_RendersLoadingState_AndDisablesClick()
    {
        var clicked = false;
        var cut = Render<Button>(parameters => parameters
            .Add(p => p.Loading, true)
            .Add(p => p.Variant, "destructive")
            .Add(p => p.OnClick, EventCallback.Factory.Create<Microsoft.AspNetCore.Components.Web.MouseEventArgs>(this, _ => clicked = true))
            .AddChildContent("Simpan"));

        var button = cut.Find("button");
        Assert.True(button.HasAttribute("disabled"));
        Assert.Equal("true", button.GetAttribute("aria-busy"));
        Assert.Contains("bg-destructive", button.GetAttribute("class"));
        Assert.Contains("Simpan", button.TextContent);
        Assert.False(clicked);
    }

    [Fact]
    public void FormField_ShowsError_InsteadOfDescription()
    {
        var cut = Render<FormField>(parameters => parameters
            .Add(p => p.Label, "Usulan Kebutuhan")
            .Add(p => p.Required, true)
            .Add(p => p.Description, "Deskripsi bantuan")
            .Add(p => p.Error, "Wajib diisi")
            .AddChildContent("<input id='f1' />"));

        Assert.Contains("Usulan Kebutuhan", cut.Markup);
        Assert.Contains("Wajib diisi", cut.Markup);
        Assert.DoesNotContain("Deskripsi bantuan", cut.Markup);
        Assert.NotNull(cut.Find("[role='alert']"));
    }

    [Fact]
    public void Stepper_RendersSteps_AndInvokesStepChange()
    {
        var selectedStep = 0;
        IReadOnlyList<Stepper.StepItem> steps =
        [
            new("Langkah 1", IsCompleted: true),
            new("Langkah 2", HasError: true),
            new("Langkah 3")
        ];

        var cut = Render<Stepper>(parameters => parameters
            .Add(p => p.Steps, steps)
            .Add(p => p.CurrentStep, 0)
            .Add(p => p.CurrentStepChanged, EventCallback.Factory.Create<int>(this, idx => selectedStep = idx)));

        var buttons = cut.FindAll("button");
        Assert.Equal(3, buttons.Count);
        Assert.Equal("step", buttons[0].GetAttribute("aria-current"));

        buttons[2].Click();
        Assert.Equal(2, selectedStep);
    }
}
