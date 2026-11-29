namespace Cirreum.Runtime.Authentication;

using Cirreum.Authorization;
using Cirreum.Graph.Provider;
using Cirreum.Presence;
using Cirreum.Runtime;
using Cirreum.Runtime.Authentication.Builders;
using Cirreum.Runtime.Authentication.Providers;
using Cirreum.Security;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Authentication.WebAssembly.Msal.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// Extension methods for configuring additional authentication related services in a Blazor WebAssembly application.
/// </summary>
public static class EntraAuthenticationExtensions {

	//
	// Claims Extender
	//

	/// <summary>
	/// Adds a claims extender to the authentication services for workforce tenants.
	/// </summary>
	/// <typeparam name="TClaimsExtender">The type of the claims extender to add. Must implement
	/// <see cref="IClaimsExtender"/>.</typeparam>
	/// <param name="builder">The authentication services builder.</param>
	/// <returns>The same <see cref="IEntraAuthenticationBuilder"/> instance for method chaining.</returns>
	/// <remarks>
	/// Claims extenders allow for customization of user claims after authentication, enabling additional
	/// claim transformations before user profile enrichment occurs.
	/// </remarks>
	public static IEntraAuthenticationBuilder AddClaimsExtender<TClaimsExtender>(
		this IEntraAuthenticationBuilder builder)
		where TClaimsExtender : class, IClaimsExtender {
		builder.Services.AddScoped<IClaimsExtender, TClaimsExtender>();
		return builder;
	}

	/// <summary>
	/// Adds a claims extender to the authentication services for external tenants.
	/// </summary>
	/// <typeparam name="TClaimsExtender">The type of the claims extender to add. Must implement 
	/// <see cref="IClaimsExtender"/>.</typeparam>
	/// <param name="builder">The external authentication services builder.</param>
	/// <returns>The same <see cref="IEntraExternalBuilder"/> instance for method chaining.</returns>
	/// <remarks>
	/// Claims extenders allow for customization of user claims after authentication, enabling additional
	/// claim transformations before user profile enrichment occurs.
	/// </remarks>
	public static IEntraExternalBuilder AddClaimsExtender<TClaimsExtender>(
		this IEntraExternalBuilder builder)
		where TClaimsExtender : class, IClaimsExtender {
		builder.Builder.AddClaimsExtender<TClaimsExtender>();
		return builder;
	}


	//
	// GraphServices
	//

	/// <summary>
	/// Configures core Microsoft Graph services and authentication for workforce tenants.
	/// </summary>
	/// <param name="builder">The Graph service builder.</param>
	/// <returns>An <see cref="IGraphEnabledBuilder"/> configured with IGraphServiceClientProvider, profile enrichment, and presence capabilities.</returns>
	/// <remarks>
	/// This method configures:
	/// <para>IGraphServiceClientProvider with token-based authentication</para>
	/// <para>User profile enrichment services</para>
	/// <para>User presence tracking capabilities</para>
	/// </remarks>
	public static IGraphEnabledBuilder AddGraphServices(
		this IEntraAuthenticationBuilder builder) {

		builder.Services.AddHttpClient(DefaultGraphServiceClientProvider.HttpClientName, client => {
			client.BaseAddress = new Uri(DefaultGraphServiceClientProvider.GraphUrl);
		});

		builder.Services.AddScoped<IGraphServiceClientProvider, DefaultGraphServiceClientProvider>();

		return new GraphEnabledBuilder(
			builder.Services,
			builder,
			new UserPresenceBuilder(builder.Services));

	}

	/// <summary>
	/// Configures core Microsoft Graph services and authentication for external tenants.
	/// </summary>
	/// <param name="builder">The external Graph service builder.</param>
	/// <returns>An <see cref="IExternalGraphEnabledBuilder"/> for configuring external tenant Graph services.</returns>
	/// <remarks>
	/// This method configures Microsoft Graph services for external tenants with appropriate scopes and
	/// authentication mechanisms.
	/// </remarks>
	public static IExternalGraphEnabledBuilder AddGraphServices(
		this IEntraExternalBuilder builder) {
		return new ExternalGraphEnabledBuilder(builder.Builder.AddGraphServices());
	}



	//
	// Session Monitoring
	//

	/// <summary>
	/// Adds session monitoring services.
	/// </summary>
	/// <param name="builder">The <see cref="IEntraAuthenticationBuilder"/> to which session monitoring is added.</param>
	/// <param name="configure">An optional delegate to configure the <see cref="SessionOptions"/>. If not provided, default options will be used.</param>
	/// <returns>The <see cref="IEntraAuthenticationBuilder"/> instance, enabling further configuration of the authentication pipeline.</returns>
	/// <remarks>
	/// <para>
	/// This method registers the necessary services for monitoring session activity, including HTTP
	/// monitoring and session-specific configuration. By default, session monitoring is enabled, but the
	/// behavior can be customized using the <paramref name="configure"/> delegate. HTTP monitoring is only
	/// registered when <see cref="IdleLimitOptions.TrackApiCalls"/> is enabled to avoid unnecessary overhead.
	/// </para>
	/// <para>
	/// When the sign-in scope is <see cref="SessionScope.Browser"/>,
	/// <see cref="SessionOptions.Scope"/> defaults to <see cref="SessionScope.Browser"/>.
	/// </para>
	/// </remarks>
	/// <exception cref="ArgumentException">
	/// The sign-in scope is <see cref="SessionScope.Browser"/> and <paramref name="configure"/>
	/// sets <see cref="SessionOptions.Scope"/> to <see cref="SessionScope.Tab"/>.
	/// </exception>
	public static IEntraAuthenticationBuilder AddSessionMonitoring(
		this IEntraAuthenticationBuilder builder,
		Action<SessionOptions>? configure = null) {
		RegisterSessionMonitoring(builder.Services, configure);
		return builder;
	}

	/// <summary>
	/// Adds session monitoring services.
	/// </summary>
	/// <param name="builder">The <see cref="IEntraExternalBuilder"/> to which session monitoring is added.</param>
	/// <param name="configure">An optional delegate to configure the <see cref="SessionOptions"/>. If not provided, default options will be used.</param>
	/// <returns>The <see cref="IEntraExternalBuilder"/> instance, enabling further configuration of the authentication pipeline.</returns>
	/// <remarks>
	/// <para>
	/// This method registers the necessary services for monitoring session activity, including HTTP
	/// monitoring and session-specific configuration. By default, session monitoring is enabled, but the
	/// behavior can be customized using the <paramref name="configure"/> delegate. HTTP monitoring is only
	/// registered when <see cref="IdleLimitOptions.TrackApiCalls"/> is enabled to avoid unnecessary overhead.
	/// </para>
	/// <para>
	/// When the sign-in scope is <see cref="SessionScope.Browser"/>,
	/// <see cref="SessionOptions.Scope"/> defaults to <see cref="SessionScope.Browser"/>.
	/// </para>
	/// </remarks>
	/// <exception cref="ArgumentException">
	/// The sign-in scope is <see cref="SessionScope.Browser"/> and <paramref name="configure"/>
	/// sets <see cref="SessionOptions.Scope"/> to <see cref="SessionScope.Tab"/>.
	/// </exception>
	public static IEntraExternalBuilder AddSessionMonitoring(
		this IEntraExternalBuilder builder,
		Action<SessionOptions>? configure = null) {
		RegisterSessionMonitoring(builder.Services, configure);
		return builder;
	}

	private static void RegisterSessionMonitoring(IServiceCollection services, Action<SessionOptions>? configure) {

		if (FindInstance<EntraSignInScope>(services) is not { Scope: SessionScope.Browser }) {
			services.AddSessionMonitoring(configure);
			return;
		}

		// A sign-in shared by every tab is ended for every tab when one signs out, so the
		// session that leads to that sign-out is shared too.
		services.AddSessionMonitoring(options => {
			options.Scope = SessionScope.Browser;
			configure?.Invoke(options);
			if (options.Scope != SessionScope.Browser) {
				throw new ArgumentException(
					"The sign-in scope is Browser, so SessionOptions.Scope must be Browser",
					nameof(configure));
			}
		});

	}


	//
	// Sign-in Scope
	//

	/// <summary>
	/// Sets how far a sign-in reaches within the browser.
	/// </summary>
	/// <param name="builder">The <see cref="IEntraAuthenticationBuilder"/>.</param>
	/// <param name="scope">
	/// <see cref="SessionScope.Tab"/> to hold the sign-in in the tab's session storage;
	/// <see cref="SessionScope.Browser"/> to hold it in local storage, shared by every tab and
	/// window of the application. The default, when this method is not called, is
	/// <see cref="SessionScope.Tab"/>.
	/// </param>
	/// <returns>The same <see cref="IEntraAuthenticationBuilder"/> instance for method chaining.</returns>
	/// <remarks>
	/// Call before <c>AddSessionMonitoring</c>.
	/// </remarks>
	/// <exception cref="InvalidOperationException">
	/// <paramref name="scope"/> is <see cref="SessionScope.Browser"/> and session monitoring is
	/// already registered with a <see cref="SessionOptions.Scope"/> of <see cref="SessionScope.Tab"/>.
	/// </exception>
	public static IEntraAuthenticationBuilder WithSignInScope(
		this IEntraAuthenticationBuilder builder,
		SessionScope scope) {
		RegisterSignInScope(builder.Services, scope);
		return builder;
	}

	/// <summary>
	/// Sets how far a sign-in reaches within the browser.
	/// </summary>
	/// <param name="builder">The <see cref="IEntraExternalBuilder"/>.</param>
	/// <param name="scope">
	/// <see cref="SessionScope.Tab"/> to hold the sign-in in the tab's session storage;
	/// <see cref="SessionScope.Browser"/> to hold it in local storage, shared by every tab and
	/// window of the application. The default, when this method is not called, is
	/// <see cref="SessionScope.Tab"/>.
	/// </param>
	/// <returns>The same <see cref="IEntraExternalBuilder"/> instance for method chaining.</returns>
	/// <remarks>
	/// Call before <c>AddSessionMonitoring</c>.
	/// </remarks>
	/// <exception cref="InvalidOperationException">
	/// <paramref name="scope"/> is <see cref="SessionScope.Browser"/> and session monitoring is
	/// already registered with a <see cref="SessionOptions.Scope"/> of <see cref="SessionScope.Tab"/>.
	/// </exception>
	public static IEntraExternalBuilder WithSignInScope(
		this IEntraExternalBuilder builder,
		SessionScope scope) {
		RegisterSignInScope(builder.Services, scope);
		return builder;
	}

	private static void RegisterSignInScope(IServiceCollection services, SessionScope scope) {

		if (!Enum.IsDefined(scope)) {
			throw new ArgumentOutOfRangeException(nameof(scope));
		}

		if (scope == SessionScope.Browser
			&& FindInstance<SessionOptions>(services) is { Scope: SessionScope.Tab }) {
			throw new InvalidOperationException(
				"Session monitoring is already registered with a Scope of Tab. Call WithSignInScope before AddSessionMonitoring.");
		}

		services.Replace(ServiceDescriptor.Singleton(new EntraSignInScope(scope)));

		var cacheLocation = scope == SessionScope.Browser ? "localStorage" : "sessionStorage";
		services.Configure<RemoteAuthenticationOptions<MsalProviderOptions>>(options => {
			options.ProviderOptions.Cache.CacheLocation = cacheLocation;
		});

	}

	private static T? FindInstance<T>(IServiceCollection services) where T : class
		=> services.LastOrDefault(d => d.ServiceType == typeof(T))?.ImplementationInstance as T;


	//
	// Application User
	//

	/// <summary>
	/// Registers the app's application-user type; during initialization the framework
	/// fetches the caller's own application user from the server's bootstrap endpoint on
	/// <paramref name="serviceUri"/>. Replaces the removed
	/// <c>AddApplicationUserResolver</c> — apps no longer write a client-side resolver.
	/// </summary>
	/// <typeparam name="TUser">
	/// The app's <see cref="IApplicationUser"/> implementation — the type the server-side
	/// resolver returns.
	/// </typeparam>
	/// <param name="builder">The <see cref="IEntraAuthenticationBuilder"/> to add services to.</param>
	/// <param name="serviceUri">The base URI of the Cirreum server hosting the app's domain.</param>
	/// <returns>The <see cref="IEntraAuthenticationBuilder"/> so that additional calls can be chained.</returns>
	public static IEntraAuthenticationBuilder AddApplicationUser<TUser>(
		this IEntraAuthenticationBuilder builder,
		Uri serviceUri)
		where TUser : class, IApplicationUser {
		builder.Services.AddApplicationUser<TUser>(serviceUri);
		return builder;
	}

	/// <summary>
	/// Registers the app's application-user type; during initialization the framework
	/// fetches the caller's own application user from the server's bootstrap endpoint on
	/// <paramref name="serviceUri"/>. Replaces the removed
	/// <c>AddApplicationUserResolver</c> — apps no longer write a client-side resolver.
	/// </summary>
	/// <typeparam name="TUser">
	/// The app's <see cref="IApplicationUser"/> implementation — the type the server-side
	/// resolver returns.
	/// </typeparam>
	/// <param name="builder">The <see cref="IEntraExternalBuilder"/> to add services to.</param>
	/// <param name="serviceUri">The base URI of the Cirreum server hosting the app's domain.</param>
	/// <returns>The <see cref="IEntraExternalBuilder"/> so that additional calls can be chained.</returns>
	public static IEntraExternalBuilder AddApplicationUser<TUser>(
		this IEntraExternalBuilder builder,
		Uri serviceUri)
		where TUser : class, IApplicationUser {
		builder.Services.AddApplicationUser<TUser>(serviceUri);
		return builder;
	}

}