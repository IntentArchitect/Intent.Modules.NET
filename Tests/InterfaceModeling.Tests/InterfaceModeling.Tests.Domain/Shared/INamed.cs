using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.Types.Net.DomainInterface", Version = "1.0")]

namespace InterfaceModeling.Tests.Domain.Shared
{
    public interface INamed
    {
        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        string DisplayLabel
        {
            get { return Name.Trim(); }
        }
        string Name { get; }
    }
}