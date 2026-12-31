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

    /// <summary>What to do in each form, in order; one with nothing queued is left without a change.</summary>
    public Queue<Func<ProfileFormViewModel, Task>> Edits { get; } = new();

    /// <summary>Every form shown, in order.</summary>
    public List<ProfileFormViewModel> Forms { get; } = [];

    /// <summary>Queues filling a form and saving it.</summary>
    /// <param name="fill">What to change in the form first.</param>
    public void Save(Action<ProfileFormViewModel> fill) => Edits.Enqueue(form =>
    {
        fill(form);

        return form.SaveCommand.ExecuteAsync(null);
    });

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

    public async Task EditAsync(ProfileFormViewModel form)
    {
        Forms.Add(form);

        if (Edits.TryDequeue(out Func<ProfileFormViewModel, Task>? edit))
        {
            await edit(form);
        }
    }
}
