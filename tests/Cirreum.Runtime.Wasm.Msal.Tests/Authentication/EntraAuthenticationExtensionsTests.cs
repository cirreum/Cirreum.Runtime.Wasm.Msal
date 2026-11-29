namespace Cirreum.Runtime.Tests.Authentication;

using AwesomeAssertions;
using Cirreum.Authorization;
using Cirreum.Runtime.Authentication;
using Cirreum.Runtime.Authentication.Builders;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Authentication.WebAssembly.Msal.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

public class EntraAuthenticationExtensionsTests {

	private static string? CacheLocation(IServiceCollection services) {
		using var provider = services.BuildServiceProvider();
		return provider
			.GetRequiredService<IOptions<RemoteAuthenticationOptions<MsalProviderOptions>>>()
			.Value.ProviderOptions.Cache.CacheLocation;
	}

	private static SessionOptions RegisteredSessionOptions(IServiceCollection services)
		=> (SessionOptions)services.Last(d => d.ServiceType == typeof(SessionOptions)).ImplementationInstance!;

	[Fact]
	public void WithSignInScope_Browser_HoldsTheSignInInLocalStorage() {
		var services = new ServiceCollection();

		new EntraAuthenticationBuilder(services).WithSignInScope(SessionScope.Browser);

		CacheLocation(services).Should().Be("localStorage");
	}

	[Fact]
	public void WithSignInScope_Tab_HoldsTheSignInInSessionStorage() {
		var services = new ServiceCollection();

		new EntraAuthenticationBuilder(services).WithSignInScope(SessionScope.Tab);

		CacheLocation(services).Should().Be("sessionStorage");
	}

	[Fact]
	public void WithSignInScope_CalledTwice_KeepsTheLast() {
		var services = new ServiceCollection();

		new EntraAuthenticationBuilder(services)
			.WithSignInScope(SessionScope.Browser)
			.WithSignInScope(SessionScope.Tab);

		CacheLocation(services).Should().Be("sessionStorage");
		services.Count(d => d.ServiceType == typeof(EntraSignInScope)).Should().Be(1);
	}

	[Fact]
	public void WithSignInScope_OnExternalBuilder_HoldsTheSignInInLocalStorage() {
		var services = new ServiceCollection();
		var builder = new EntraExternalBuilder(new EntraAuthenticationBuilder(services));

		var returned = builder.WithSignInScope(SessionScope.Browser);

		returned.Should().BeSameAs(builder);
		CacheLocation(services).Should().Be("localStorage");
	}

	[Fact]
	public void WithSignInScope_UndefinedScope_Throws() {
		var builder = new EntraAuthenticationBuilder(new ServiceCollection());

		var act = () => builder.WithSignInScope((SessionScope)42);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void AddSessionMonitoring_AfterBrowserSignIn_SharesTheSession() {
		var services = new ServiceCollection();

		new EntraAuthenticationBuilder(services)
			.WithSignInScope(SessionScope.Browser)
			.AddSessionMonitoring();

		RegisteredSessionOptions(services).Scope.Should().Be(SessionScope.Browser);
	}

	[Fact]
	public void AddSessionMonitoring_AfterBrowserSignIn_KeepsTheOtherSettings() {
		var services = new ServiceCollection();

		new EntraAuthenticationBuilder(services)
			.WithSignInScope(SessionScope.Browser)
			.AddSessionMonitoring(o => o.LogoutUrl = "bye");

		var options = RegisteredSessionOptions(services);
		options.Scope.Should().Be(SessionScope.Browser);
		options.LogoutUrl.Should().Be("bye");
	}

	[Fact]
	public void AddSessionMonitoring_AfterBrowserSignIn_RejectsATabSession() {
		var builder = new EntraAuthenticationBuilder(new ServiceCollection())
			.WithSignInScope(SessionScope.Browser);

		var act = () => builder.AddSessionMonitoring(o => o.Scope = SessionScope.Tab);

		act.Should().Throw<ArgumentException>().WithMessage("*sign-in scope is Browser*");
	}

	[Fact]
	public void AddSessionMonitoring_OnExternalBuilderAfterBrowserSignIn_SharesTheSession() {
		var services = new ServiceCollection();

		new EntraExternalBuilder(new EntraAuthenticationBuilder(services))
			.WithSignInScope(SessionScope.Browser)
			.AddSessionMonitoring();

		RegisteredSessionOptions(services).Scope.Should().Be(SessionScope.Browser);
	}

	[Fact]
	public void AddSessionMonitoring_WithoutSignInScope_LeavesTheSessionPerTab() {
		var services = new ServiceCollection();

		new EntraAuthenticationBuilder(services).AddSessionMonitoring();

		RegisteredSessionOptions(services).Scope.Should().Be(SessionScope.Tab);
	}

	[Fact]
	public void AddSessionMonitoring_AfterTabSignIn_AcceptsASharedSession() {
		var services = new ServiceCollection();

		new EntraAuthenticationBuilder(services)
			.WithSignInScope(SessionScope.Tab)
			.AddSessionMonitoring(o => o.Scope = SessionScope.Browser);

		RegisteredSessionOptions(services).Scope.Should().Be(SessionScope.Browser);
	}

	[Fact]
	public void WithSignInScope_BrowserAfterATabSession_Throws() {
		var builder = new EntraAuthenticationBuilder(new ServiceCollection())
			.AddSessionMonitoring();

		var act = () => builder.WithSignInScope(SessionScope.Browser);

		act.Should().Throw<InvalidOperationException>().WithMessage("*before AddSessionMonitoring*");
	}

	[Fact]
	public void WithSignInScope_BrowserAfterASharedSession_IsAccepted() {
		var services = new ServiceCollection();

		new EntraAuthenticationBuilder(services)
			.AddSessionMonitoring(o => o.Scope = SessionScope.Browser)
			.WithSignInScope(SessionScope.Browser);

		CacheLocation(services).Should().Be("localStorage");
	}

}
