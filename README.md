# Vecerdi.Extensions.Logging

A `Microsoft.Extensions.Logging` provider that writes to the Unity console. Code that takes an
`ILogger`, whether it is your own or a library you brought into the project, logs to the console
with a `[Level, Category]` header, and you filter and configure it the way you do on .NET.

![Four entries in the Unity console: debug, information, a warning with a scope, and an error with an exception](Documentation~/images/console.png)

## What it does

- Registers as an ordinary provider with `AddUnityLogging()`. `ILogger<T>` injection and category
  filters work as usual.
- Reads its options and level rules from the `Logging:Unity` configuration section, like
  `Logging:Console` for the console provider, and follows configuration reloads.
- Writes one console entry per log call. The header is coloured by level in the editor and is
  plain text in a player.
- Logs an error that has an exception as one entry of the exception kind, with the exception's own
  stack trace.
- Chooses per level whether Unity captures a stack trace, which is the expensive part of a log
  call.
- Makes a `UnityEngine.Object` pushed as a scope the context of the entries logged inside it, so
  clicking an entry selects the object.
- Shows the other scopes after the header when you ask for it.

## Installation

### Through the Package Manager

This needs Unity 7. In **Window > Package Manager**, choose **+ > Install package from git URL**
and enter `https://github.com/TeodorVecerdi/Vecerdi.Extensions.Logging.git`, or add it to
`Packages/manifest.json`:

```json
{
  "dependencies": {
    "ai.vecerdi.extensions.logging": "https://github.com/TeodorVecerdi/Vecerdi.Extensions.Logging.git"
  }
}
```

### Embedded under Assets

The package also works as a folder under `Assets/`, for example as a git submodule:

```
git submodule add https://github.com/TeodorVecerdi/Vecerdi.Extensions.Logging.git Assets/Scripts/Vecerdi.Extensions.Logging
```

This library names the projects of the other Vecerdi libraries it uses
(`<UpmProjectReference Include="Vecerdi.Extensions.Core.csproj" />`) instead of giving their paths. Installed through
the Package Manager, Unity resolves those names itself. Under `Assets/` it doesn't: its list of names covers only
packages, and a name it doesn't know is dropped without an error, so the build fails on the missing types instead.
Add this to `UnityProject.Build.targets` at the project root, which Unity imports into every project outside a
package. It also makes the library usable from assembly definitions, which list its assemblies by name, and from
scripts outside any assembly definition:

```xml
<Project>
    <!-- Lets assembly definitions, and scripts outside any, use the library. -->
    <Import Project="$(MSBuildThisFileDirectory)Assets/**/Package.Build.targets" />

    <!-- Finds a project under Assets by its file name. -->
    <ItemGroup>
        <_FirstPartyProject Include="$(MSBuildThisFileDirectory)Assets/**/*.csproj" Exclude="$(MSBuildThisFileDirectory)Assets/**/*~/**" />
        <!-- An item list doesn't expand inside a property function, but metadata that holds one does. -->
        <UpmProjectReference Update="@(UpmProjectReference)">
            <_FirstPartyProjects Condition="'%(_HintPath)' == ''">@(_FirstPartyProject)</_FirstPartyProjects>
            <_HintPath Condition="'%(_HintPath)' == ''">$([System.Text.RegularExpressions.Regex]::Match('%(_FirstPartyProjects)', '[^;]*[\\/]$([System.Text.RegularExpressions.Regex]::Escape('%(Identity)'))(?=;|$)').Value)</_HintPath>
        </UpmProjectReference>
    </ItemGroup>
</Project>
```

### NuGet packages

The NuGet packages it uses are `PackageReference`s in its projects. Unity 7 restores them, but its editor
doesn't load their assemblies on its own: install the NuGet host patch into the editor with [UnityRoslynUpdater](https://github.com/TeodorVecerdi/UnityRoslynUpdater)'s
`nuget` operation (`--only nuget`). The versions come from the `Directory.Packages.props` of the project that
holds this one, or from this repository's own when there is none. They are: Microsoft.Extensions.Logging, Microsoft.Extensions.Logging.Configuration and Microsoft.Extensions.Options, and the
packages they depend on.

## Registering the provider

`AddUnityLogging` is an extension method on `ILoggingBuilder`. Call it where you set up logging:

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Vecerdi.Extensions.Logging;

var services = new ServiceCollection();
services.AddLogging(builder => {
    builder.SetMinimumLevel(LogLevel.Information);
    builder.AddUnityLogging(options => options.IncludeScopes = true);
});

var provider = services.BuildServiceProvider();
```

Without a service container, create a factory directly:

```csharp
var factory = LoggerFactory.Create(builder => builder.AddUnityLogging());
var logger = factory.CreateLogger("MyGame.Audio.Mixer");
```

A type that the container creates takes an `ILogger<T>`:

```csharp
public sealed class SaveSystem(ILogger<SaveSystem> logger) {
    public void LoadSlot(int slot) {
        logger.LogInformation("Loaded slot {Slot}", slot);
    }
}
```

## Configuration

Attach your configuration to the builder, and the level rules and the provider's options both come
from the `Logging` section:

```csharp
services.AddLogging(builder => {
    builder.AddConfiguration(configuration.GetSection("Logging"));
    builder.AddUnityLogging();
});
```

Rules under `LogLevel` apply to every provider. Rules and options under `Unity` apply to this one:

```json
{
    "Logging": {
        "LogLevel": {
            "Default": "Information",
            "System.Net.Http.HttpClient": "Warning"
        },
        "Unity": {
            "LogLevel": {
                "MyGame.Audio": "Debug"
            },
            "EnableColoredOutput": true,
            "CategorySegments": 1,
            "IncludeScopes": false,
            "StackTraces": "Always"
        }
    }
}
```

| Option | Default | Description |
|---|---|---|
| `EnableColoredOutput` | `true` | Colours the header by level. Applies in the editor only; a player always gets plain text |
| `CategorySegments` | `1` | How many trailing segments of the category name the header shows. For `MyGame.Audio.Mixer`, `1` gives `Mixer` and `2` gives `Audio.Mixer`. `null` shows the whole name |
| `IncludeScopes` | `false` | Shows the active scopes after the header, as `[key=value ...]` |
| `StackTraces` | `Always` | Which levels ask Unity to capture a stack trace: `Always`, `WarningsAndErrors`, `ErrorsOnly` or `Never` |

A delegate passed to `AddUnityLogging` runs after the options are read from configuration, so what
it sets wins. When the configuration reloads, the provider uses the new options from the next
entry on.

## Levels and exceptions

| `LogLevel` | Console entry |
|---|---|
| `Trace`, `Debug`, `Information` | Log |
| `Warning` | Warning |
| `Error`, `Critical` | Error |

An exception logged at `Warning` or below is added to the entry's text.

An exception logged at `Error` or `Critical` becomes one entry of the exception kind, named
`LoggedException`. Its text is the header, your message, and the exception's type and message. Its
stack trace is the exception's own, with any inner exceptions. The `StackTraces` option does not
apply to these entries.

## Scopes

Push a `UnityEngine.Object` as a scope, and every entry logged while the scope is open has that
object as its context. Clicking the entry in the console selects the object. When several such
scopes are open, the innermost one is the context:

```csharp
using (logger.BeginScope(gameObject)) {
    logger.LogWarning("Missing audio source");
}
```

With `IncludeScopes` on, the other scopes are shown after the header. A scope that is a set of
key and value pairs is shown as `key=value`, and any other scope as its `ToString()`:

```csharp
using (logger.BeginScope(new Dictionary<string, object> { ["lobby"] = "eu-4" })) {
    logger.LogWarning("Connection lost"); // [Warning, LobbyClient] [lobby=eu-4] Connection lost
}
```

## With Vecerdi.Extensions.UnityCore

[Vecerdi.Extensions.UnityCore](https://github.com/TeodorVecerdi/Vecerdi.Extensions.UnityCore) has
`Loggers`, which gives an `ILogger` to code that cannot get one from a container, such as static
classes and editor scripts:

```csharp
using Vecerdi.Extensions.UnityCore.Logging;

private static readonly ILogger s_Logger = Loggers.For<CompilationMenuItems>();
```

`Loggers` does not write anywhere by itself. When both packages are in the project, this package
makes the Unity console its destination, at `Information` and above, from the moment the editor or
the player starts. There is nothing to call. Once your own factory exists, hand it over, and take
it back before you dispose it:

```csharp
Loggers.Initialize(provider.GetRequiredService<ILoggerFactory>());
Loggers.Initialize(null);
```

UnityCore's [logging page](https://github.com/TeodorVecerdi/Vecerdi.Extensions.UnityCore/blob/main/Documentation~/utilities/logging.md)
describes `Loggers` in full.

This support is in a separate assembly, `Vecerdi.Extensions.Logging.UnityCore`, which compiles it only when
UnityCore is in the project, installed through the Package Manager or under `Assets/` alike: the project defines
`VELOG_UNITY_CORE_SUPPORT` itself when its reference to `Vecerdi.Extensions.Core` resolves, and is empty otherwise.

## With Vecerdi.Extensions.DependencyInjection

[Vecerdi.Extensions.DependencyInjection](https://github.com/TeodorVecerdi/Vecerdi.Extensions.DependencyInjection)
builds the container before the first scene loads. Register the provider and hand the factory to
`Loggers` from its `ServiceManager`:

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UnityEngine;
using Vecerdi.Extensions.DependencyInjection;
using Vecerdi.Extensions.Logging;
using Vecerdi.Extensions.UnityCore.Logging;

internal static class LoggingConfiguration {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Configure() {
        ServiceManager.RegisterServices((services, configuration) => {
            services.AddLogging(builder => {
                builder.AddConfiguration(configuration.GetSection("Logging"));
                builder.AddUnityLogging();
            });
        });

        ServiceManager.RegisterPostInitializationAction(provider => Loggers.Initialize(provider.GetRequiredService<ILoggerFactory>()));
    }
}
```

A `BaseMonoBehaviour` then gets its logger like any other service:

```csharp
public sealed class PlayerHud : BaseMonoBehaviour {
    [Inject] internal ILogger<PlayerHud> Logger { get; set; } = null!;
}
```

[Vecerdi.Extensions.Configuration](https://github.com/TeodorVecerdi/Vecerdi.Extensions.Configuration)
has configuration sources for Unity, for the `Logging` section to come from.

## Tests

The `Tests/` and `UnityCore/Tests/` folders hold the package's edit-mode tests. To run them from a
Package Manager install, add `com.unity.test-framework` and list the package under `testables` in
`Packages/manifest.json`:

```json
{
  "testables": ["ai.vecerdi.extensions.logging"]
}
```

## License

[MIT](LICENSE)
