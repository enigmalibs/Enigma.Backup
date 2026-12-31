using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Enigma.Backup.Desktop.Services;
using Enigma.Backup.Desktop.ViewModels;

namespace Enigma.Backup.Desktop.Tests.TestSupport;

/// <summary>An <see cref="IProfileDialogs"/> that does what a test tells it to in each dialog instead of drawing it.</summary>
internal sealed class FakeProfileDialogs : IProfileDialogs
{
    /// <summary>What to do in each chooser, in order; one with nothing queued is cancelled.</summary>
    public Queue<Action<ProfileChooserViewModel>> Choices { get; } = new();

    /// <summary>Every chooser shown, in order.</summary>
    public List<ProfileChooserViewModel> Choosers { get; } = [];

    /// <summary>Queues choosing a profile by name.</summary>
    /// <param name="name">The profile to choose.</param>
    public void Choose(string name) => Choices.Enqueue(chooser =>
    {
        chooser.Profiles.Show(name);
        chooser.ChooseCommand.Execute(null);
    });

    public Task ChooseAsync(ProfileChooserViewModel chooser)
    {
        Choosers.Add(chooser);

        if (Choices.TryDequeue(out Action<ProfileChooserViewModel>? choice))
        {
            choice(chooser);
        }

        return Task.CompletedTask;
    }
}
