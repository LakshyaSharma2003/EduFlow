# TimetableSchedulingService — Auth Model Note

This service diverges from the rest of EduFlow in one respect: its cross-service
HTTP clients (`IdentityClient`, `CourseClient`) use **X-API-Key authentication
for every outbound call**, not the JWT pass-through pattern used by M2, M3, M4,
M6, M8, and M9.

This file documents that choice so future contributors aren't surprised.

## Current state

`TimetableSchedulingService/Program.cs` registers its HttpClients **without**
`JwtForwardingHandler`:

```csharp
builder.Services.AddHttpClient<IIdentityClient, IdentityClient>("IdentityService", c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ServiceUrls:IdentityService"]!);
    c.Timeout = TimeSpan.FromSeconds(10);
});
// no .AddHttpMessageHandler<JwtForwardingHandler>() — by design
```

Each call site builds the request manually and attaches `X-API-Key`:

```csharp
var request = new HttpRequestMessage(HttpMethod.Get, "...");
request.Headers.Add("X-API-Key", ApiKey);
```

Compare this with `AttendanceTracking/Program.cs`, which does attach
`JwtForwardingHandler` and lets `HttpClient` carry the caller's JWT downstream
automatically.

## Why this is acceptable

In EduFlow's auth-pattern decision tree (`CONTRIBUTING.md` §5), X-API-Key is
the documented choice when:

- The caller has no user JWT to forward (background jobs, scheduled tasks)
- The check is a "does this ID exist and is it active" lookup, not a permission
  check that needs the user's identity

For the Timetable service, both of these arguably apply:

- Timetable generation and conflict-detection flows may be triggered without an
  inbound user JWT (e.g. scheduled regeneration after a course change)
- The calls themselves are existence/role checks against M1
  (`/internal/verify/{userId}?role=Faculty`) and M5
  (`/internal/verify/{courseId}`), which are exactly the endpoints X-API-Key is
  designed for

So the current state is internally consistent. It's just inconsistent with the
rest of the solution, which defaults to JWT pass-through for ergonomic reasons
even when X-API-Key would work.

## What would justify changing this

Retrofit `JwtForwardingHandler` onto Timetable's clients if:

- Timetable starts performing operations where downstream services need to
  audit the *user* who triggered the call, not just "Timetable did it"
- The X-API-Key shared secret becomes unmanageable across more services
- An audit / compliance requirement demands per-user attribution for cross-service
  calls

None of these apply in the current MVP scope.

## What this is NOT

This is not a recommendation to copy the X-API-Key-only pattern when adding new
services. New services should default to JWT pass-through per
`CONTRIBUTING.md` §5, and reach for X-API-Key only on a per-call basis where
the decision tree calls for it.

## Original author note

The original Timetable module was developed by a different contributor and
merged via PR (commit `a385075`). The reasoning above is a reconstruction by
later contributors based on reading the code, not direct confirmation from the
original author. If you have access to the original author and want to change
Timetable's auth model, ask them first.
