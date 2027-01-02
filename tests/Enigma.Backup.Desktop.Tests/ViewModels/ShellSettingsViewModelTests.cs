using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Enigma.Backup.Desktop.Settings;
using Enigma.Backup.Desktop.ViewModels;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.ViewModels;

/// <summary>How the window looks: what a change writes, what it tells the window, and what it refuses.</summary>
public sealed class ShellSettingsViewModelTests
{
    private readonly ShellSettings _stored = new();
    private readonly List<string?> _raised = [];
    private int _saves;

    [Fact]
    public void ItOpensOnWhatIsStored_AndWritesNothing()
    {
        _stored.NavigationBarSide = NavigationBarSide.Top;
        _stored.NavigationBarDisplay = NavigationBarDisplay.LargeIconWithTooltip;
        _stored.ShowAboutButton = false;
        _stored.CornerRadius = 4;

        ShellSettingsViewModel viewModel = Create();

        Assert.Equal(NavigationBarSide.Top, viewModel.SelectedSide.Value);
        Assert.Equal(NavigationBarDisplay.LargeIconWithTooltip, viewModel.SelectedDisplay.Value);
        Assert.False(viewModel.ShowAboutButton);
        Assert.Equal(4, viewModel.CornerRadius);
        Assert.Equal(4, viewModel.AppliedCornerRadius);
        Assert.Equal(0, _saves);
    }

    [Fact]
    public void EachSwitch_IsStoredWrittenAndRaisedOnce()
    {
        ShellSettingsViewModel viewModel = Create();

        viewModel.ShowIcon = false;
        viewModel.ShowTitle = false;
        viewModel.ShowThemeButton = false;
        viewModel.ShowAboutButton = false;
        viewModel.ShowSettingsButton = false;
        viewModel.ShowSettingsButton = false;

        Assert.False(_stored.ShowIcon || _stored.ShowTitle || _stored.ShowThemeButton || _stored.ShowAboutButton || _stored.ShowSettingsButton);
        Assert.Equal(5, _saves);
        Assert.Equal(
            [
                nameof(ShellSettingsViewModel.ShowIcon),
                nameof(ShellSettingsViewModel.ShowTitle),
                nameof(ShellSettingsViewModel.ShowThemeButton),
                nameof(ShellSettingsViewModel.ShowAboutButton),
                nameof(ShellSettingsViewModel.ShowSettingsButton),
            ],
            _raised);
    }

    [Fact]
    public void TheNavigationBar_IsStoredWrittenAndRaised()
    {
        ShellSettingsViewModel viewModel = Create();

        viewModel.SelectedSide = NavigationBarSideOption.For(NavigationBarSide.Right);
        viewModel.SelectedDisplay = NavigationBarDisplayOption.For(NavigationBarDisplay.SmallIconWithTitleBeside);

        Assert.Equal(NavigationBarSide.Right, _stored.NavigationBarSide);
        Assert.Equal(NavigationBarDisplay.SmallIconWithTitleBeside, _stored.NavigationBarDisplay);
        Assert.Equal(2, _saves);
        Assert.Equal([nameof(ShellSettingsViewModel.SelectedSide), nameof(ShellSettingsViewModel.SelectedDisplay)], _raised);
    }

    [Fact]
    public void SelectingNothing_KeepsTheChoice()
    {
        _stored.NavigationBarSide = NavigationBarSide.Right;
        ShellSettingsViewModel viewModel = Create();

        viewModel.SelectedSide = null!;
        viewModel.SelectedDisplay = null!;

        Assert.Equal(NavigationBarSide.Right, viewModel.SelectedSide.Value);
        Assert.Equal(0, _saves);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(16)]
    public void ACornerRadiusInRange_IsAppliedAndWritten(int radius)
    {
        ShellSettingsViewModel viewModel = Create();

        viewModel.CornerRadius = radius;

        Assert.False(viewModel.HasErrors);
        Assert.Equal(radius, viewModel.AppliedCornerRadius);
        Assert.Equal(radius, _stored.CornerRadius);
        Assert.Equal(1, _saves);
        Assert.Contains(nameof(ShellSettingsViewModel.AppliedCornerRadius), _raised);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(17)]
    [InlineData(null)]
    public void AnyOtherCornerRadius_SaysSo_AndTheWindowKeepsItsOwn(int? typed)
    {
        ShellSettingsViewModel viewModel = Create();

        viewModel.CornerRadius = typed;

        ValidationResult error = Assert.Single(viewModel.GetErrors(nameof(ShellSettingsViewModel.CornerRadius)));
        Assert.Equal("Type a whole number from 0 to 16.", error.ErrorMessage);
        Assert.Equal(8, viewModel.AppliedCornerRadius);
        Assert.Equal(0, _saves);

        viewModel.CornerRadius = 8;

        Assert.False(viewModel.HasErrors);
        Assert.Equal(0, _saves);
    }

    [Fact]
    public void EverySideAndDisplay_IsOffered()
    {
        ShellSettingsViewModel viewModel = Create();

        Assert.Equal(Enum.GetValues<NavigationBarSide>(), viewModel.SideOptions.Select(static option => option.Value));
        Assert.Equal(Enum.GetValues<NavigationBarDisplay>(), viewModel.DisplayOptions.Select(static option => option.Value));
    }

    private ShellSettingsViewModel Create()
    {
        ShellSettingsViewModel viewModel = new(_stored, () => _saves++);
        viewModel.PropertyChanged += (_, e) => _raised.Add(e.PropertyName);

        return viewModel;
    }
}
