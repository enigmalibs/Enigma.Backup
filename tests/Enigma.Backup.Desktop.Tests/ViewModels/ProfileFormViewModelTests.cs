using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Enigma.Backup.Core.Profiles;
using Enigma.Backup.Desktop.Tests.TestSupport;
using Enigma.Backup.Desktop.ViewModels;
using Xunit;

namespace Enigma.Backup.Desktop.Tests.ViewModels;

/// <summary>The form of a profile: which names it takes, when it may close, and what a save hands over.</summary>
public sealed class ProfileFormViewModelTests
{
    private readonly Harness _harness = new();
    private readonly List<BackupProfile> _saved = [];
    private bool _storeAccepts = true;
    private int _closes;

    [Fact]
    public void AnEmptyForm_CannotBeSaved_AndDoesNotComplain()
    {
        ProfileFormViewModel form = Form();

        Assert.False(form.CanSave);
        Assert.False(form.SaveCommand.CanExecute(null));
        Assert.Null(form.ValidationMessage);
        Assert.False(form.IsDirty);
    }

    [Fact]
    public void AMissingName_IsMentioned_OnceThereIsSomethingToSave()
    {
        ProfileFormViewModel form = Form();

        form.Editor.Inputs.AddPaths(["/docs"]);

        Assert.Equal("Give the profile a name.", form.ValidationMessage);
        Assert.False(form.CanSave);

        form.Name = "Documents";

        Assert.Null(form.ValidationMessage);
        Assert.True(form.SaveCommand.CanExecute(null));
    }

    [Theory]
    [InlineData("bad/name")]
    [InlineData("bad\\name")]
    [InlineData("bad:name")]
    [InlineData("bad?name")]
    [InlineData("trailing.")]
    public void ANameThatCouldNotBeAFile_IsRefused(string name)
    {
        ProfileFormViewModel form = Form();

        form.Name = name;

        Assert.False(form.CanSave);
        Assert.NotNull(form.ValidationMessage);
    }

    [Fact]
    public void ATakenName_IsRefused_WhateverItsCase()
    {
        ProfileFormViewModel form = Form(taken: ["Documents"]);

        form.Name = "documents";

        Assert.False(form.SaveCommand.CanExecute(null));
        Assert.Equal("A profile named 'documents' already exists.", form.ValidationMessage);
    }

    [Fact]
    public async Task Save_HandsOverEverything_UnderTheTrimmedName_AndFinishes()
    {
        ProfileFormViewModel form = Form();
        form.Name = "  Documents  ";
        form.Editor.Inputs.AddPaths(["/docs"]);
        form.Editor.OutputDirectory = "/backups";

        await form.SaveCommand.ExecuteAsync(null);

        BackupProfile saved = Assert.Single(_saved);
        Assert.Equal("Documents", saved.Name);
        Assert.Equal("/docs", Assert.Single(saved.Inputs));
        Assert.Equal("/backups", saved.OutputDirectory);
        Assert.Equal("Documents", form.SavedName);
        Assert.True(form.MayClose);
        Assert.Equal(1, _closes);
    }

    [Fact]
    public async Task ASaveTheStoreRefuses_KeepsTheFormAsItWasTyped()
    {
        _storeAccepts = false;
        ProfileFormViewModel form = Form();
        form.Name = "Documents";
        form.Editor.Inputs.AddPaths(["/docs"]);

        await form.SaveCommand.ExecuteAsync(null);

        Assert.Null(form.SavedName);
        Assert.False(form.MayClose);
        Assert.Equal(0, _closes);
        Assert.Equal("Documents", form.Name);
        Assert.Single(form.Editor.Inputs.Items);

        _storeAccepts = true;
        await form.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Documents", form.SavedName);
    }

    [Fact]
    public async Task Leaving_WithoutAChange_AsksNothing()
    {
        ProfileFormViewModel form = Form("Documents");
        Assert.True(form.MayClose);

        await form.LeaveCommand.ExecuteAsync(null);

        Assert.Empty(_harness.Dialogs.ConfirmationRequests);
        Assert.Equal(1, _closes);
        Assert.Null(form.SavedName);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Leaving_WithChanges_AsksFirst(bool nameChanged)
    {
        ProfileFormViewModel form = Form("Documents");
        if (nameChanged)
        {
            form.Name = "Papers";
        }
        else
        {
            form.Editor.Encrypt = true;
        }

        Assert.True(form.IsDirty);
        Assert.False(form.MayClose);

        _harness.Dialogs.Confirmations.Enqueue(false);
        await form.LeaveCommand.ExecuteAsync(null);

        Assert.False(form.MayClose);
        Assert.Equal(0, _closes);

        _harness.Dialogs.Confirmations.Enqueue(true);
        await form.LeaveCommand.ExecuteAsync(null);

        Assert.True(form.MayClose);
        Assert.Equal(1, _closes);
        Assert.Null(form.SavedName);
        Assert.Empty(_saved);
        Assert.Equal("Discard", _harness.Dialogs.ConfirmationRequests[^1].ConfirmLabel);
    }

    /// <remarks>
    /// Pressing Save closes the dialog before the store has answered. The form has to stay until it has, and
    /// nothing may be asked in the meantime.
    /// </remarks>
    [Fact]
    public async Task WhileASaveIsUnderWay_TheFormStays_AndAsksNothing()
    {
        TaskCompletionSource<bool> store = new();
        ProfileFormViewModel form = Create("Documents", [], _ => store.Task);

        Task saving = form.SaveCommand.ExecuteAsync(null);

        Assert.False(form.IsDirty);
        Assert.False(form.MayClose);
        await form.LeaveCommand.ExecuteAsync(null);
        Assert.Empty(_harness.Dialogs.ConfirmationRequests);
        Assert.Equal(0, _closes);

        store.SetResult(true);
        await saving;

        Assert.True(form.MayClose);
        Assert.Equal(1, _closes);
    }

    private ProfileFormViewModel Form(string name = "", string[]? taken = null) =>
        Create(name, taken ?? [], profile =>
        {
            if (_storeAccepts)
            {
                _saved.Add(profile);
            }

            return Task.FromResult(_storeAccepts);
        });

    private ProfileFormViewModel Create(string name, string[] taken, Func<BackupProfile, Task<bool>> save)
    {
        ProfileFormViewModel form = new("New profile", name, taken, _harness.CreateEditor(), _harness.Dialogs, save);
        form.CloseRequested += (_, _) => _closes++;

        return form;
    }
}
