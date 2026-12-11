// Hand-written: stands in for an interface that already exists in code (another assembly, a shared library).
// The model marks IHasTenant with the "C#" stereotype, so Intent.Types.Net does not generate it; its
// implementers only get ": IHasTenant" and a using for the stereotype's Namespace.
namespace InterfaceModeling.Tests.Shared
{
    public interface IHasTenant
    {
        string TenantId { get; }

        // Also declared by INamed: Customer implements both and keeps one Name (the sync shares one copy).
        string Name { get; }
    }
}
