// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)

using GearheadMechPro.Web.Options;
using GearheadMechPro.Web.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Xunit;

namespace GearheadMechPro.Web.Tests;

public sealed class WorkspaceStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "gearhead-web-tests-" + Guid.NewGuid().ToString("N"));
    private readonly WorkspaceStore _store;

    public WorkspaceStoreTests()
    {
        Directory.CreateDirectory(_root);
        GearheadWebOptions options = new();
        options.Storage.DataRoot = Path.Combine(_root, "data");
        _store = new WorkspaceStore(new StaticOptions<GearheadWebOptions>(options), new Environment(_root));
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, true); } catch (IOException) { }
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("/")]
    [InlineData("Models/part.step")]
    [InlineData("Models\\part.step")]
    [InlineData("/Models//part.step")]
    [InlineData("a/b/c/d.ghp")]
    public void A_path_inside_the_workspace_resolves_into_it(string? path)
    {
        string workspace = _store.GetWorkspace("jane");
        string full = _store.Resolve("jane", path);
        Assert.StartsWith(workspace, full, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("..")]
    [InlineData("../other")]
    [InlineData("Models/../../x")]
    [InlineData("Models/./x")]
    [InlineData("C:/Windows/win.ini")]
    [InlineData("file.txt:stream")]
    [InlineData("name.")]
    [InlineData("bad|name")]
    [InlineData("a/b\0c")]
    public void A_path_that_leaves_the_workspace_is_refused(string path)
    {
        Assert.Throws<WorkspacePathException>(() => _store.Resolve("jane", path));
    }

    [Fact]
    public void Users_never_share_a_workspace()
    {
        Assert.NotEqual(_store.GetWorkspace("jane"), _store.GetWorkspace("john"));
        Assert.Equal(_store.GetWorkspace("jane"), _store.GetWorkspace("JANE"));
    }

    [Fact]
    public void A_full_path_is_reported_relative_to_the_workspace()
    {
        string full = _store.Resolve("jane", "Models/a.step");
        Assert.Equal("Models/a.step", _store.ToRelative("jane", full));
        Assert.Equal("", _store.ToRelative("jane", _store.GetWorkspace("jane")));
        Assert.Equal("", _store.ToRelative("jane", _store.GetWorkspace("john")));
    }

    [Fact]
    public void A_listing_shows_folders_first_and_hides_hidden_files()
    {
        string workspace = _store.GetWorkspace("jane");
        Directory.CreateDirectory(Path.Combine(workspace, "zfolder"));
        File.WriteAllText(Path.Combine(workspace, "a.txt"), "a");
        string hidden = Path.Combine(workspace, "secret.txt");
        File.WriteAllText(hidden, "s");
        File.SetAttributes(hidden, FileAttributes.Hidden);
        IReadOnlyList<WorkspaceEntry> entries = _store.List("jane", "");
        Assert.Equal(new[] { "zfolder", "a.txt" }, entries.Select(e => e.Name));
        Assert.True(entries[0].IsDirectory);
    }

    [Fact]
    public void Samples_are_copied_once()
    {
        string models = Path.Combine(_root, "Models");
        Directory.CreateDirectory(models);
        File.WriteAllText(Path.Combine(models, "cube.inp"), "*NODE");
        _store.ProvisionSamples("jane", models);
        string copy = Path.Combine(_store.GetWorkspace("jane"), "Models", "cube.inp");
        Assert.True(File.Exists(copy));
        File.Delete(copy);
        _store.ProvisionSamples("jane", models);
        Assert.False(File.Exists(copy));
    }

    private sealed class StaticOptions<T> : IOptionsMonitor<T>
    {
        public StaticOptions(T value) { CurrentValue = value; }
        public T CurrentValue { get; }
        public T Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }

    private sealed class Environment : IWebHostEnvironment
    {
        public Environment(string root) { ContentRootPath = root; WebRootPath = root; }
        public string WebRootPath { get; set; }
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "tests";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Test";
    }
}
