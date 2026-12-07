using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Xml.Linq;
using Intent.Common.DriftEngine.Api;
using Intent.IArchitect.Agent.Persistence.Model.Common;
using Intent.Modules.Common.DriftEngine.Migrations;
using Intent.Persistence.V2;
using NSubstitute;
using Shouldly;
using Xunit;
using static Intent.Modules.Common.DriftEngine.Tests.Harness.PersistenceFakes;
using FolderModel = Intent.Modules.Common.Types.Api.FolderModel;
using Ids = Intent.Modules.Common.DriftEngine.Migrations.DriftCheckConversion;

namespace Intent.Modules.Common.DriftEngine.Tests.Engine;

/// <summary>
/// 2.0.0-pre.0's Version Migration: a Root Folder's Drift Check becomes rule elements placed on the projects and folders its
/// Globs name, turning on the same rules over the same files, with each exception under the rule whose code it names. It works
/// through Intent.Persistence.SDK's V2 interfaces, here in-memory stand-ins.
/// </summary>
public class DriftCheckConversionTests : IDisposable
{
    private const string OrderingGlob = "src/Ordering.Domain/**\n!src/Ordering.Domain/Events/**\nsrc/Ordering.Infrastructure/**\nsrc/Ordering.API/Application/Queries/**";

    private readonly string _code = Path.Combine(Path.GetTempPath(), "driftcheck-" + Guid.NewGuid().ToString("N"));

    public DriftCheckConversionTests()
    {
        Write("src/Ordering.Domain/SeedWork/ValueObject.cs", "namespace Ordering.Domain.SeedWork; public abstract class ValueObject { }");
        Write("src/Ordering.Domain/SeedWork/Entity.cs", "namespace Ordering.Domain.SeedWork; public abstract class Entity { public void AddDomainEvent() { } }");
        Write("src/Ordering.Infrastructure/OrderingContext.cs", "namespace Ordering.Infrastructure; public class OrderingContext { }");
    }

    public void Dispose()
    {
        if (Directory.Exists(_code))
        {
            Directory.Delete(_code, recursive: true);
        }
    }

    [Fact]
    public void Its_choices_are_the_engines()
    {
        // The engine's own rules by their choice; an index, an endpoint and a region joined Members.
        Ids.WhatChoices.Where(x => DriftEngine.WhatChoices.ContainsKey(x.Rule)).ToDictionary(x => x.Rule, x => x.Choice).ShouldBe(DriftEngine.WhatChoices);
        Ids.WhatChoices.Where(x => !DriftEngine.WhatChoices.ContainsKey(x.Rule)).Select(x => (x.Rule, x.Choice))
            .ShouldBe([("optin/unmodelled.index", "Members"), ("optin/unmodelled.endpoint", "Members"), ("optin/unmodelled.region", "Members")]);
    }

    [Fact]
    public void Its_ids_are_the_engines_own()
    {
        Ids.MustBeModelled.TypeId.ShouldBe(MustBeModelledModel.SpecializationTypeId);
        Ids.RuleException.TypeId.ShouldBe(RuleExceptionModel.SpecializationTypeId);

        var stereotypes = Directory.GetFiles(Path.Combine(ModulesFolder(), "intent", "Intent.Modules.Common.DriftEngine", "Intent.Metadata", "Module Builder", "Intent.Common.DriftEngine", "Stereotypes"), "*.xml")
            .Select(x => XDocument.Load(x).Root!)
            .ToDictionary(x => x.Element("name")!.Value, x => x);

        void Check(string name, string definitionId, params (string Property, string Id)[] properties)
        {
            stereotypes[name].Attribute("id")!.Value.ShouldBe(definitionId, name);
            var actual = stereotypes[name].Descendants("property").ToDictionary(x => x.Element("name")!.Value, x => x.Attribute("id")!.Value);
            foreach (var (property, id) in properties)
            {
                actual[property].ShouldBe(id, $"{name}.{property}");
            }
        }

        Check(Ids.MustBeModelled.Name, Ids.MustBeModelled.DefinitionId, ("What", Ids.MustBeModelled.What), ("Filter", Ids.MustBeModelled.Filter),
            ("Reason", Ids.MustBeModelled.Reason));
        stereotypes[Ids.MustBeModelled.Name].Descendants("property").Select(x => x.Element("name")!.Value).ShouldBe(["What", "Filter", "Reason"]);
        Check(Ids.RuleException.Name, Ids.RuleException.DefinitionId, ("Match", Ids.RuleException.Match), ("Reason", Ids.RuleException.Reason));
        Check(Ids.DriftScope.Name, Ids.DriftScope.DefinitionId, ("Entries", Ids.DriftScope.Entries));
        Check(Ids.DriftScope.EntryName, Ids.DriftScope.Entry, ("Glob", Ids.DriftScope.EntryGlob), ("Types", Ids.DriftScope.EntryTypes),
            ("Scope", Ids.DriftScope.EntryScope), ("Reason", Ids.DriftScope.EntryReason));

        // The Drift Check is gone from the metadata, so only the conversion knows its ids.
        stereotypes.Keys.ShouldNotContain("Drift Check");
    }

    [Fact]
    public void Each_path_puts_the_rule_on_the_project_or_folder_it_names()
    {
        // A row per rule, all over the same Glob, as an adoption writes them: one rule per element, choosing them all.
        var (package, projects) = Ordering(DriftCheck(optIn:
        [
            OptIn("optin/unmodelled.type", OrderingGlob), OptIn("optin/unmodelled.member", OrderingGlob),
            OptIn("optin/unmodelled.index", OrderingGlob), OptIn("optin/unmodelled.value", OrderingGlob)
        ]));
        var log = new List<string>();

        Ids.Convert(package, _code, log).ShouldBeTrue();

        package.Stereotypes.ShouldNotContain(x => x.DefinitionId == Ids.DriftCheck.DefinitionId);
        Rules(Under(package, null)).ShouldBeEmpty();

        var domain = Rules(Under(package, projects["Ordering.Domain"])).ShouldHaveSingleItem();
        domain.Name.ShouldBe("Must Be Modelled");
        // A place holds its rules in one Guardrails element.
        var group = package.Classes.Single(x => x.Id == domain.ParentFolderId);
        group.SpecializationTypeId.ShouldBe(GuardrailsModel.SpecializationTypeId);
        group.Name.ShouldBe("Guardrails");
        group.ParentFolderId.ShouldBe(projects["Ordering.Domain"].Id);
        // Indexes are Members.
        What(domain).ShouldBe(["Types", "Members", "Values"]);

        // A folder left out is a `!` line in the Filter of the rule above it: no rule of its own, and no folder added for it.
        Value(domain, Ids.MustBeModelled.Filter).ShouldBe("**\n!Events/**");
        Under(package, projects["Ordering.Domain"]).ShouldHaveSingleItem();

        Rules(Under(package, projects["Ordering.Infrastructure"])).ShouldHaveSingleItem().Name.ShouldBe("Must Be Modelled");

        // Only the folders the model lacks are added on the way: a project is found under its solution folder.
        var application = Child(package, projects["Ordering.API"], "Application");
        application.SpecializationTypeId.ShouldBe(FolderModel.SpecializationTypeId);
        var queries = Child(package, application, "Queries");
        Rules(Under(package, queries)).ShouldHaveSingleItem().Name.ShouldBe("Must Be Modelled");
        Rules(Under(package, projects["Ordering.API"])).ShouldBeEmpty();
        log.Where(x => x.StartsWith("Added the Folder ")).ShouldBe(
        [
            "Added the Folder src/Ordering.API/Application to the Codebase Structure, to place a rule on it.",
            "Added the Folder src/Ordering.API/Application/Queries to the Codebase Structure, to place a rule on it."
        ]);

        // As Intent Architect files them: each a package element of its own under its parent's id, none nested in a parent.
        package.Classes.ShouldAllBe(x => !x.ChildElements.Any());
    }

    [Fact]
    public void An_exception_goes_under_the_rule_whose_folder_declares_what_it_names()
    {
        var (package, projects) = Ordering(DriftCheck(
            optIn: [OptIn("optin/unmodelled.type", OrderingGlob), OptIn("optin/unmodelled.member", OrderingGlob)],
            exceptions:
            [
                Exception("optin/unmodelled.type", "ValueObject", "SeedWork base"),
                Exception("optin/unmodelled.member", "Entity.AddDomainEvent", "Domain events: modelled in the Integration layer"),
                Exception("optin/unmodelled.type", "Ghost", "Nothing declares it")
            ]));

        Ids.Convert(package, _code, new List<string>());

        var domain = Rules(Under(package, projects["Ordering.Domain"])).Single();
        Under(package, domain).Select(x => Value(x, Ids.RuleException.Match)).ShouldBe(["ValueObject", "Entity.AddDomainEvent", "Ghost"]);
        Value(Under(package, domain).First(), Ids.RuleException.Reason).ShouldBe("SeedWork base");

        // A name no code a rule holds declares goes under every rule of its kind.
        Under(package, Rules(Under(package, projects["Ordering.Infrastructure"])).Single()).Select(x => Value(x, Ids.RuleException.Match)).ShouldBe(["Ghost"]);
        var queries = Child(package, Child(package, projects["Ordering.API"], "Application"), "Queries");
        Under(package, Rules(Under(package, queries)).Single()).Select(x => Value(x, Ids.RuleException.Match)).ShouldBe(["Ghost"]);
    }

    [Fact]
    public void An_exception_goes_under_the_rule_on_its_folder_whose_Filter_takes_its_file()
    {
        // Catalog's shape: the Domain rows name some files of a folder, the Services rows take the whole folder, so the folder
        // has two rules. An exception for a type in another file of it applies only under the rule that takes that file.
        Write("src/Ordering.API/Model/CatalogItem.cs", "namespace Catalog.API.Model; public class CatalogItem { }");
        Write("src/Ordering.API/Model/CatalogServices.cs", "namespace Catalog.API.Model; public class CatalogServices { }");
        var (package, projects) = Ordering(DriftCheck(
            optIn:
            [
                OptIn("optin/unmodelled.type", "src/Ordering.API/Model/CatalogItem.cs"),
                OptIn("optin/unmodelled.index", "src/Ordering.API/Model/CatalogItem.cs"),
                OptIn("optin/unmodelled.type", "src/Ordering.API/Model/**"),
                OptIn("optin/unmodelled.endpoint", "src/Ordering.API/Model/**")
            ],
            exceptions: [Exception("optin/unmodelled.type", "CatalogServices", "[AsParameters] holder of injected services")]));

        Ids.Convert(package, _code, new List<string>());

        var model = Child(package, projects["Ordering.API"], "Model");
        var rules = Rules(Under(package, model));
        rules.Select(x => Value(x, Ids.MustBeModelled.Filter)).ShouldBe(["CatalogItem.cs", null]);
        Under(package, rules[0]).ShouldBeEmpty();
        Under(package, rules[1]).Select(x => Value(x, Ids.RuleException.Match)).ShouldBe(["CatalogServices"]);
    }

    [Fact]
    public void What_follows_the_path_is_the_Filter_and_a_line_with_no_path_stays_on_the_Root_Folder()
    {
        var (package, projects) = Ordering(DriftCheck(optIn: [OptIn("optin/unmodelled.type", "src/Ordering.API/**/*Controller.cs\n**/*.razor")]));

        Ids.Convert(package, _code, new List<string>());

        Value(Rules(Under(package, projects["Ordering.API"])).Single(), Ids.MustBeModelled.Filter).ShouldBe("**/*Controller.cs");
        var root = Rules(Under(package, null)).Single();
        root.Name.ShouldBe("Must Be Modelled");
        Value(root, Ids.MustBeModelled.Filter).ShouldBe("**/*.razor");
    }

    [Fact]
    public void A_row_with_no_Glob_is_a_rule_on_the_Root_Folder()
    {
        var (package, _) = Ordering(DriftCheck(optIn: [OptIn("optin/unmodelled.file", null)]));

        Ids.Convert(package, _code, new List<string>());

        var root = Rules(Under(package, null)).ShouldHaveSingleItem();
        What(root).ShouldBe(["Files"]);
        Value(root, Ids.MustBeModelled.Filter).ShouldBeNull();
    }

    [Fact]
    public void A_pattern_left_out_below_a_rule_is_a_Filter_line()
    {
        var (package, projects) = Ordering(DriftCheck(optIn: [OptIn("optin/unmodelled.type", "src/Ordering.Domain/**\n!src/Ordering.Domain/**/*.g.cs")]));

        Ids.Convert(package, _code, new List<string>());

        Value(Rules(Under(package, projects["Ordering.Domain"])).Single(), Ids.MustBeModelled.Filter).ShouldBe("**\n!**/*.g.cs");
    }

    [Fact]
    public void An_unread_exception_becomes_a_Drift_Scope_Out_row_last_on_the_Root_Folder()
    {
        var entries = Property(Ids.DriftScope.Entries, "Entries", "[\"**\"]",
            Row(Ids.DriftScope.Entry, "Drift Scope Entry", (Ids.DriftScope.EntryGlob, "Glob", "**"), (Ids.DriftScope.EntryScope, "Scope", "In")));
        var package = Package("root", "MyApp", DriftCheck(exceptions: [Exception("scope/unread", "docs/**", "Documentation")]), Stereotype(Ids.DriftScope.DefinitionId, "Drift Scope", entries));

        Ids.Convert(package, _code, new List<string>());

        entries.Inner.ItemList.Count.ShouldBe(2);
        var row = entries.Inner.ItemList[1];
        row.Properties.Single(x => x.DefinitionId == Ids.DriftScope.EntryGlob).Value.ShouldBe("docs/**");
        row.Properties.Single(x => x.DefinitionId == Ids.DriftScope.EntryScope).Value.ShouldBe("Out");
        row.Properties.Single(x => x.DefinitionId == Ids.DriftScope.EntryReason).Value.ShouldBe("Documentation");
        JsonSerializer.Deserialize<string[]>(entries.Value!).ShouldBe(["**", "docs/**"]);
        package.Classes.ShouldBeEmpty();
    }

    [Fact]
    public void An_unread_exception_with_no_Drift_Scope_on_the_Root_Folder_adds_one()
    {
        var package = Package("root", "MyApp", DriftCheck(exceptions: [Exception("scope/unread", "docs/**", "Documentation")]));

        Ids.Convert(package, _code, new List<string>());

        var scope = package.Stereotypes.ShouldHaveSingleItem();
        scope.DefinitionId.ShouldBe(Ids.DriftScope.DefinitionId);
        var entries = scope.Properties.Single(x => x.DefinitionId == Ids.DriftScope.Entries);
        JsonSerializer.Deserialize<string[]>(entries.Value!).ShouldBe(["docs/**"]);
    }

    [Fact]
    public void What_it_cant_carry_over_is_logged()
    {
        var package = Package("root", "MyApp", DriftCheck(
            optIn: [OptIn("optin/handlers", "src/**")],
            exceptions: [Exception("optin/handlers", "LegacyHandler", "Retired"), Exception("optin/unmodelled.value", "Status", "Not modelled")],
            overrides: [Override("claim/*", "Warning", "Being phased in")]));
        var log = new List<string>();

        Ids.Convert(package, _code, log);

        package.Classes.ShouldBeEmpty();
        log.ShouldContain(x => x.StartsWith("Warning: ") && x.Contains("`optin/handlers` over src/**"));
        log.ShouldContain(x => x.StartsWith("Warning: ") && x.Contains("LegacyHandler: Retired"));
        log.ShouldContain(x => x.Contains("`optin/unmodelled.value` (Status)") && x.Contains("never applied"));
        log.ShouldContain(x => x.StartsWith("Warning: ") && x.Contains("Severity Override of `claim/*` to Warning"));
    }

    [Fact]
    public void A_package_without_a_Drift_Check_is_left_alone()
    {
        var package = Package("root", "MyApp");

        Ids.Convert(package, _code, new List<string>()).ShouldBeFalse();

        package.Classes.ShouldBeEmpty();
    }

    /// <summary>A client whose stereotype property holds no concrete property can't give the rows; reading none would lose them.</summary>
    [Fact]
    public void A_property_that_holds_no_item_list_fails_rather_than_losing_its_rows()
    {
        var bare = Substitute.For<IStereotypePropertyPersistable>();
        bare.DefinitionId.Returns(Ids.DriftCheck.OptInRules);
        bare.Name.Returns("Opt-in Rules");
        var package = Package("root", "MyApp", Stereotype(Ids.DriftCheck.DefinitionId, "Drift Check", bare));

        Should.Throw<InvalidOperationException>(() => Ids.Convert(package, _code, new List<string>()));

        package.Stereotypes.ShouldContain(x => x.DefinitionId == Ids.DriftCheck.DefinitionId);
    }

    /// <summary>
    /// Ordering's Codebase Structure: a solution, its <c>src</c> solution folder, and three projects in it, each filed in the
    /// package under its parent by id, as Intent Architect stores them.
    /// </summary>
    private static (IPackageModelPersistable Package, Dictionary<string, IElementPersistable> Projects) Ordering(params IStereotypePersistable[] stereotypes)
    {
        var package = Package("root", "Ordering", stereotypes);
        var solution = package.Classes.Add("", "Visual Studio Solution", "solution-type", "eShop", "root");
        var src = package.Classes.Add("", "Solution Folder", "solution-folder-type", "src", solution.Id);
        var projects = new[] { "Ordering.API", "Ordering.Domain", "Ordering.Infrastructure" }
            .ToDictionary(x => x, x => package.Classes.Add("", "C# Project (.NET)", "project-type", x, src.Id));
        return (package, projects);
    }

    private static IStereotypePersistable DriftCheck(StereotypePersistable[]? optIn = null, StereotypePersistable[]? exceptions = null, StereotypePersistable[]? overrides = null) =>
        Stereotype(Ids.DriftCheck.DefinitionId, "Drift Check",
            Property(Ids.DriftCheck.OptInRules, "Opt-in Rules", "[]", optIn ?? []),
            Property(Ids.DriftCheck.Exceptions, "Exceptions", "[]", exceptions ?? []),
            Property(Ids.DriftCheck.SeverityOverrides, "Severity Overrides", "[]", overrides ?? []));

    private static StereotypePersistable OptIn(string rule, string? glob) =>
        Row(Ids.DriftCheck.OptInRule, "Drift Check Opt-in Rule",
            (Ids.DriftCheck.OptInRuleRule, "Rule", rule), (Ids.DriftCheck.OptInRuleGlob, "Glob", glob), (Ids.DriftCheck.OptInRuleDescription, "Description", "Domain"));

    private static StereotypePersistable Exception(string rule, string match, string reason) =>
        Row(Ids.DriftCheck.Exception, "Drift Check Exception",
            (Ids.DriftCheck.ExceptionRule, "Rule", rule), (Ids.DriftCheck.ExceptionMatch, "Match", match), (Ids.DriftCheck.ExceptionReason, "Reason", reason));

    private static StereotypePersistable Override(string rule, string severity, string reason) =>
        Row(Ids.DriftCheck.Override, "Drift Check Severity Override",
            (Ids.DriftCheck.OverrideRule, "Rule", rule), (Ids.DriftCheck.OverrideSeverity, "Severity", severity), (Ids.DriftCheck.OverrideReason, "Reason", reason));

    private static List<IElementPersistable> Rules(IEnumerable<IElementPersistable> children) =>
        children.Where(x => x.SpecializationTypeId == Ids.MustBeModelled.TypeId).ToList();

    /// <summary>
    /// The package's elements filed under an element by its id, or directly in the Root Folder for null, with the rules in a
    /// Guardrails element there in its place.
    /// </summary>
    private static List<IElementPersistable> Under(IPackageModelPersistable package, IElementPersistable? parent) =>
        package.Classes.Where(x => x.ParentFolderId == (parent?.Id ?? package.Id))
            .SelectMany(x => x.SpecializationTypeId == GuardrailsModel.SpecializationTypeId ? package.Classes.Where(c => c.ParentFolderId == x.Id) : [x])
            .ToList();

    private static IElementPersistable Child(IPackageModelPersistable package, IElementPersistable parent, string name) => Under(package, parent).Single(x => x.Name == name);

    private static string? Value(IElementPersistable element, string id) =>
        element.Stereotypes.Single().Properties.Single(x => x.DefinitionId == id).Value;

    private static string[] What(IElementPersistable rule) => JsonSerializer.Deserialize<string[]>(Value(rule, Ids.MustBeModelled.What)!)!;

    private void Write(string path, string text)
    {
        var full = Path.Combine(_code, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    private static string ModulesFolder([CallerFilePath] string path = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", ".."));
}
