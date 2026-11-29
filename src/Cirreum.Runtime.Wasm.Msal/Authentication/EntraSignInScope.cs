namespace Cirreum.Runtime.Authentication;

using Cirreum.Authorization;

/// <summary>
/// The sign-in scope chosen at registration, held in the service collection so that later
/// registrations can read it.
/// </summary>
/// <param name="Scope">How far a sign-in reaches within the browser.</param>
internal sealed record EntraSignInScope(SessionScope Scope);
