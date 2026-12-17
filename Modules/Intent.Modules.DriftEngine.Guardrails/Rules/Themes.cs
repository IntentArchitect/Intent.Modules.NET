namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>
    /// The Themes the Drift tab groups the guardrails' rule types under (<c>IPolicyRule.Theme</c>), each a question a reviewer
    /// asks of the code, in the order the tab shows them (<see cref="Order"/>).
    /// </summary>
    public static class Themes
    {
        /// <summary>What may depend on what.</summary>
        public const string Boundaries = "Boundaries";

        /// <summary>Code matches the model.</summary>
        public const string ModelFidelity = "Model fidelity";

        /// <summary>What callers rely on.</summary>
        public const string ContractsAndSecurity = "Contracts and security";

        /// <summary>What comes in from outside.</summary>
        public const string DependenciesAndBuild = "Dependencies and build";

        /// <summary>Habits that hide problems.</summary>
        public const string CodeHygiene = "Code hygiene";

        /// <summary>The order the Drift tab shows them in, first to last.</summary>
        public static readonly string[] Order = [Boundaries, ModelFidelity, ContractsAndSecurity, DependenciesAndBuild, CodeHygiene];
    }
}
