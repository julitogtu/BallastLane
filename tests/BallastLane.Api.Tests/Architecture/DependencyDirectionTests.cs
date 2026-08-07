using System.Reflection;
using BallastLane.Application.Common.Interfaces;
using BallastLane.Domain.Common;
using BallastLane.Infrastructure.Persistence;

namespace BallastLane.Api.Tests.Architecture;

public class DependencyDirectionTests
{
    private static readonly Assembly DomainAssembly = typeof(Entity).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(IAppDbContext).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(AppDbContext).Assembly;
    private static readonly Assembly ApiAssembly = typeof(Program).Assembly;

    [Fact]
    public void Domain_HasNoOutboundProjectReferences()
    {
        AssertNoReferenceToAssemblyName(DomainAssembly, "BallastLane.Application");
        AssertNoReferenceToAssemblyName(DomainAssembly, "BallastLane.Infrastructure");
        AssertNoReferenceToAssemblyName(DomainAssembly, "BallastLane.Api");
    }

    [Fact]
    public void Domain_DoesNotReference_EntityFrameworkCoreOrAspNetCore()
    {
        AssertNoReferenceToAssemblyPrefix(DomainAssembly, "Microsoft.EntityFrameworkCore");
        AssertNoReferenceToAssemblyPrefix(DomainAssembly, "Microsoft.AspNetCore");
    }

    [Fact]
    public void Application_DoesNotReference_InfrastructureOrApi()
    {
        AssertNoReferenceToAssemblyName(ApplicationAssembly, "BallastLane.Infrastructure");
        AssertNoReferenceToAssemblyName(ApplicationAssembly, "BallastLane.Api");
    }

    [Fact]
    public void Application_DoesNotReference_AspNetCore()
    {
        AssertNoReferenceToAssemblyPrefix(ApplicationAssembly, "Microsoft.AspNetCore");
    }

    [Fact]
    public void Infrastructure_DoesNotReference_Api()
    {
        AssertNoReferenceToAssemblyName(InfrastructureAssembly, "BallastLane.Api");
    }

    [Fact]
    public void Application_References_Domain()
    {
        Assert.Contains(ApplicationAssembly.GetReferencedAssemblies(), a => a.Name == "BallastLane.Domain");
    }

    [Fact]
    public void Infrastructure_References_ApplicationAndDomain()
    {
        var referenced = InfrastructureAssembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();

        Assert.Contains("BallastLane.Application", referenced);
        Assert.Contains("BallastLane.Domain", referenced);
    }

    [Fact]
    public void Api_References_AllLowerLayers()
    {
        var referenced = ApiAssembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();

        Assert.Contains("BallastLane.Domain", referenced);
        Assert.Contains("BallastLane.Application", referenced);
        Assert.Contains("BallastLane.Infrastructure", referenced);
    }

    private static void AssertNoReferenceToAssemblyName(Assembly assembly, string forbiddenAssemblyName)
    {
        var violating = assembly.GetReferencedAssemblies()
            .Where(a => a.Name == forbiddenAssemblyName)
            .Select(a => a.Name)
            .ToArray();

        Assert.True(
            violating.Length == 0,
            $"{assembly.GetName().Name} must not reference '{forbiddenAssemblyName}', which violates the Clean Architecture dependency direction.");
    }

    private static void AssertNoReferenceToAssemblyPrefix(Assembly assembly, string forbiddenPrefix)
    {
        var violating = assembly.GetReferencedAssemblies()
            .Where(a => a.Name is not null && a.Name.StartsWith(forbiddenPrefix, StringComparison.Ordinal))
            .Select(a => a.Name)
            .ToArray();

        Assert.True(
            violating.Length == 0,
            $"{assembly.GetName().Name} must not reference assemblies starting with '{forbiddenPrefix}', but found: {string.Join(", ", violating)}");
    }
}
