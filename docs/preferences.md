# User preferences

A preference is a setting that a user chooses and finds again from one visit to the next:
the appearance (mode, theme, palette, font, density, animated backdrop, text and control sizes,
content width), the layout and state of a grid, or any application value. Since
`1.8.0`, the package holds them all through a single service, `LyraPreferences`, which keeps each value in
the browser's `localStorage` and, when the application provides one, in its database, per signed-in
user. The database takes priority: a newer value in the database replaces that of the browser and
the display updates by itself. Without a database, everything stays in the browser, through the same API.

The package has no database. It defines the `ILyraPreferenceStore` contract; the application implements it on
its own database and registers it.

## Registration

`AddLyraEuropaBlazor` registers `LyraPreferences` and `LyraAppearanceState` (scoped: a circuit in
Blazor Server, the application in WebAssembly), each only if the host does not already have its own. Without any other
call, the preferences live in the browser alone.

`AddLyraEuropaPreferences<TStore>` plugs in the database: `TStore` (a class that implements
`ILyraPreferenceStore`) is registered scoped and replaces a store registered before. The call also
registers `LyraPreferences`, so that it can be placed before or after `AddLyraEuropaBlazor`. Its second argument
sets the synchronization:

```csharp
builder.Services.AddLyraEuropaBlazor();
builder.Services.AddLyraEuropaPreferences<EfPreferenceStore>(options =>
    options.SyncInterval = TimeSpan.FromMinutes(5));
```

`LyraPreferencesOptions.SyncInterval` is one minute by default. `Timeout.InfiniteTimeSpan` switches off the
periodic synchronization; any other value must be positive, otherwise the construction of the service throws
`ArgumentOutOfRangeException`. `LyraPreferencesOptions.MinSyncGap` is 30 seconds by default: it is the
minimum time between two synchronizations on returning to the tab (the first read of a key is not
limited); `TimeSpan.Zero` removes the limit, a negative value
throws `ArgumentOutOfRangeException`. The dates of the values come from the host's `TimeProvider` when it
registers one, from the system clock otherwise, always in UTC.

`LyraPreferencesOptions.PersistGridState` (`bool`, `false`, 1.15.1) keeps the state of all grids,
even without `StateKey`, under a key deduced from the page (see [data-components.md](data-components.md),
"Every grid without `StateKey`: deduced key"); with or without a database:
`services.Configure<LyraPreferencesOptions>(options => options.PersistGridState = true)`.

## API

- `GetAsync<T>(key)`: the value, or `default` when the preference does not exist, has been deleted or no longer
  reads back as `T` (its shape has changed); the caller then keeps its own defaults.
- `SetAsync<T>(key, value)`: writes the value, serialized as JSON (web conventions of `System.Text.Json`).
  A value equal to the cache value writes nothing; as long as the cache is not open (prerender, failure of
  `GetScopeAsync`), each call raises `Changed` and writes to the database when there is one.
- `RemoveAsync(key)`: deletes the preference, which then reads back as `default`.
- `SyncAsync()`: synchronizes right away, as automatic synchronization does, but without the limit
  of `MinSyncGap`: the call always reaches the database. This is the event-driven path: an application that
  receives a change signal itself (for example through its own SignalR hub) calls it on reception;
  it can then set `SyncInterval` to `Timeout.InfiniteTimeSpan` and keep only the synchronization on
  return to the tab and this signal.
- `Changed`: raised when a preference takes a new value, with a `LyraPreferenceChangedEventArgs`:
  the key (`Key`), the JSON value (`Value`, null for a deletion) and the origin (`Origin`,
  `LyraPreferenceChangeOrigin`: `Local`, written by this circuit; `Store`, newer value read in the
  database; `OtherTab`, written by another tab of the same browser, raised even without a value change,
  see "Other tabs").
  The event can be raised off the render thread (periodic synchronization): a component goes through
  `InvokeAsync`. A handler that throws is logged and does not block the others.

A key can be neither null nor blank. The keys that start with `omni.` are those of the package;
the application prefixes its own with its own name.

## Reading, writing and synchronization

The browser serves as a cache: one `localStorage` entry per preference, under
`omni:pref:<scope>:<key>`, which carries the JSON value, its date and a "not yet confirmed by the
database" flag; the date of the last synchronization is under `omni:pref-sync:<scope>` and the instant (workstation
clock) at which the last synchronization ended under `omni:pref-synced:<scope>`. When the browser
refuses its storage (site data blocked, quota reached), the entries live in memory for the duration of
the page, without error.

- **Reading: the cache first.** `GetAsync` returns the cache value right away. The first read
  of a key in the circuit also queries the database in the background; if it holds a newer
  value, the cache is replaced and `Changed` is raised (`Store`). When the cache has nothing (new workstation,
  cleared browser), the database is read before answering, so that the first display is already right, and
  its value is cached.
- **Writing: the cache, then the database.** `SetAsync` and `RemoveAsync` write to the cache, marked as not
  confirmed, raise `Changed` (`Local`), then write to the database. Once the database agrees, the entry
  is confirmed. A database failure (an exception) is logged; the value stays in the browser,
  unconfirmed. When the browser refuses its storage, the value stays in the page only: closing the page before the
  database took it loses it, and a warning says so (likewise when there is no browser cache).
- **Replay of unconfirmed values.** At each synchronization, each unconfirmed entry is
  rewritten to the database, unless the database holds for that key a value as recent or newer:
  it is then the database value that replaces the entry (at equal date, the database wins).
  The entries that a previous page left unconfirmed (a reload that interrupted a
  write) are also sent as soon as the cache is opened, without waiting for `SyncInterval`, under the same
  arbitration by date and under the synchronization barrier: only those read at opening, a
  write made afterwards by the page leaving through its own send. A cache without unconfirmed entries costs
  the database nothing more.
- **The database wins when it is newer.** The synchronization asks the database for everything that has
  changed since the last one (`GetChangedSinceAsync`) and replaces each older cache value,
  raising `Changed` (`Store`) when the value changes. The mark of the last synchronization is the most recent
  reception date (`ReceivedAt`) returned by the database, or its `UpdatedAt` date for a preference
  that the database does not date on reception, never the workstation clock: a change dated by another workstation
  is not skipped because the two clocks differ. Arbitration between two values stays on `UpdatedAt`.
- **Automatic synchronization**, with a database only: every `SyncInterval`, each time
  the tab becomes visible again (`visibilitychange`) and at the first read of a key that the cache already holds
  (re-read of that key alone). On Blazor Server, a return to the tab during a circuit cut
  (Blazor reconnection display visible) is signalled only when the connection returns, only once,
  like the writes of another window that happened in the meantime. A synchronization already in progress is not doubled: simultaneous
  triggers share the one that is running.
- **Minimum gap (`MinSyncGap`).** Only the synchronization on return to the tab is limited: it does not
  run when the last synchronization ended less than `MinSyncGap` ago (30 seconds
  by default). The instant is kept in the browser cache: it therefore holds from one page load to
  another and from one tab to another of the same browser and the same user, so that ten tab
  switches in one minute do not make ten synchronizations. Only a successful synchronization counts: after
  a failure, the next trigger tries again. A page load always re-reads from the database each key
  of the cache that it reads (once), even right after a synchronization: after a reload, the database
  value wins over the cache. The timer (`SyncInterval`) and `SyncAsync()` are never limited.
  The price of the limit: a change made on another workstation can take up to `MinSyncGap` longer to
  arrive through the return to the tab; the timer and `SyncAsync()` remain the paths to receive it
  sooner.
- **Other tabs.** Another tab of the same browser that writes a preference of the same scope is
  followed through the browser's `storage` event: `Changed` is raised (`OtherTab`), without a database call.
  It is raised for every write of the other tab under the scope, even when the value does not change
  (entry confirmed by the database, value already known): a handler compares by itself if it cares.
  This also applies without a database.
- **Deletions (tombstones).** A deletion does not erase the entry: it writes it with a
  null value and its date, in the cache and in the database, so that the other workstations receive it like
  any change. The database therefore keeps these null-value rows and returns them in
  `GetChangedSinceAsync`.
- **Partition per user.** The cache prefix contains the scope that the database gives
  (`GetScopeAsync`), so that two users of the same browser never read each other's
  values in this cache. Without a database, the scope is `local`. The guarantee holds for the preference
  cache only: the snapshot of the first display (`LyraThemeScope.SnapshotKey`, replayed by
  `lyra-boot.js` before rendering, text and control sizes included) is not partitioned. It
  keeps the last look drawn in this browser, whoever the user: the next one sees that
  look at first display, then their own as soon as the page is rendered. A host that wants to avoid this suffixes
  `SnapshotKey` per user. The same goes for the boot copy of the default path (see "Boot
  copy"), stored in each user's entry but chosen before Blazor without knowing
  who is signed in. The scope is asked of the database again at each read, write and
  synchronization: if it has changed (sign-out then sign-in of another account, even without a call to
  `ResetUserAsync`), the service changes partition at the next use, as
  `ResetUserAsync` does. The unconfirmed values of the former user stay in their partition, they are
  never pushed into the new user's database. A database busy with another call is not awaited by a read or a write
  (the cache answers without delay); the synchronization and the write to the database then check the scope again.

An unreadable value (damaged JSON, changed shape) reads back as `default`; an unreadable cache entry
is treated as absent, the database value or the caller's default taking over.

### Boot copy

`lyra-boot.js`, included without an attribute in the `head`, reads this cache before Blazor starts and sets
the user's appearance on `<html>` before the first frame (see
[foundation-components.md](foundation-components.md), "Painting the appearance before Blazor"): the application
has neither a `localStorage` key nor a boot script of its own, the preferences stay in `LyraPreferences` alone.
The script only reads; it writes nothing anywhere.

- **What it reads**: the entry `omni:pref:<scope>:omni.appearance`, `{ "Value": "<appearance JSON>",
  "UpdatedAt": ..., "Dirty": ... }`, whose value gives the mode, the density, the backdrop motion and the
  text and control levels (names compared without case; an unknown value keeps its default).
- **What the package adds to it**: for the theme tokens, which the script cannot compute, the outermost
  `LyraThemeScope` scope stores in **the same entry** a `Boot` member: the copy of what it has
  painted (`version`, `value` (the preference for which it was drawn), `appearance`, `density`,
  `backdropMotion`, `light`, `dark`, `textSize`, `controlSize`, and `drawnAt`, the instant of the drawing on the
  workstation clock). This member is local to the browser: `lyra-preferences.js` removes it from everything it returns to .NET
  (`get`, `entries`), so it is never sent to the database, and it keeps it at each rewrite of the entry
  (synchronization, confirmation). No other key is added. If the quota refuses the entry with its copy,
  the entry is written without it (the next load then sets the attributes alone).
- **Stale copy**: if the preference has changed since the drawing (another workstation, another tab), the copy
  is discarded and only the attributes taken from the preference are set; the scope stores a new copy as soon
  as it has painted.
- **Several users** in the same browser: the signed-in scope is not known before Blazor;
  the script sets the entry drawn or changed last. Like the `SnapshotKey` snapshot, this boot
  copy is therefore not a partition guarantee: the next user sees that look at first
  display, then their own as soon as the page is rendered. The cache itself stays partitioned.
- **New workstation**: a signed-in user on a workstation that has nothing locally sees the first page
  once in the default appearance, then their own as soon as it is read from the database; from the next load on,
  the first frame is right. This first default display is unavoidable without local data.
- **Without storage** (`localStorage` that throws): nothing is set, the page starts without error in
  the default appearance.

### Prerender

During prerender, JavaScript is not reachable: with a database, reads and writes go
directly to the database and the cache is left aside; without a database, they read nothing and keep
nothing. The cache opens at the first call of the interactive render. A host that has a database therefore renders
the user's appearance from the first byte (attributes of the `LyraThemeScope`; the tokens follow
with the script, the snapshot of `lyra-boot.js` covering the first display), and a grid with
`StateKey` reads its state from the prerender on. Without a database, the state of a grid is restored at the interactive render.
This read makes the prerender wait: a `LyraThemeScope` that follows the state renders its content only
once the preference is read, and the prerender waits for the database answer for as long as it takes
(the package sets no timeout). A slow database therefore delays the first response of the page; a host
that does not want this bounds the time of `GetAsync` in its `ILyraPreferenceStore` (a database that fails or
is cancelled leaves the default appearance) or binds an appearance parameter of its `LyraThemeScope`.

## The `ILyraPreferenceStore` contract

The implementation is resolved in the user's scope and answers only for the signed-in
user: the package never passes it an identity, it finds it itself.

| Member | What it does |
|---|---|
| `GetAsync(key)` | One preference of the user, a tombstone (`Value` null) if it has been deleted, or `null` if the database has never held it. |
| `GetChangedSinceAsync(since)` | All the preferences of the user received at `since` or after, tombstones included, in any order; `null` asks for everything. `since` is the most recent reception date of a previous response: a store that fills in `ReceivedAt` compares it as `ReceivedAt >= since`, a store that leaves it null as `UpdatedAt >= since`. |
| `SaveAsync(preference)` | Writes the preference, replacing the one with the same key, with the date received (`preference.UpdatedAt`); a tombstone is kept with its date. Returns the preference that the database then holds for that key: the store is the authority on dates and the browser cache takes this answer. A store that keeps the received date returns `preference`; a store that corrects it (clock of a workstation running ahead brought back to the server time, coarser precision) returns the kept date; a store that already held a newer value and keeps it returns that value. A store that fills in `ReceivedAt` returns it with the preference it holds. |
| `GetScopeAsync()` | The user's own cache partition (see below). |

`LyraPreference.ReceivedAt` (optional, null by default) is the date at which the database recorded the value,
on its own clock. It never serves to arbitrate between two values (that is `UpdatedAt`): it only serves as
the synchronization cursor. A database that fills it in must assign it so that a value that became readable
later never carries a `ReceivedAt` earlier than that of an already readable value for the same
user: writes of one user serialized (per-user lock until commit), and
`ReceivedAt` = the later of the server time and the user's last `ReceivedAt` plus one
microsecond (the showcase does it under a PostgreSQL advisory lock per visitor). A database that
leaves it null keeps the cursor on `UpdatedAt`, with one limit: a value written later but dated before
the cursor (another workstation whose date is earlier than the last one read) is never re-read by the
incremental synchronization, only by a full read (a new browser cache).

An exception from a member interrupts nothing: a failing read lets the cache answer, a
failing write is replayed at the next synchronization, a failing `GetScopeAsync` makes
the service work with the database alone, without cache, until it succeeds (it is asked again at
the next call). Only `SyncAsync` called by the application returns the exception of a failing
`GetChangedSinceAsync`; automatic synchronization logs it.

### `GetScopeAsync`

`GetScopeAsync` is called at each read, write and synchronization: it must be cheap
(read the authentication state, without disk or network access).

The scope is written in clear text in the `localStorage` keys. It must therefore not be personal
data (email address, name, raw identifier) but an opaque value, for example a
SHA-256 hash of the user's identifier. It must be neither blank nor contain a
colon (otherwise `InvalidOperationException`), and the same user must always receive the same
value.

As long as no user is signed in, the store returns `LyraPreferences.NoUserScope` (the empty string): the
preferences read at their default values, without a warning, and the store is called for nothing
else; a value written in the meantime stays in the circuit memory, neither in the browser nor in the database. The
scope is asked again at the next read or write.

### Signed-out visitor: browser preferences

`LyraPreferencesOptions.SignedOut` is `LyraSignedOutPreferences.Defaults` by default (behaviour above).
With `LyraSignedOutPreferences.Browser`, a signed-out visitor keeps their preferences in their browser: they
are read and written in a separate `localStorage` cache (scope `visitor`, keys `omni:pref:visitor:<key>`), which
the store never sees (only `GetScopeAsync` is called, to detect the sign-in). Without a store, the option
has no effect (there is no signed-out state). A store must not return `visitor` as the scope of a
user in this mode (`InvalidOperationException`).

```csharp
builder.Services.AddLyraEuropaPreferences<EfPreferenceStore>(options =>
    options.SignedOut = LyraSignedOutPreferences.Browser);
```

- **Sign-in** (`ResetUserAsync`, or the next use): key by key, the account value wins if the
  store has one (it replaces the visible local value, raised through `Changed` with the origin `UserChanged`);
  otherwise the value that the visitor changed is saved into the account. Each visitor value is
  merged only once: it is never saved into an account that signs in later. A store that
  fails during the merge is logged; the merge is resumed at the next call.
- **Account values**: everything that the account cache writes (synchronization, write) is also copied into the
  visitor cache, so that this browser keeps the last values of the account after sign-out.
- **Sign-out**: the service returns to the visitor cache, which contains these last account values
  (raised with the origin `UserChanged`); the following changes stay local, without a store call or
  synchronization, and will be offered to the next account that signs in.

### Changing user without reloading the page

After a sign-in, a sign-out or an account change, the host calls
`LyraPreferences.ResetUserAsync()` so that the new user sees their preferences right away (without
this call, the service notices it at the next use, see the partition per user above). The scope is asked of the store again, the browser cache of the former
user is left as it is (it is partitioned per user), the values written without a user are
abandoned (merged into the account with `LyraSignedOutPreferences.Browser`), then each preference read or written in the circuit is re-read for the new user and
raised through `Changed` with the origin `LyraPreferenceChangeOrigin.UserChanged` (null value when they have
none). `LyraAppearanceState`, the grids with `StateKey` and any host listener that handles origins other
than `Local` then display the preferences of the new user, or their default values. A
synchronization or a write in progress completes first, for the former user.

```csharp
// In the host's authentication state handler.
authentication.AuthenticationStateChanged += async _ => await preferences.ResetUserAsync();
```

### Recommended table

| Column | Type | Role |
|---|---|---|
| `Id` | auto-incremented integer | Technical primary key. |
| `UserId` | text (450) | The user, as the application identifies them. |
| `Key` | text (200) | The preference key (`omni.appearance`, `omni.grid.commandes`). |
| `Value` | long text, nullable | The JSON value; null for a tombstone. |
| `UpdatedAt` | date with time zone (UTC) | The date received from `SaveAsync`. |
| `ReceivedAt` | date with time zone (UTC) | The date of recording by the database, cursor of `GetChangedSinceAsync` (see the contract). |

Unique index on (`UserId`, `Key`), index on (`UserId`, `ReceivedAt`) for `GetChangedSinceAsync`. The example
that follows, shorter, does not fill in `ReceivedAt`: it compares `since` with `UpdatedAt` (index on
(`UserId`, `UpdatedAt`)) and keeps the limit described in the contract.

### EF Core example (Blazor Server)

The entity and its configuration:

```csharp
public sealed class UserPreference
{
    public long Id { get; set; }
    public required string UserId { get; set; }
    public required string Key { get; set; }
    public string? Value { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

// In AppDbContext:
public DbSet<UserPreference> UserPreferences => Set<UserPreference>();

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<UserPreference>(entity =>
    {
        entity.ToTable("UserPreferences");
        entity.Property(p => p.UserId).HasMaxLength(450);
        entity.Property(p => p.Key).HasMaxLength(200);
        entity.HasIndex(p => new { p.UserId, p.Key }).IsUnique();
        entity.HasIndex(p => new { p.UserId, p.UpdatedAt });
    });
}
```

The store, which finds the user through `AuthenticationStateProvider`:

```csharp
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using LyraEuropa.Blazor.Components;

public sealed class EfPreferenceStore(
    IDbContextFactory<AppDbContext> contexts,
    AuthenticationStateProvider authentication) : ILyraPreferenceStore
{
    public async Task<LyraPreference?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        if (await UserIdAsync() is not { } userId)
        {
            return null;
        }

        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.UserPreferences
            .AsNoTracking()
            .Where(p => p.UserId == userId && p.Key == key)
            .Select(p => new LyraPreference(p.Key, p.Value, p.UpdatedAt))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LyraPreference>> GetChangedSinceAsync(DateTimeOffset? since, CancellationToken cancellationToken = default)
    {
        if (await UserIdAsync() is not { } userId)
        {
            return [];
        }

        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var query = db.UserPreferences.AsNoTracking().Where(p => p.UserId == userId);
        if (since is { } from)
        {
            query = query.Where(p => p.UpdatedAt >= from);
        }

        return await query
            .Select(p => new LyraPreference(p.Key, p.Value, p.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<LyraPreference> SaveAsync(LyraPreference preference, CancellationToken cancellationToken = default)
    {
        if (await UserIdAsync() is not { } userId)
        {
            // Anonymous visitor: the value stays in their browser.
            return preference;
        }

        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var row = await db.UserPreferences
            .SingleOrDefaultAsync(p => p.UserId == userId && p.Key == preference.Key, cancellationToken);
        if (row is null)
        {
            row = new UserPreference { UserId = userId, Key = preference.Key };
            db.UserPreferences.Add(row);
        }

        row.Value = preference.Value;
        row.UpdatedAt = preference.UpdatedAt;
        await db.SaveChangesAsync(cancellationToken);
        // The kept date: the one received here. A store that corrects it returns its own.
        return new LyraPreference(row.Key, row.Value, row.UpdatedAt);
    }

    public async ValueTask<string> GetScopeAsync(CancellationToken cancellationToken = default)
    {
        if (await UserIdAsync() is not { } userId)
        {
            return "anonymous";
        }

        // Opaque hash: never the identifier itself in the browser.
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("lyra-preferences|" + userId));
        return Convert.ToHexStringLower(hash);
    }

    private async Task<string?> UserIdAsync()
    {
        var state = await authentication.GetAuthenticationStateAsync();
        return state.User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}
```

And its registration:

```csharp
builder.Services.AddDbContextFactory<AppDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddLyraEuropaBlazor();
builder.Services.AddLyraEuropaPreferences<EfPreferenceStore>();
```

Notes on the example:

- `IDbContextFactory` rather than an injected `DbContext`: a Blazor Server circuit lives long and the
  service calls the store in the background (periodic synchronization, re-read of a key) while
  the user writes; a `DbContext` does not support two simultaneous operations.
- `AuthenticationStateProvider` answers during prerender as in the circuit. `IHttpContextAccessor`
  suits only static rendering and prerender: in an interactive circuit, `HttpContext` is not
  that of the current user and can be null.
- Two tabs that create the same key at the same instant can hit the unique index; the exception is
  logged by `LyraPreferences` and the write replayed at the next synchronization, which then finds
  the row.
- An anonymous visitor shares the `anonymous` scope of this browser, with nothing in the database.
- SQLite: the EF Core provider cannot compare or sort `DateTimeOffset` values in SQL; store
  `UpdatedAt` there through a value converter (`DateTimeOffsetToBinaryConverter`, for example).

### WebAssembly and Interactive Auto

In WebAssembly, the service runs in the browser: the store cannot reach the database. It calls
an HTTP API of the application (four endpoints that correspond to the four members), and it is the
server that identifies the user through their authentication (cookie, token), never through an identifier
sent by the client. The server can also compute the scope and return it. In Interactive Auto, the
server project registers the EF Core store, the client project the HTTP store, each through
`AddLyraEuropaPreferences`. In WebAssembly, the dates come from the browser clock.

### Showcase demo database

A static copy of the showcase, without an API address, has neither server nor database (the deployed showcase keeps the anonymous visitor's preferences in its API). Opened with `?store=demo` (and `&sync=<secondes>` for
periodic synchronization, switched off otherwise), it registers a demo store
(`site/LyraEuropa.Blazor.Showcase/Preferences/DemoPreferenceStore.cs`) that keeps its rows in the
tab's `sessionStorage`, outside the `localStorage` cache, so that the `preferences` probe tests the
database path in a real browser. It is not a model of a production store: it has neither a
user nor a database, and its scope is fixed (`demo`). Without the parameter or an API address, the showcase registers no
store.

## Keys used by the package

| Key | Content |
|---|---|
| `omni.appearance` (`LyraAppearanceState.PreferenceKey`) | The appearance held by `LyraAppearanceState`, see [foundation-components.md](foundation-components.md), "Appearance carried by the package". Its cache entry also carries, in this browser only, the boot copy (`Boot`, see "Boot copy"). |
| `omni.grid.<StateKey>` | The state of a grid with `StateKey` (filters, sorts, page size, groupings, widths, order, visibility and frozen columns), see [data-components.md](data-components.md), "Saving the state". |
| `omni.grid.route:<chemin>#id:<Id>`, `omni.grid.route:<chemin>#cols:<signature>` | The same state for a grid without `StateKey`, when the application enables `LyraPreferencesOptions.PersistGridState` (or the grid `PersistState`): page path without query, integer and GUID segments replaced with `*`, then the `Id` of the grid, otherwise a signature of its declared columns; `omni.grid.route:~<hachage>` beyond 200 characters. See [data-components.md](data-components.md), "Every grid without `StateKey`: deduced key". |

## Limits

- No conflict detection between two simultaneous modifications (owner's decision of
  2026-10-11): the most recent value, by its date, wins entirely, even if the two workstations
  had changed different settings of the same key (the appearance is a single preference). The dates
  are those of the workstations that write (the server in Blazor Server, the browser in WebAssembly): a
  clock running far ahead can make an older value win.
- The cache follows the database at the pace of `SyncInterval`, on return to the tab (at most once per
  `MinSyncGap`) and at the first read of each key (not limited), or right away on `SyncAsync()`: a
  change made on another workstation does not arrive instantly.
- The package bounds neither the number nor the size of preferences, and does not purge tombstones:
  it is up to the application database to decide.

## Migration to 1.8.0

This migration concerns a host that comes from a version earlier than `1.8.0` of the package under its former name
([versioning.md](versioning.md)).

### Grid state: `ILyraDataGridStateStore` removed

`ILyraDataGridStateStore`, `LyraLocalStorageDataGridStateStore` and the
`LyraDataGrid.StateStore` parameter are removed. `StateKey` is enough: the state goes through `LyraPreferences`, under the
key `omni.grid.<StateKey>`, in the database if the application registers an `ILyraPreferenceStore`, in the
browser otherwise.

- Remove `StateStore="…"` from the markup: an unknown parameter no longer compiles (`OE0001`).
- The former default store (`LyraLocalStorageDataGridStateStore`) is taken over automatically: a
  grid that does not find its preference but finds in `localStorage`, under the `StateKey` alone, an
  entry of that store (an object carrying `Filters`, `Sorts` and `ColumnWidths`) takes it over once as a
  preference, then removes the entry. Any other value stored under this key belongs to
  the application and is not touched. This takeover happens only without a database (`local` scope): the bare key
  is common to all users of the browser, and with an `ILyraPreferenceStore` it could
  carry the grid of another user, which the takeover would write into the database of whoever comes first. With a
  database, the entry is left in place; an application that wants to take it over does it itself, for
  the user it knows to be the owner of this browser. Storage refused by the browser (private
  mode, disabled storage) takes nothing over and does not prevent the grid from being displayed.
- Restored visibility is bounded to what the reader can undo: without `AllowColumnHide`, or for
  a `Hideable="false"` column, the declared visibility wins over the saved state (which is kept
  and counts again as soon as the host allows hiding), and a state that would hide all the columns keeps the
  first column declared visible in displayed order.
- An `ILyraDataGridStateStore` of the application's own is not taken over automatically. Its data is
  copied on the application side into its `ILyraPreferenceStore`, under the key `omni.grid.<StateKey>`: the
  JSON string that the grid entrusted to `SaveAsync` becomes the `Value` as it is (without a version
  number, it reads back as version 1, without loss: order and visibility stay as declared),
  with the date of the copy.

### Appearance: `LyraAppearanceState` replaces the application's appearance state

An application that held its own appearance service (cookie or `localStorage`) and bound it to the
components can remove it:

1. Unbind the appearance parameters so that the components follow `LyraAppearanceState`:
   `LyraThemeScope` without `Appearance`, `Density`, `Preset`, `Palette`, `Font`, `Backdrop`, `BackdropMotion`;
   `LyraAppearanceWindow` and `LyraAppearanceSettings` without any of the eighteen appearance parameters
   (the nine values and their `…Changed`), the host keeping only the opening; `LyraAppMenu` without
   `Appearance`, `AppearanceChanged` or `Preset`. The choice is made at the first render, component by
   component, and applies to all its parameters: a component that writes a single one is controlled by
   the host for all of them.
2. Remove the code that set the text and control sizes on the document root: a
   `LyraThemeScope` that follows the state sets `data-oe-text-size` and `data-oe-control-size` itself.
3. Take over, if wished, the values of the old storage: as long as
   `LyraPreferences.GetAsync<JsonElement?>(LyraAppearanceState.PreferenceKey)` returns `null`, the application
   writes the old values through the `Set…Async` methods of `LyraAppearanceState`, then erases its
   old cookie or its entry. The package does not read the old storage of an application.

A component whose parameters the host binds explicitly keeps working exactly as
before: it neither reads nor writes the state. `LyraAppMenu.AppearanceChanged` is no longer `[EditorRequired]`:
omitting it no longer produces a warning, and without `Appearance` or `Preset` the menu follows the state.

### `LyraThemeScope` without an appearance parameter: it now follows the saved state

This is a behaviour break. A `LyraThemeScope` placed without any of its six appearance
parameters (`Appearance`, `Density`, `Preset`, `Palette`, `Font`, `BackdropMotion`) used to draw
the defaults; it now follows `LyraAppearanceState`: it takes the saved appearance, sets the text
and control sizes on the document root, and renders nothing, content included, until the
preference is read. Without a database, the prerender reads nothing and renders the defaults at once, then the
interactive render reads the browser cache before drawing the scope; with a database, the prerender waits
for its response (see "Prerender").

To keep the old behaviour, bind any appearance parameter, even to its default
value (`<LyraThemeScope Appearance="LyraAppearance.System">`): the scope is then controlled by the host,
renders its content from the first render and neither reads nor writes the state.

### Content width

The "Largeur du contenu" setting of the appearance window acts on the outermost `LyraMain` (the one
that is not nested in another): "Full width" draws it in `LyraLayoutWidth.FullWidth`,
"Centred" keeps its `ContentWidth`, the host's column. As the default of `ContentWidth` is `FullWidth`, an
application that wants "Centred" to really center sets `ContentWidth="LyraLayoutWidth.Wide"` (90 rem)
or `ContentWidth="LyraLayoutWidth.Content"` (72 rem) on its main element. An application that
applied `FullWidthChanged` to its `LyraMain` itself can remove that wiring.
