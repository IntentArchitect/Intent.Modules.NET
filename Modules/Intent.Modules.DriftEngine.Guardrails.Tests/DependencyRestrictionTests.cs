using Intent.Modules.DriftEngine.Guardrails.Tests.Harness;
using static Intent.Modules.DriftEngine.Guardrails.Tests.Harness.GuardrailsRun;

namespace Intent.Modules.DriftEngine.Guardrails.Tests;

/// <summary>
/// Dependency Restriction: code under a rule element may not use the namespaces, packages and projects it lists. A namespace
/// is used where it is imported or written; a package or project where the project file references it; a project also
/// where code names a namespace only that project declares.
/// </summary>
public class DependencyRestrictionTests
{
    private const string Rule = "guardrails/dependencyRestriction";

    private const string DomainProject = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup>
            <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.0" />
            <PackageReference Include="MediatR" Version="12.2.0" />
            <ProjectReference Include="..\Infrastructure\Shop.Infrastructure.csproj" />
          </ItemGroup>
        </Project>
        """;

    private const string Order = """
        using Microsoft.EntityFrameworkCore;
        using Shop.Infrastructure.Persistence;

        namespace Shop.Domain;

        public class Order
        {
            public DbSet<Order>? Orders { get; set; }

            public Microsoft.EntityFrameworkCore.Metadata.IEntityType? Type { get; set; }

            public OrderingContext? Context { get; set; }
        }
        """;

    private const string OrderingContext = """
        using Microsoft.EntityFrameworkCore;

        namespace Shop.Infrastructure.Persistence;

        public class OrderingContext : DbContext
        {
        }
        """;

    private static readonly (string, string)[] Code =
    [
        ("src/Domain/Shop.Domain.csproj", DomainProject),
        ("src/Domain/Order.cs", Order),
        ("src/Infrastructure/Shop.Infrastructure.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"></Project>"),
        ("src/Infrastructure/Persistence/OrderingContext.cs", OrderingContext)
    ];

    [Fact]
    public void A_namespace_is_used_where_it_is_imported_or_written_never_once_per_name_the_import_brings_in()
    {
        var result = Run(OnDomain(new() { ["Namespaces"] = "Microsoft.EntityFrameworkCore", ["Reason"] = "The domain knows no persistence" }), Code);
        var findings = result.Of(Rule);
        // The using, and the name written qualified; DbSet<Order> comes through the using, which already answers for it.
        findings.Select(x => (x.Subject.File, x.Subject.Line)).ShouldBe([("src/Domain/Order.cs", 1), ("src/Domain/Order.cs", 10)]);
        findings[0].Message.ShouldStartWith(
            "`using Microsoft.EntityFrameworkCore;` uses the namespace `Microsoft.EntityFrameworkCore`, which code here may not use: move what needs it out of this folder, or depend on an abstraction defined here instead. Rule: `Persistence-free` on `src/Domain` (The domain knows no persistence).");
        findings[1].Message.ShouldStartWith("`Microsoft.EntityFrameworkCore.Metadata.IEntityType` uses the namespace `Microsoft.EntityFrameworkCore`");
        // The Infrastructure code outside the rule's folder uses it freely.
        findings.ShouldNotContain(x => x.Subject.File!.StartsWith("src/Infrastructure/"));
    }

    [Fact]
    public void A_package_is_used_where_a_project_file_the_rule_covers_references_it()
    {
        var result = Run(OnDomain(new() { ["Packages"] = "Microsoft.EntityFrameworkCore*" }), Code);
        var finding = result.Of(Rule).ShouldHaveSingleItem();
        finding.Subject.File.ShouldBe("src/Domain/Shop.Domain.csproj");
        finding.Subject.Line.ShouldBe(3);
        finding.Message.ShouldStartWith(
            "`src/Domain/Shop.Domain.csproj` references the package `Microsoft.EntityFrameworkCore.SqlServer`, which code here may not use: remove the reference, and depend on an abstraction defined here instead.");
        finding.Message.ShouldContain("\"key\": \"Microsoft.EntityFrameworkCore.SqlServer\"");
    }

    [Fact]
    public void A_project_is_used_where_its_referenced_or_a_namespace_only_it_declares_is_named()
    {
        var result = Run(OnDomain(new() { ["Projects"] = "Shop.Infrastructure" }), Code);
        var findings = result.Of(Rule);
        findings.Select(x => (x.Subject.File, x.Subject.Line)).ShouldBe([("src/Domain/Order.cs", 2), ("src/Domain/Shop.Domain.csproj", 5)]);
        findings[0].Message.ShouldStartWith(
            "`using Shop.Infrastructure.Persistence;` uses `Shop.Infrastructure.Persistence`, a namespace of the project `Shop.Infrastructure`, which code here may not use");
        findings[1].Message.ShouldStartWith("`src/Domain/Shop.Domain.csproj` references the project `Shop.Infrastructure`");
    }

    [Fact]
    public void A_projects_own_code_is_never_held_to_a_rule_restricting_it()
    {
        // On the Root Folder, the rule covers the Infrastructure code too, which declares and uses its own namespace.
        var result = Run(GuardrailsRun.Rule("no-infrastructure", "Dependency Restriction", "No infrastructure", new Dictionary<string, string> { ["Projects"] = "Shop.Infrastructure" }), Code);
        result.Of(Rule).ShouldNotContain(x => x.Subject.File!.StartsWith("src/Infrastructure/"));
    }

    [Fact]
    public void Packages_on_a_rule_that_covers_no_project_file_are_a_configuration_error()
    {
        var result = Run(Folder("src/Domain/Entities", GuardrailsRun.Rule("entities", "Dependency Restriction", "Entities", new Dictionary<string, string> { ["Packages"] = "MediatR" })), Code);
        result.Findings.Single(x => x.Rule == "config/ruleInvalid").Message.ShouldBe(
            "The `Entities` on `src/Domain/Entities` rule can't run: it lists packages, but covers no package file (a project file, package.json, pom.xml, build.gradle, requirements.txt, pyproject.toml), and only a package file declares a package. Put it on the project, or list the packages in a rule that covers its package file.");
    }

    [Fact]
    public void In_TypeScript_a_module_is_inside_the_one_its_path_starts_with_and_a_package_is_declared_in_package_json()
    {
        var result = Run(Folder("src/web", GuardrailsRun.Rule("no-http", "Dependency Restriction", "No HTTP", new Dictionary<string, string>
            {
                ["Namespaces"] = "@angular/common",
                ["Packages"] = "moment"
            })),
            ("src/web/package.json", """
                {
                  "name": "web",
                  "dependencies": { "@angular/core": "^17.3.0", "moment": "^2.30.1" }
                }
                """),
            ("src/web/src/app/order.service.ts", """
                import { Injectable } from '@angular/core';
                import { HttpClient } from '@angular/common/http';

                @Injectable()
                export class OrderService {
                  constructor(private http: HttpClient) {}
                }
                """));

        result.Of(Rule).Select(x => (x.Subject.File, x.Subject.Line)).ShouldBe([("src/web/package.json", 3), ("src/web/src/app/order.service.ts", 2)]);
        result.Of(Rule)[1].Message.ShouldContain("uses the namespace `@angular/common`, which code here may not use");
    }

    [Fact]
    public void In_Python_a_module_is_used_where_it_is_imported_and_a_package_where_a_requirements_file_declares_it()
    {
        var result = Run(Folder("src/api", GuardrailsRun.Rule("no-orm", "Dependency Restriction", "No ORM", new Dictionary<string, string>
            {
                ["Namespaces"] = "sqlalchemy",
                ["Packages"] = "SQLAlchemy"
            })),
            ("src/api/requirements.txt", "fastapi==0.110.0\nSQLAlchemy>=2.0\n"),
            ("src/api/app/orders.py", """
                from sqlalchemy.orm import Session
                import fastapi


                def load(session: Session) -> None:
                    pass
                """));

        result.Of(Rule).Select(x => (x.Subject.File, x.Subject.Line)).ShouldBe([("src/api/app/orders.py", 1), ("src/api/requirements.txt", 2)]);
    }

    [Fact]
    public void In_Java_a_project_is_used_where_a_pom_depends_on_its_module_or_code_imports_a_package_only_it_declares()
    {
        const string Parent = """
            <project xmlns="http://maven.apache.org/POM/4.0.0">
              <groupId>com.shop</groupId><artifactId>shop</artifactId><version>1.0.0</version>
            </project>
            """;
        var result = Run(Folder("src/api", GuardrailsRun.Rule("no-infra", "Dependency Restriction", "No infra", new Dictionary<string, string> { ["Projects"] = "infra" })),
            ("src/pom.xml", Parent),
            ("src/infra/pom.xml", """
                <project xmlns="http://maven.apache.org/POM/4.0.0">
                  <parent><groupId>com.shop</groupId><artifactId>shop</artifactId><version>1.0.0</version></parent>
                  <artifactId>shop-infra</artifactId>
                </project>
                """),
            ("src/infra/src/main/java/com/shop/infra/persistence/OrderRepository.java", "package com.shop.infra.persistence;\n\npublic class OrderRepository { }\n"),
            ("src/api/pom.xml", """
                <project xmlns="http://maven.apache.org/POM/4.0.0">
                  <parent><groupId>com.shop</groupId><artifactId>shop</artifactId><version>1.0.0</version></parent>
                  <artifactId>shop-api</artifactId>
                  <dependencies>
                    <dependency><groupId>com.shop</groupId><artifactId>shop-infra</artifactId><version>1.0.0</version></dependency>
                  </dependencies>
                </project>
                """),
            ("src/api/src/main/java/com/shop/api/OrderController.java", """
                package com.shop.api;

                import com.shop.infra.persistence.OrderRepository;

                public class OrderController { private OrderRepository repository; }
                """));

        var findings = result.Of(Rule);
        findings.Select(x => (x.Subject.File, x.Subject.Line)).ShouldBe([("src/api/pom.xml", 5), ("src/api/src/main/java/com/shop/api/OrderController.java", 3)]);
        findings[0].Message.ShouldStartWith("`src/api/pom.xml` references the project `infra`");
        findings[1].Message.ShouldStartWith("`import com.shop.infra.persistence.OrderRepository;` uses `com.shop.infra.persistence`, a namespace of the project `infra`");
    }

    [Fact]
    public void A_rule_restricting_nothing_is_a_configuration_error()
    {
        var result = Run(OnDomain(new()), Code);
        result.Findings.Single(x => x.Rule == "config/ruleInvalid").Subject.Element.ShouldBe("persistence-free");
    }

    private static string OnDomain(Dictionary<string, string> settings) =>
        Folder("src/Domain", GuardrailsRun.Rule("persistence-free", "Dependency Restriction", "Persistence-free", settings));
}
