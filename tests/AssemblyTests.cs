using System.Reflection;
using System.Runtime.Versioning;
using Xunit;

namespace Icod.Expressions.Pcre.Tests;

public sealed class AssemblyTests {
	[Fact]
	public void LibraryLoadsOnNetEight() {
		var library = Assembly.Load("Icod.Expressions.Pcre");
		var framework = library.GetCustomAttribute<TargetFrameworkAttribute>();

		Assert.NotNull(framework);
		Assert.Equal(".NETCoreApp,Version=v8.0", framework.FrameworkName);
	}
}
