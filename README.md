# SigninManager

A minimal ASP.NET Core Identity sample that proves one thing: **a copied authentication cookie still works after
`SignInManager.SignOutAsync`**, even after the app restarts.

## The result

| Request to `GET /me` | Result |
|---|---|
| No cookie | 401 |
| Cookie from `SignInAsync` | 200, user as JSON |
| Same cookie after `SignOutAsync` | **200, still authenticated** |
| Same cookie, copied from the console, after an app restart | **200, still authenticated** |
| Tampered cookie | 401 |

## Try it

You need the .NET 10 SDK (or newer, with the .NET 10 ASP.NET Core runtime) and PowerShell 7.

Start the app. It listens on `http://localhost:5080` in the Development environment:

```powershell
dotnet run
```

Then, in a second terminal, sign in, sign out and replay the old cookie:

```powershell
.\prove.ps1
```

To replay a cookie later, for example after restarting the app, copy it from the app's console. Take everything
between `Set-Cookie: ` and the first `;`:

```powershell
.\prove.ps1 -Cookie '.AspNetCore.Identity.Application=CfDJ8...'
```

## What's in it

| Endpoint | Does |
|---|---|
| `POST /signin` | Checks the password, then calls `SignInManager.SignInAsync` |
| `POST /signout` | Calls `SignInManager.SignOutAsync` |
| `GET /me` | Requires authentication, returns `HttpContext.User` as JSON |

- `/signin` and `/signout` log their `Set-Cookie` header to the console, **in development only**. The cookie is a
  credential: whoever has it is signed in.
- The user `demo` with password `Passw0rd!` is created at startup, in a SQLite file (`app.db`). Delete that file to
  start over.

## Why the old cookie still works

The cookie is self-contained: an encrypted and signed ticket that holds the user's claims. The server keeps no list of
active sessions. `SignOutAsync` only sends an empty, expired `Set-Cookie`, so the browser deletes *its* copy. Any other
copy stays valid until the ticket expires, which is 14 days by default (`CookieAuthenticationOptions.ExpireTimeSpan`).

It survives a restart because the Data Protection keys that decrypt the cookie are stored on disk, in the user profile,
and not only in memory.

## Really revoking the cookie on sign-out

This sample leaves both options out on purpose, and they have not been tested here.

- **Security stamp.** Call `userManager.UpdateSecurityStampAsync(user)` when signing out. This signs the user out on
  *all* devices. By default it can take up to 30 minutes to take effect, because that is how often the stamp in the
  cookie is checked (`SecurityStampValidatorOptions.ValidationInterval`).
- **Server-side sessions.** Set an `ITicketStore` as the cookie's `SessionStore`. The cookie then only holds a key, and
  signing out removes that one session immediately.
