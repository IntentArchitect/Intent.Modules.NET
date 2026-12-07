using System.Text;
using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Scope;

namespace Intent.Modules.Common.DriftEngine.Extensions;

/// <summary>
/// The architecture guidance file (guardrails plan, decision 29): an always-applied AI instruction that lists every rule
/// element of the Codebase Structure designer under the folder it covers, each with what it asks of the code, why, where its
/// Filter narrows it and what its exceptions leave out. It is written from the model alone on every Software Factory run, so
/// it says exactly what the run enforces and can't go stale. Each rule type words its own sentence
/// (<see cref="IPolicyRule.Guidance"/>, <see cref="IOptInRule.Guidance"/>); Must Be Modelled is the engine's.
/// </summary>
public static class ArchitectureGuidance
{
    /// <param name="application">The application's name, as its title gives it.</param>
    /// <param name="codebaseStructure">The Codebase Structure designer's packages.</param>
    /// <param name="folderPaths">Each element's folder as Intent resolves it (<see cref="DriftInput.FolderPaths"/>).</param>
    /// <param name="extensions">The run's drift extensions, whose rule types word their rules.</param>
    /// <param name="outputFolder">
    /// The application's output folder as a reader finds it, from the folder holding the solution's <c>intent</c> folder:
    /// <c>CleanArchitecture</c>. Empty or null when the rules' paths are already from there.
    /// </param>
    /// <param name="knownViolationsFolder">The known violations lists' folder, as findings name it (<see cref="DriftInput.KnownViolationsFolder"/>).</param>
    /// <param name="decisionsFolder">The decision lists' folder, as findings name it (<see cref="DriftInput.DecisionsFolder"/>).</param>
    /// <returns>The file's Markdown, or null when the application has no rule elements.</returns>
    public static string? Write(string application, IReadOnlyList<IPackage>? codebaseStructure, IReadOnlyDictionary<string, string> folderPaths,
        IEnumerable<IDriftExtension> extensions, string? outputFolder = null, string knownViolationsFolder = "KnownViolations", string decisionsFolder = "Decisions")
    {
        var all = extensions.ToList();
        var policyRules = new Dictionary<string, IPolicyRule>(StringComparer.Ordinal);
        foreach (var rule in all.SelectMany(x => x.PolicyRules))
        {
            policyRules[rule.RuleType] = rule;
        }

        var optInRules = new Dictionary<string, IOptInRule>(StringComparer.Ordinal);
        foreach (var rule in all.SelectMany(x => x.OptInRules).Where(x => x.RuleType is not null))
        {
            optInRules[rule.RuleType!] = rule;
        }

        var types = policyRules.Keys.Concat(optInRules.Keys).Append(RuleModel.MustBeModelled).ToHashSet(StringComparer.Ordinal);
        var rules = RuleModel.From(codebaseStructure, types, folderPaths).Rules;
        if (rules.Count == 0)
        {
            return null;
        }

        var text = new StringBuilder();
        text.Append($"""
            ---
            description: The architecture rules of the {application} application's code, where each applies and why. Every Software Factory run enforces them; read them before writing or changing its code.
            alwaysApply: true
            ---

            # Architecture guidance: {application}

            Every Software Factory run checks these rules and fails on a break, naming the rule. Follow them as you write code. Each heading is a folder{(string.IsNullOrEmpty(outputFolder) ? "" : $" under `{outputFolder.TrimEnd('/')}/`")}, and a rule covers it and everything in it.

            """);
        text.Append("\nIf a rule stops a change you need, ask the user; never add a rule exception, a known violation or a decision, or change a rule, yourself. " +
            $"Each rule's known violations and decisions are JSON lists in `{knownViolationsFolder}/` (`{{ \"violations\": [ … ] }}`) and `{decisionsFolder}/` (`{{ \"decisions\": [ … ] }}`), one file per rule. " +
            "When the user accepts a finding, run the Software Factory and read it in the drift report: it ends with the entry to add and its file. " +
            "Add just that entry, creating the file if it's missing; any JSON layout is fine.\n");

        // Everywhere first, then each folder after the one it is in, whatever order the tree gives them.
        foreach (var folder in rules.GroupBy(x => x.BasePath, StringComparer.OrdinalIgnoreCase).OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
        {
            text.Append($"\n## {(folder.Key.Length == 0 ? "Everywhere" : $"`{folder.Key}`")}\n\n");
            foreach (var rule in folder)
            {
                var sentence = rule.Type == RuleModel.MustBeModelled ? MustBeModelled(rule)
                    : policyRules.TryGetValue(rule.Type, out var policy) ? policy.Guidance(new PolicyRuleElement(rule, null))
                    : optInRules.TryGetValue(rule.Type, out var optIn) ? optIn.Guidance
                    : null;
                var name = string.Equals(rule.Name, rule.Type, StringComparison.OrdinalIgnoreCase) ? $"**{rule.Name}**" : $"**{rule.Name}** ({rule.Type})";
                text.Append($"- {name}{(sentence is null ? "." : $": {Sentence(sentence)}")}{(rule.Reason is null ? "" : $" Why: {Sentence(rule.Reason)}")}\n");
                if (Filter(rule) is { } filter)
                {
                    text.Append($"  - {filter}\n");
                }

                foreach (var exception in rule.Exceptions.Where(x => x.Entries.Any()))
                {
                    text.Append($"  - Except {List(exception.Entries.Select(x => $"`{x}`"))}{(exception.Reason is null ? "." : $": {Sentence(exception.Reason)}")}\n");
                }
            }
        }

        return text.ToString().ReplaceLineEndings("\n");
    }

    /// <summary>What the Must Be Modelled rule's What chooses, as one sentence; null when it chooses nothing.</summary>
    private static string? MustBeModelled(RuleElement rule)
    {
        // Members is every part a modelled element can state, which an agent wouldn't guess of an index or an endpoint.
        var what = rule.What.Where(x => DriftEngine.WhatChoices.Values.Contains(x, StringComparer.Ordinal))
            .Select(x => x == "Members" ? "members (indexes, endpoints and regions included)" : x.ToLowerInvariant())
            .ToList();
        return what.Count == 0 ? null : $"Model all {List(what)} here as you write them: code the model doesn't describe fails the run.";
    }

    /// <summary>Where the Filter narrows the rule within its folder, or null when it takes everything.</summary>
    private static string? Filter(RuleElement rule)
    {
        var takes = rule.Filter.Where(x => !x.Excludes).Select(x => $"`{x.Pattern}`").ToList();
        var leaves = rule.Filter.Where(x => x.Excludes).Select(x => $"`{x.Pattern.TrimStart('!').TrimStart()}`").ToList();
        if (takes.Count == 0 && leaves.Count == 0)
        {
            return null;
        }

        return takes.Count == 0 ? $"Not in {List(leaves)}."
            : leaves.Count == 0 ? $"Only in {List(takes)}."
            : $"Only in {List(takes)}, not in {List(leaves)}.";
    }

    /// <summary>Items joined as prose: <c>a, b and c</c>.</summary>
    internal static string List(IEnumerable<string> items)
    {
        var list = items.ToList();
        return list.Count <= 1 ? string.Concat(list) : $"{string.Join(", ", list.Take(list.Count - 1))} and {list[^1]}";
    }

    /// <summary>Text ending as a sentence ends.</summary>
    private static string Sentence(string text)
    {
        var trimmed = text.Trim();
        return trimmed.Length == 0 || trimmed[^1] is '.' or '!' or '?' ? trimmed : trimmed + ".";
    }
}
